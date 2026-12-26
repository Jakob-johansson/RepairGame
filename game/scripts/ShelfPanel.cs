using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;

/// <summary>The parts in stock, and the player's own phones on their way to the window.</summary>
public partial class ShelfPanel : PanelContainer
{
    private Workshop _workshop = null!;
    private HBoxContainer _kinds = null!;
    private DeviceCategory _kind = DeviceCategory.Phone;
    private VBoxContainer _stock = null!;
    private VBoxContainer _phones = null!;

    /// <summary>The last tab: devices that belong to the player, and can be put up for sale.</summary>
    private bool _showsOwn;

    public override void _Ready()
    {
        Skins.MakePaper(this);
        var content = UiFactory.CreatePanelContent(this, "Stock list");

        _kinds = new HBoxContainer();
        _kinds.AddThemeConstantOverride("separation", 8);
        content.AddChild(_kinds);
        _stock = new VBoxContainer();
        _stock.AddThemeConstantOverride("separation", 4);
        content.AddChild(_stock);

        _phones = new VBoxContainer();
        _phones.AddThemeConstantOverride("separation", 8);
        content.AddChild(_phones);

        // The tables are of different widths, and always in the middle.
        Resized += () => Position = new Vector2((1152 - Size.X) / 2, 58);
        Visible = false;
    }

    public void Open(Workshop workshop)
    {
        _workshop = workshop;
        _showsOwn = workshop.OwnPhones.Any(p => !p.IsInWindow && p.Device.IsWorking);
        ShowStock();
        RefreshPhones();
        Visible = true;
        CallDeferred(Control.MethodName.ResetSize);
    }

    private void ShowStock()
    {
        var workshop = _workshop;
        var offered = RepairServices.OfferedModels(workshop);
        UiFactory.Clear(_kinds);
        foreach (var kind in offered.Select(m => m.Category).Distinct())
        {
            var tab = new Button
            {
                Text = $" {kind}s",
                Icon = UiIcons.For(offered.First(m => m.Category == kind)),
                Disabled = kind == _kind && !_showsOwn,
                FocusMode = FocusModeEnum.None
            };
            tab.Pressed += () =>
            {
                (_kind, _showsOwn) = (kind, false);
                ChangeTab();
            };
            _kinds.AddChild(tab);
        }

        if (workshop.OwnPhones.Count > 0)
        {
            var own = new Button { Text = $" Yours ({workshop.OwnPhones.Count})", Icon = UiIcons.Get("coin"), Disabled = _showsOwn, FocusMode = FocusModeEnum.None };
            own.Pressed += () =>
            {
                _showsOwn = true;
                ChangeTab();
            };
            _kinds.AddChild(own);
        }

        UiFactory.Clear(_stock);
        var models = offered.Where(m => m.Category == _kind).ToList();
        var parts = models.SelectMany(m => m.Components).Distinct().OrderBy(type => type).ToList();

        // One column for every kind of part, with its symbol on top.
        var header = AddRow();
        header.AddChild(new Control { CustomMinimumSize = new Vector2(NameWidth, 0) });
        foreach (var type in parts)
        {
            var column = new VBoxContainer { CustomMinimumSize = new Vector2(ColumnWidth, 0) };
            column.AddThemeConstantOverride("separation", 0);
            var symbol = UiIcons.Create(UiIcons.For(type), Skins.PaperInk);
            symbol.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            column.AddChild(symbol);
            column.AddChild(CreateNumber(UiFactory.ShortName(type), Skins.PaperInk));
            header.AddChild(column);
        }

        for (var i = 0; i < models.Count; i++)
            AddModel(models[i], parts, isShaded: i % 2 == 0);

        _stock.AddChild(Skins.CreateText("+ is on its way. Order more at any computer.", new Color("#8a7458")));
    }

    private const int NameWidth = 236;
    private const int ColumnWidth = 72;
    private const int RowHeight = 40;

    private void ChangeTab()
    {
        ShowStock();
        RefreshPhones();
        CallDeferred(Control.MethodName.ResetSize);
    }

    private HBoxContainer AddRow(Container? parent = null)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        (parent ?? _stock).AddChild(row);
        return row;
    }

    private void AddModel(DeviceModel model, List<ComponentType> parts, bool isShaded)
    {
        // Every other line is darker, so the eye can follow it to the end.
        var band = new PanelContainer();
        band.AddThemeStyleboxOverride("panel", Skins.CreateBox(isShaded ? "#e2d0a8" : "#f0e2c2", 4));
        _stock.AddChild(band);
        var row = AddRow(band);

        var picture = new Control { CustomMinimumSize = new Vector2(56, RowHeight) };
        var canvas = new PixelCanvas();
        picture.AddChild(canvas);
        DeviceIcons.AddTo(canvas, model, new Rect2(2, 2, 50, RowHeight - 4));
        row.AddChild(picture);

        var name = Skins.CreateText(model.Name, Skins.PaperInk);
        name.CustomMinimumSize = new Vector2(NameWidth - 62, 0);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(name);

        foreach (var type in parts)
            row.AddChild(CreateCount(model, type));
    }

    /// <summary>How many there are. An empty box means that the model has no such part.</summary>
    private Control CreateCount(DeviceModel model, ComponentType type)
    {
        var cell = new HBoxContainer { CustomMinimumSize = new Vector2(ColumnWidth, 0), Alignment = BoxContainer.AlignmentMode.Center };
        cell.AddThemeConstantOverride("separation", 4);
        if (!model.Components.Contains(type))
            return cell;

        var part = PartKey.For(model, type);
        var count = _workshop.Inventory.GetCount(part);
        var coming = _workshop.GetOrdered(part) + _workshop.GetInBoxes(part);

        var box = new PanelContainer { CustomMinimumSize = new Vector2(30, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        box.AddThemeStyleboxOverride("panel", Skins.CreateBox(count > 0 ? "#fff4dc" : "#d8a08c", 4, count > 0 ? "#b79a68" : "#a0432f", 2));
        box.AddChild(CreateNumber($"{count}", count > 0 ? Skins.PaperInk : Skins.PaperRed));
        cell.AddChild(box);
        if (coming > 0)
        {
            var ordered = Skins.CreateText($"+{coming}", new Color("#3f7a4a"));
            ordered.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            cell.AddChild(ordered);
        }

        return cell;
    }

    private static Label CreateNumber(string text, Color color)
    {
        var label = Skins.CreateText(text, color);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }

    private void RefreshPhones()
    {
        UiFactory.Clear(_phones);

        // A phone with something left on it needs the whole panel, one at a time.
        var found = _workshop.OwnPhones.FirstOrDefault(_workshop.CanGiveBack);
        _stock.Visible = found is null && !_showsOwn;
        _kinds.Visible = found is null && _kinds.GetChildCount() > 1;
        _phones.Visible = found is not null || _showsOwn;
        if (!_phones.Visible)
            return;

        if (found is not null)
        {
            AddMemory(found, PhoneMemories.Find(found.MemoryId)!);
            return;
        }

        var inWindow = _workshop.OwnPhones.Count(p => p.IsInWindow);
        _phones.AddChild(Skins.CreateText($"In the window: {inWindow} of {_workshop.WindowSpots} places. What should they cost?", new Color("#8a7458")));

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

        var picture = new Control { CustomMinimumSize = new Vector2(56, RowHeight) };
        var canvas = new PixelCanvas();
        picture.AddChild(canvas);
        DeviceIcons.AddTo(canvas, phone.Device.Model, new Rect2(2, 2, 50, RowHeight - 4));
        row.AddChild(picture);

        var label = UiFactory.CreateLabel(phone.Device.Model.Name);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);

        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        foreach (var asking in new[] { AskingPrice.Cheap, AskingPrice.Fair, AskingPrice.Steep })
        {
            var button = new Button
            {
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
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
