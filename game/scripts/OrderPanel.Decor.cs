using Godot;
using RepairGame.Core.Shop;

/// <summary>Paint, rugs, signs and posters. The shop is shown beside the list, and changes when the mouse is over something.</summary>
public partial class OrderPanel
{
    /// <summary>Something in the shop looks different now.</summary>
    public event System.Action? ShopRedecorated;

    private DecorSpot _decorSpot = DecorSpot.Wall;

    private void ShowDecor()
    {
        var look = _workshop!.Look;
        var stage = _workshop.Upgrades.ShopStage;
        var row = UiFactory.CreateRow(14);
        _content.AddChild(row);

        var frame = new Control { CustomMinimumSize = RoomView.Size, ClipContents = true, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        row.AddChild(frame);
        var picture = new ShopPicture(stage, look);
        frame.AddChild(picture);
        ArtStyle.AddPicture(frame, $"rooms/counter_{stage}", ShopView.CounterPlace);

        var column = UiFactory.CreateColumn(6);
        column.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(column);

        var spots = CreateFlow();
        column.AddChild(spots);
        foreach (var (spot, name) in new[]
                 {
                     (DecorSpot.Wall, "Walls"), (DecorSpot.Rug, "Rug"), (DecorSpot.Sign, "Sign"),
                     (DecorSpot.PosterByTheSign, "Picture 1"), (DecorSpot.PosterByTheStorage, "Picture 2")
                 })
        {
            var button = CreateButton(name, () =>
            {
                _decorSpot = spot;
                Refresh();
            });
            button.ToggleMode = true;
            button.ButtonPressed = spot == _decorSpot;
            spots.AddChild(button);
        }

        if (_decorSpot == DecorSpot.Sign)
            column.AddChild(CreateNameField(look, picture));

        column.AddChild(CreateDecorButton(null, look, picture));
        foreach (var item in DecorCatalog.For(_decorSpot))
            column.AddChild(CreateDecorButton(item, look, picture));
    }

    private LineEdit CreateNameField(ShopLook look, ShopPicture picture)
    {
        var field = new LineEdit { Text = look.Name, MaxLength = ShopLook.MaxNameLength, PlaceholderText = ShopLook.DefaultName };
        field.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(16));
        field.AddThemeStyleboxOverride("normal", Skins.CreateBox("#ffffff", 4, "#c9a77c", 2, margin: 5));
        field.AddThemeColorOverride("font_color", Skins.Ink);
        field.AddThemeColorOverride("caret_color", Skins.Ink);
        field.TextSubmitted += _ => field.ReleaseFocus();
        field.TextChanged += text =>
        {
            look.Rename(text);
            picture.Show(look);
            ShopRedecorated?.Invoke();
        };
        return field;
    }

    private Button CreateDecorButton(DecorItem? item, ShopLook look, ShopPicture picture)
    {
        var spot = _decorSpot;
        var isUsed = look.Get(spot) == item;
        var isOwned = item is null || look.Has(item);
        var button = CreateButton("", () =>
        {
            if (isOwned)
                look.Use(spot, item);
            else
                _workshop!.BuyDecor(item!, spot);
            if (!isOwned)
                OrderPlaced?.Invoke($"{item!.Name}: done! It smells of new in here.");
            ShopRedecorated?.Invoke();
            Refresh();
        });
        button.Text = item?.Name ?? "Like before";
        button.Alignment = HorizontalAlignment.Left;
        button.ToggleMode = true;
        button.ButtonPressed = isUsed;
        button.Disabled = !isOwned && !_workshop!.CanBuyDecor(item!);
        button.MouseEntered += () => picture.Show(look.With(spot, item));
        button.MouseExited += () => picture.Show(look);

        var price = Skins.CreateText(isUsed ? "Up" : isOwned ? item is null ? "" : "Yours" : $"{item!.Cost} kr", new Color("#ffe6c4"));
        price.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        price.OffsetRight = -10;
        price.HorizontalAlignment = HorizontalAlignment.Right;
        price.VerticalAlignment = VerticalAlignment.Center;
        button.AddChild(price);

        if (item?.Color is { } color)
            button.Icon = CreateSwatch(new Color(color));
        else if (item is not null && ArtStyle.Find($"posters/{item.Id}") is { } poster)
            button.Icon = poster;
        return button;
    }

    private static ImageTexture CreateSwatch(Color color)
    {
        var image = Image.CreateEmpty(20, 20, false, Image.Format.Rgba8);
        image.Fill(color.Darkened(0.5f));
        image.FillRect(new Rect2I(2, 2, 16, 16), color);
        return ImageTexture.CreateFromImage(image);
    }
}
