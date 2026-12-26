using Godot;
using RepairGame.Core.Shop;

/// <summary>The shop, with the paint, the rug, the sign and the posters the player has chosen.</summary>
public partial class ShopPicture : RoomPicture
{
    // Must match WALLS and RUGS in tools/modern_art/rooms.py.
    private static readonly Color[] Walls = [new("#d6a88b"), new("#dcb596"), new("#d9b08e"), new("#8098ae")];
    private static readonly Color[] Rugs = [new("#96483f"), new("#96483f"), new("#3f6070"), new("#6a4478")];

    // Everything to the left of this belongs to the sign, and the rest to the picture on the wall.
    private const int SignEndsAt = 250;

    // In pixels of the picture.
    private static readonly Vector2 SignAt = new(138, 21);
    private static readonly Vector2 PosterByTheSignAt = new(258, 22);
    private static readonly Vector2 PosterByTheStorageAt = new(347, 22);

    private static readonly Color LampLight = new("#fff0e0");
    private static readonly Color WallLight = new("#cdb4bc");

    private readonly int _stage;
    private ShopLook _look = new();

    public ShopPicture() { }

    public ShopPicture(int stage, ShopLook look) : base($"shop_{stage}", "shop", glassLeft: 53, new Vector2(77, 60))
    {
        _stage = stage;
        _look = look;
    }

    /// <summary>Shows another look, for trying something before buying it.</summary>
    public void Show(ShopLook look)
    {
        _look = look;
        Refresh();
    }

    private bool HasOtherSign => _look.HasOwnName || _look.Get(DecorSpot.Sign) is not null;

    protected override void DrawRoom(Node2D parent)
    {
        base.DrawRoom(parent);
        if (parent.GetChildOrNull<Sprite2D>(0) is not { } room)
            return;

        room.Texture = Paint(room.Texture);
        if (HasOtherSign)
            parent.AddChild(CreateSign());
        AddPoster(parent, DecorSpot.PosterByTheSign, PosterByTheSignAt);
        AddPoster(parent, DecorSpot.PosterByTheStorage, PosterByTheStorageAt);
    }

    /// <summary>
    /// shop_N_places.png says what every pixel is: red is the wall, green the wall behind the sign, blue behind the picture and white the rug.
    /// A new colour keeps the light and the shadows, because every pixel is changed as much as the paint is.
    /// </summary>
    private Texture2D Paint(Texture2D room)
    {
        var wall = _look.Get(DecorSpot.Wall);
        var rug = _look.Get(DecorSpot.Rug);
        var hasPoster = _look.Get(DecorSpot.PosterByTheSign) is not null;
        if (wall is null && rug is null && !HasOtherSign && !hasPoster
            || ArtStyle.Find($"rooms/shop_{_stage}_places") is not { } placesPicture || ArtStyle.Find($"rooms/shop_{_stage}_bare{Time}") is not { } barePicture)
            return room;

        var (image, places, bare) = (ReadImage(room), ReadImage(placesPicture).GetData(), ReadImage(barePicture).GetData());
        var pixels = image.GetData();
        var wallChange = ChangeOf(wall, Walls[_stage]);
        var rugChange = ChangeOf(rug, Rugs[_stage]);
        var width = image.GetWidth();

        for (var i = 0; i < pixels.Length; i += 4)
        {
            var isTakenDown = i / 4 % width < SignEndsAt ? HasOtherSign : hasPoster;
            if (isTakenDown && bare[i + 3] > 0)
                (pixels[i], pixels[i + 1], pixels[i + 2]) = (bare[i], bare[i + 1], bare[i + 2]);

            if (places[i + 3] == 0)
                continue;

            var (red, green) = (places[i] > 0, places[i + 1] > 0);
            var isRug = red && green;
            if (!isRug && !red && !isTakenDown)
                continue; // the sign or the picture is still in front of it

            var change = isRug ? rugChange : wallChange;
            pixels[i] = (byte)Mathf.Min(255, pixels[i] * change.R);
            pixels[i + 1] = (byte)Mathf.Min(255, pixels[i + 1] * change.G);
            pixels[i + 2] = (byte)Mathf.Min(255, pixels[i + 2] * change.B);
        }

        return ImageTexture.CreateFromImage(Image.CreateFromData(width, image.GetHeight(), false, Image.Format.Rgba8, pixels));
    }

    private static Image ReadImage(Texture2D texture)
    {
        var image = texture.GetImage();
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    private static Color ChangeOf(DecorItem? item, Color before)
    {
        if (item?.Color is null)
            return Colors.White;

        var after = new Color(item.Color);
        return new Color(after.R / before.R, after.G / before.G, after.B / before.B);
    }

    private Node2D CreateSign()
    {
        var style = _look.Get(DecorSpot.Sign)?.Id ?? (_stage == 0 ? "wood" : "neon");
        var isNeon = style.StartsWith("neon");

        var sign = new Node2D { Position = SignAt * PixelCanvas.Pixel };
        AddShadow(sign, new Vector2(200, 48));
        if (ArtStyle.Find($"posters/sign_{(isNeon ? "neon" : style)}") is { } board)
        {
            var picture = ArtStyle.CreatePicture(board, Vector2.Zero);
            picture.Modulate = LampLight;
            sign.AddChild(picture);
        }

        sign.AddChild(CreateName(_look.Name, new Vector2(200, 48), InkOf(_look, _stage), isNeon));
        return sign;
    }

    /// <summary>The colour of the letters on the sign.</summary>
    public static Color InkOf(ShopLook look, int stage) =>
        new(look.Get(DecorSpot.Sign)?.Color ?? stage switch { 0 => "#ffd595", 3 => "#ff9ac0", _ => "#ffc070" });

    /// <summary>The name in the middle of a sign. Long ones are written a bit narrower.</summary>
    public static Label CreateName(string name, Vector2 box, Color ink, bool glows)
    {
        var label = Language.KeepAsWritten(UiFactory.CreateLabel(name));
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.AddThemeColorOverride("font_color", ink);
        if (glows)
        {
            label.AddThemeColorOverride("font_outline_color", new Color(ink, 0.28f));
            label.AddThemeConstantOverride("outline_size", 10);
        }

        var width = label.GetThemeFont("font").GetStringSize(name, fontSize: label.GetThemeFontSize("font_size")).X;
        var scale = Mathf.Min(1, (box.X - 16) / width);
        label.Scale = new Vector2(scale, 1);
        label.Size = new Vector2(box.X / scale, box.Y);
        return label;
    }

    private void AddPoster(Node2D parent, DecorSpot spot, Vector2 at)
    {
        if (_look.Get(spot) is not { } item || ArtStyle.Find($"posters/{item.Id}") is not { } picture)
            return;

        var poster = new Node2D { Position = at * PixelCanvas.Pixel };
        AddShadow(poster, picture.GetSize() * PixelCanvas.Pixel);
        var sprite = ArtStyle.CreatePicture(picture, Vector2.Zero);
        sprite.Modulate = IsNight ? WallLight.Darkened(0.06f) : WallLight;
        poster.AddChild(sprite);
        parent.AddChild(poster);
    }

    private static void AddShadow(Node2D parent, Vector2 size) =>
        parent.AddChild(new PixelCanvas().Rect(4, 4, size.X, size.Y, new Color(0.12f, 0.06f, 0.14f, 0.22f)).Rect(6, 6, size.X, size.Y, new Color(0.12f, 0.06f, 0.14f, 0.14f)));
}
