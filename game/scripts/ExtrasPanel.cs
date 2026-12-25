using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Days;
using RepairGame.Core.Shop;

/// <summary>The price list at the shelf with extras: what is left, what it sells for, and one more of it for tomorrow.</summary>
public partial class ExtrasPanel : PanelContainer
{
    private Workshop _workshop = null!;
    private WorkDay _day = null!;
    private GridContainer _grid = null!;

    public override void _Ready()
    {
        Skins.MakePaper(this);
        var content = UiFactory.CreatePanelContent(this, "Extras for sale");
        content.AddChild(Skins.CreateText("Suggest one when a customer pays. Listen to what they say, and pick what fits.", Skins.PaperInk));

        _grid = new GridContainer { Columns = 4 };
        _grid.AddThemeConstantOverride("h_separation", 12);
        _grid.AddThemeConstantOverride("v_separation", 12);
        content.AddChild(_grid);
        Resized += () => Position = new Vector2((1152 - Size.X) / 2, 100);
        Visible = false;
    }

    public void Open(Workshop workshop, WorkDay day)
    {
        _workshop = workshop;
        _day = day;
        Refresh();
        Visible = true;
    }

    private void Refresh()
    {
        UiFactory.Clear(_grid);
        foreach (var accessory in AccessoryCatalog.All)
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(232, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _grid.AddChild(card);
            var column = new VBoxContainer();
            card.AddChild(column);

            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            column.AddChild(row);
            var picture = new Control { CustomMinimumSize = new Vector2(64, 64) };
            var canvas = new PixelCanvas();
            picture.AddChild(canvas);
            AccessoryArt.Draw(canvas, accessory.Type);
            row.AddChild(picture);

            var words = new VBoxContainer();
            words.AddThemeConstantOverride("separation", 0);
            row.AddChild(words);
            words.AddChild(Skins.CreateText(accessory.Name, Skins.PaperInk));
            words.AddChild(Skins.CreateText($"{accessory.Price} kr", Skins.PaperRed));
            var count = _workshop.Accessories.GetCount(accessory.Type);
            var ordered = _workshop.Accessories.GetOrdered(accessory.Type);
            words.AddChild(Skins.CreateText((count == 0 ? "Sold out" : $"{count} left") + (ordered > 0 ? $", +{ordered} soon" : ""),
                count == 0 ? Skins.PaperRed : Skins.PaperInk));

            var order = new Button
            {
                Text = $"Order one ({_workshop.GetAccessoryCost(accessory.Type, 1)} kr)",
                Disabled = !_workshop.CanOrderAccessories(accessory.Type, 1),
                FocusMode = FocusModeEnum.None
            };
            order.Pressed += () =>
            {
                _day.OrderAccessories(accessory.Type, 1);
                Refresh();
            };
            column.AddChild(order);
        }
    }
}
