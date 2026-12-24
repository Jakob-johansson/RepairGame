using System;
using Godot;

/// <summary>
/// The buildings and things in town. Each one is replaced by assets/sprites/town/&lt;name&gt;.png if that file exists,
/// drawn at 4x scale with the bottom centre in the same place.
/// </summary>
public static class TownArt
{
    private const string Folder = "res://assets/sprites/town/";

    /// <summary>Creates the sprite, or lets <paramref name="draw"/> draw a stand-in. (0, 0) is the bottom centre.</summary>
    public static Node2D Create(string name, Vector2 position, Action<PixelCanvas> draw)
    {
        var path = $"{Folder}{name}.png";
        var texture = ArtStyle.Find($"town/{name}")
            ?? (ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null);
        if (texture is not null)
        {
            return new Sprite2D
            {
                Texture = texture,
                Position = position,
                Centered = false,
                Offset = new Vector2(-(int)(texture.GetWidth() / 2), -texture.GetHeight()),
                Scale = Vector2.One * PixelCanvas.Pixel,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
        }

        var canvas = new PixelCanvas { Position = position };
        draw(canvas);
        return canvas;
    }

    /// <summary>The player's shop. It gets nicer with every step of the renovation.</summary>
    public static void RepairShop(PixelCanvas c, int stage)
    {
        var (wall, roof) = ShopColors(stage);
        House(c, 380, 290, 160, wall, roof, bricks: true);
        ShopFront(c, "#3b6e9e", "#e8dcc8", 380);
        FrontDoor(c, -135, "#3b6e9e");
        DisplayWindow(c, -70, 150, "#ffd98a");
    }

    /// <summary>The place next door, once the wall is gone.</summary>
    public static void ShopAnnex(PixelCanvas c, int stage)
    {
        var (wall, roof) = ShopColors(stage);
        House(c, 116, 230, 160, wall, roof, bricks: true);
        ShopFront(c, "#3b6e9e", "#e8dcc8", 124);
        DisplayWindow(c, -44, 88, "#ffd98a");
        c.Phone(-26, -74, 20, 36, "#373636", "#6296c4").Phone(8, -74, 20, 36, "#a00a0a", "#6296c4");
    }

    private static (string Wall, string Roof) ShopColors(int stage) => stage switch
    {
        0 => ("#a0523a", "#5f4a4a"),
        3 => ("#c9b28c", "#28507a"),
        _ => ("#b8674a", "#305e8a")
    };

    public static void PartsShop(PixelCanvas c)
    {
        House(c, 340, 280, 160, "#8fa3a0", "#a62907");
        ShopFront(c, "#a67c09", "#e8dcc8", 340);
        FrontDoor(c, -110, "#196f0d");
        DisplayWindow(c, -50, 190, "#54606b");

        // Boxes of parts in the window.
        for (var i = 0; i < 5; i++)
            c.Box(-36 + i * 33, -62, 26, 28, new[] { "#3b6e9e", "#a00a0a", "#a67c09", "#196f0d", "#b8b2b2" }[i]);
    }

    public static void YellowHouse(PixelCanvas c) => Home(c, 300, 330, "#d2a95f", "#875535", "#a62907");

    public static void GreenHouse(PixelCanvas c) => Home(c, 340, 350, "#86a07c", "#5f4a4a", "#875535");

    private static void Home(PixelCanvas c, float width, float height, string wall, string roof, string door)
    {
        House(c, width, height, 210, wall, roof);
        FrontDoor(c, 0, door);
        foreach (var x in new[] { -width / 2 + 24, width / 2 - 84 })
            foreach (var y in new[] { -190f, -96f })
                c.Wood(x, y, 60, 64, "#68402b").Inset(x + 8, y + 8, 44, 48, "#ffd98a").Rect(x + 28, y + 10, 4, 44, "#68402b");
    }

    public static void Stall(PixelCanvas c, string stripe)
    {
        c.Rect(-80, -4, 160, 8, new Color(0, 0, 0, 0.25f)).Rect(-74, -130, 8, 130, "#5a3f28").Rect(66, -130, 8, 130, "#5a3f28");
        c.Wood(-78, -46, 156, 46, "#a66e43");
        for (var x = -84; x < 84; x += 24)
        {
            var color = new Color((x + 84) / 24 % 2 == 0 ? stripe : "#e8dcc8");
            c.Rect(x, -146, 24, 2, color.Lightened(0.3f)).Rect(x, -144, 24, 24, color).Rect(x, -120, 24, 4, color.Darkened(0.25f));
        }
    }

    public static void FlowerPot(PixelCanvas c)
    {
        c.Rect(-14, -2, 28, 6, new Color(0, 0, 0, 0.25f)).Box(-12, -20, 24, 20, "#b8674a").Box(-14, -24, 28, 8, "#b8674a");
        c.Blob(-6, -32, 9, 8, "#4a7d43").Blob(7, -32, 9, 8, "#56904b");
        foreach (var (x, y, color) in new[] { (-10, -38, "#d2412f"), (-2, -34, "#e8d27a"), (4, -40, "#d99aa0"), (10, -32, "#d2412f") })
            c.Rect(x, y, 4, 4, color).Rect(x, y, 2, 2, new Color(color).Lightened(0.35f));
    }

    public static void Bin(PixelCanvas c) =>
        c.Rect(-16, -4, 32, 8, new Color(0, 0, 0, 0.25f)).Box(-14, -38, 28, 38, "#3f5248").Box(-16, -44, 32, 10, "#3f5248")
            .Rect(-6, -30, 2, 24, "#2c3a33").Rect(4, -30, 2, 24, "#2c3a33").Rect(-8, -40, 16, 2, "#1c1f22");

    public static void Mailbox(PixelCanvas c) =>
        c.Rect(-14, -4, 28, 8, new Color(0, 0, 0, 0.25f)).Rect(-3, -30, 6, 30, "#3d4248")
            .Box(-16, -66, 32, 38, "#e6bd5a").Rect(-10, -58, 20, 4, "#5a3f28").Rect(-6, -48, 12, 8, "#3b6e9e");

    public static void Crates(PixelCanvas c) =>
        c.Rect(-30, -4, 60, 8, new Color(0, 0, 0, 0.25f)).Carton(-30, -34, 36, 34).Carton(2, -28, 28, 28).Carton(-22, -60, 28, 26);

    public static void FleaTable(PixelCanvas c)
    {
        c.Rect(-64, -4, 128, 8, new Color(0, 0, 0, 0.25f)).Rect(-56, -30, 8, 30, "#5a3f28").Rect(48, -30, 8, 30, "#5a3f28");
        c.Wood(-64, -40, 128, 16, "#bb8350");

        // A phone, a toaster, a box and a lamp nobody wants.
        c.Phone(-54, -62, 14, 24, "#373636", "#305e8a").Box(-32, -60, 30, 22, "#9c9fa0").Rect(-26, -62, 18, 4, "#373636");
        c.Box(6, -56, 22, 18, "#a00a0a").Rect(42, -58, 4, 20, "#797979").Box(34, -70, 20, 14, "#a67c09");
    }

    public static void Cafe(PixelCanvas c)
    {
        House(c, 400, 310, 170, "#d3ae7c", "#875535");
        ShopFront(c, "#a62907", "#e8dcc8", 400);
        FrontDoor(c, 0, "#875535");
        DisplayWindow(c, -170, 120, "#54606b");
        DisplayWindow(c, 50, 120, "#54606b");

        // Paper on the windows, because it hasn't opened yet.
        c.Rect(-150, -88, 44, 32, "#e8dcc0").Rect(86, -84, 44, 32, "#e8dcc0");
    }

    /// <summary>The chain. Everything is square and red, unlike the rest of the street.</summary>
    public static void FixItFast(PixelCanvas c, bool isOpen)
    {
        c.Box(-112, -276, 224, 276, "#d6d2cc").Rect(-110, -274, 220, 6, "#efece6").Box(-120, -288, 240, 16, "#a00a0a").Box(-112, -14, 224, 14, "#797979");
        DisplayWindow(c, -100, 116, isOpen ? "#ffe9a8" : "#e8dcc0");
        FrontDoor(c, 62, isOpen ? "#a00a0a" : "#797979");
        if (isOpen)
        {
            ShopFront(c, "#a00a0a", "#e8dcc8", 224);
            c.Rect(22, -90, 2, 60, "#797979").Ellipse(22, -96, 9, 11, new Color("#c94a3a"));
            return;
        }

        // Paper on the window and scaffolding, because it hasn't opened yet.
        c.Box(-76, -78, 68, 36, "#a00a0a").Rect(-66, -66, 48, 4, "#e8dcc8").Rect(-58, -56, 32, 4, "#e8dcc8");
        foreach (var x in new[] { -116, -4, 110 })
            c.Box(x, -250, 6, 250, "#a67c09");
        c.Wood(-120, -190, 240, 10, "#a66e43").Wood(-120, -110, 240, 10, "#a66e43");
    }

    public static void Market(PixelCanvas c)
    {
        House(c, 480, 330, 190, "#94a092", "#305e8a");
        for (var x = -190; x <= 110; x += 100)
        {
            c.Box(x, -120, 80, 116, "#5c6660");
            for (var y = -108; y < -16; y += 12)
                c.Rect(x + 8, y, 64, 4, "#48514c");
        }
    }

    public static void SuneShop(PixelCanvas c)
    {
        House(c, 160, 170, 116, "#6a5f66", "#373636", bricks: true);
        FrontDoor(c, 0, "#3f5248", 84);
        c.Box(-72, -76, 36, 44, "#2b2f3a").Box(36, -76, 36, 44, "#2b2f3a");

        // An umbrella in each window.
        foreach (var x in new[] { -54, 54 })
            c.Rect(x - 10, -60, 20, 4, "#8b93a5").Rect(x - 6, -64, 12, 4, "#8b93a5").Rect(x - 2, -56, 4, 16, "#8b93a5");
    }

    public static void Lamp(PixelCanvas c) =>
        c.Rect(-14, -6, 28, 8, new Color(0, 0, 0, 0.25f))
            .Rect(-8, -12, 16, 12, "#2f3338").Rect(-4, -108, 8, 100, "#3d4248").Rect(-4, -108, 4, 100, "#565d65")
            .Rect(-16, -116, 32, 8, "#2f3338").Rect(-12, -140, 24, 24, "#ffe6a0").Rect(-16, -148, 32, 8, "#2f3338");

    public static void Bench(PixelCanvas c) =>
        c.Rect(-60, -6, 120, 10, new Color(0, 0, 0, 0.25f))
            .Rect(-52, -16, 8, 18, "#2f3338").Rect(44, -16, 8, 18, "#2f3338")
            .Wood(-60, -52, 120, 16, "#a66e43").Wood(-60, -36, 120, 22, "#875535");

    public static void NoticeBoard(PixelCanvas c) =>
        c.Rect(-32, -20, 8, 20, "#5a3f28").Rect(24, -20, 8, 20, "#5a3f28")
            .Wood(-40, -84, 80, 68, "#a66e43").Rect(-32, -76, 64, 52, "#c39a63")
            .Rect(-28, -72, 20, 24, "#f2e6d0").Rect(-4, -68, 16, 20, "#dfe8ea").Rect(12, -52, 16, 24, "#f2e6d0")
            .Rect(-20, -44, 20, 16, "#f3d79a").Rect(-20, -72, 4, 4, "#c0504d").Rect(4, -68, 4, 4, "#4f7cac");

    public static void Tree(PixelCanvas c) =>
        c.Ellipse(0, -2, 40, 8, new Color(0, 0, 0, 0.22f)).Wood(-8, -52, 16, 52, "#875535")
            .Blob(-22, -72, 28, 26, "#4a7d43").Blob(24, -70, 28, 26, "#4a7d43").Blob(0, -100, 36, 36, "#56904b")
            .Rect(-16, -122, 14, 2, "#8abb6c").Rect(-20, -120, 6, 2, "#8abb6c").Rect(4, -98, 12, 2, "#75aa5e")
            .Rect(-34, -82, 10, 2, "#75aa5e").Rect(18, -80, 10, 2, "#75aa5e").Rect(-10, -88, 8, 2, "#3f6e3a");

    public static void Fountain(PixelCanvas c) =>
        c.Box(-72, -40, 144, 44, "#8f979c").Rect(-60, -32, 120, 20, "#55707c")
            .Box(-12, -84, 24, 60, "#a4acb1").Box(-32, -92, 64, 14, "#a4acb1");

    public static void RoadBlock(PixelCanvas c)
    {
        for (var y = -140; y <= 0; y += 70)
        {
            c.Rect(-6, y - 36, 12, 36, "#875535").Box(-20, y - 48, 40, 24, "#e8dcc8");
            c.Rect(-16, y - 44, 12, 16, "#c0504d").Rect(4, y - 44, 12, 16, "#c0504d");
        }
    }

    private static void House(
        PixelCanvas c, float width, float height, float wallHeight, string wall, string roof, bool bricks = false)
    {
        var (left, roofColor) = (-width / 2, new Color(roof));

        c.Box(left, -wallHeight, width, wallHeight, wall);
        if (bricks)
            c.Bricks(left + 2, -wallHeight + 2, width - 4, wallHeight - 4, wall);
        else
            c.BarePatch(left + 12, -wallHeight + 14, 56, 40).BarePatch(-left - 72, -wallHeight + 10, 58, 40);
        c.Box(left, -14, width, 14, "#797979");

        // The roof sticks out a little and throws a shadow on the wall.
        c.Box(left - 8, -height, width + 16, height - wallHeight, roof);
        for (var y = -height + 16; y < -wallHeight - 8; y += 16)
        {
            c.Rect(left - 6, y - 2, width + 12, 2, roofColor.Darkened(0.4f)).Rect(left - 6, y, width + 12, 2, roofColor.Lightened(0.14f));
            for (var x = left + 8 + Mathf.PosMod(y, 32) * 0.75f; x < -left; x += 24)
                c.Rect(x, y - 14, 2, 12, roofColor.Darkened(0.32f));
        }

        c.Rect(left + 4, -wallHeight, width - 8, 8, new Color(0, 0, 0, 0.3f));
        c.Box(-left - 66, -height - 30, 36, 50, "#a0523a").Bricks(-left - 64, -height - 24, 32, 40, "#a0523a").Box(-left - 70, -height - 34, 44, 12, "#797979");
    }

    // A sign board (the text is a label) and a striped awning.
    private static void ShopFront(PixelCanvas c, string stripe, string light, float width)
    {
        var left = -width / 2 + 16;
        for (var x = left; x < -left; x += 16)
        {
            var color = new Color((int)((x - left) / 16) % 2 == 0 ? stripe : light);
            c.Rect(x, -118, 16, 2, color.Lightened(0.3f)).Rect(x, -116, 16, 18, color);
            c.Rect(x, -98, 16, 4, color.Darkened(0.2f)).Rect(x + 2, -94, 12, 2, color.Darkened(0.55f));
        }
    }

    private static void FrontDoor(PixelCanvas c, float x, string color, float height = 88) =>
        c.Wood(x - 34, -height - 8, 68, height + 8, "#68402b").Box(x - 26, -height, 52, height, color)
            .Inset(x - 16, -height + 10, 32, 32, "#a9c6cf").Rect(x - 10, -height + 18, 2, 18, "#d2e4e8")
            .Inset(x - 16, -height + 54, 32, height - 66, color)
            .Rect(x + 18, -height * 0.45f, 4, 8, "#e6bd5a").Box(x - 34, -6, 68, 10, "#9c9fa0");

    private static void DisplayWindow(PixelCanvas c, float x, float width, string glass) =>
        c.Wood(x, -94, width, 72, "#68402b").Inset(x + 8, -86, width - 16, 56, glass)
            .Rect(x + 14, -78, 2, 28, new Color(1, 1, 1, 0.4f)).Rect(x + 20, -78, 2, 16, new Color(1, 1, 1, 0.4f));
}
