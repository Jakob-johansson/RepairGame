using System.Linq;
using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;

/// <summary>The parts in stock, and the player's own phones on their way to the window.</summary>
public partial class ShelfPanel : PanelContainer
{
    private Workshop _workshop = null!;
    private Label _stockLabel = null!;
    private VBoxContainer _phones = null!;

    public override void _Ready()
    {
        Skins.MakePaper(this);
        var content = UiFactory.CreatePanelContent(this, "Stock list");

        _stockLabel = UiFactory.CreateLabel();
        content.AddChild(_stockLabel);

        _phones = new VBoxContainer();
        _phones.AddThemeConstantOverride("separation", 8);
        content.AddChild(_phones);

        Visible = false;
    }

    public void Open(Workshop workshop)
    {
        _workshop = workshop;

        var lines = RepairServices.OfferedModels(workshop).Select(model =>
        {
            var parts = model.Components.Select(type =>
                $"{UiFactory.ShortName(type)} {workshop.Inventory.GetCount(PartKey.For(model, type))}");

            return $"{model.Name}\n  {string.Join("  |  ", parts)}";
        });

        var hooks = AccessoryCatalog.All.Select(a => $"{a.Name} {workshop.Accessories.GetCount(a.Type)}")
            .Chunk(4).Select(row => string.Join("  |  ", row));
        _stockLabel.Text = string.Join("\n", lines.Append($"On the hooks\n  {string.Join("\n  ", hooks)}"));
        RefreshPhones();
        Visible = true;
    }

    private void RefreshPhones()
    {
        UiFactory.Clear(_phones);

        // A phone with something left on it needs the whole panel, one at a time.
        var found = _workshop.OwnPhones.FirstOrDefault(_workshop.CanGiveBack);
        _stockLabel.Visible = found is null;
        _phones.Visible = _workshop.OwnPhones.Count > 0;
        if (!_phones.Visible)
            return;

        if (found is not null)
        {
            AddMemory(found, PhoneMemories.Find(found.MemoryId)!);
            return;
        }

        var inWindow = _workshop.OwnPhones.Count(p => p.IsInWindow);
        _phones.AddChild(new HSeparator());
        _phones.AddChild(UiFactory.CreateLabel($"YOUR PHONES (for sale: {inWindow}/{_workshop.WindowSpots})"));

        // Broken ones are only counted, so the list never grows taller than the screen.
        foreach (var phone in _workshop.OwnPhones.Where(p => !p.IsInWindow && p.Device.IsWorking).Take(4))
            AddPhone(phone);

        if (_workshop.HasSteepPrices)
        {
            var lower = new Button { Text = "Lower the steep prices", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            lower.Pressed += () =>
            {
                _workshop.LowerSteepPrices();
                RefreshPhones();
            };
            _phones.AddChild(lower);
        }

        var broken = _workshop.OwnPhones.Count(p => !p.Device.IsWorking);
        if (broken > 0)
            _phones.AddChild(UiFactory.CreateLabel($"{broken} waiting to be repaired at the bench."));
    }

    // Somebody's life is still on it, so it can't just be sold.
    private void AddMemory(OwnPhone phone, PhoneMemory memory)
    {
        var text = UiFactory.CreateLabel($"There is something left on the {phone.Device.Model.Name}:\n{memory.Found}");
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.CustomMinimumSize = new Vector2(560, 0);
        text.AddThemeColorOverride("font_color", Skins.PaperRed);
        _phones.AddChild(text);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        _phones.AddChild(row);
        AddButton(row, $"Give it back to {memory.Owner}", () =>
        {
            GameSession.Instance.Message = _workshop.GiveBack(phone);
            GameSession.Instance.Sounds.Play("right");
        });
        AddButton(row, "Erase it, and sell the phone", () =>
        {
            _workshop.EraseMemory(phone);
            GameSession.Instance.Message = "\"All content has been removed.\" It's just a phone now.";
        });
    }

    private void AddButton(HBoxContainer row, string text, System.Action run)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None };
        button.Pressed += () =>
        {
            run();
            RefreshPhones();
        };
        row.AddChild(button);
    }

    private void AddPhone(OwnPhone phone)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        _phones.AddChild(row);

        var label = UiFactory.CreateLabel($"Sell {phone.Device.Model.Name}:");
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);

        foreach (var asking in new[] { AskingPrice.Cheap, AskingPrice.Fair, AskingPrice.Steep })
        {
            var button = new Button
            {
                Text = $"{asking} {phone.PriceAt(asking)} kr",
                Disabled = !_workshop.CanPutInWindow(phone),
                FocusMode = FocusModeEnum.None
            };
            button.Pressed += () => PutInWindow(phone, asking);
            row.AddChild(button);
        }
    }

    private void PutInWindow(OwnPhone phone, AskingPrice asking)
    {
        _workshop.PutInWindow(phone, asking);
        GameSession.Instance.Message = $"The {phone.Device.Model.Name} is up for sale. " + asking switch
        {
            AskingPrice.Cheap => "At that price it won't stay long.",
            AskingPrice.Steep => "Now you need patience, or a rich customer.",
            _ => "Somebody will want it in a day or two."
        };
        RefreshPhones();
    }
}
