using System.Collections.Generic;
using Godot;
using RepairGame.Core.Home;

/// <summary>
/// Everything the player has bought for the flat. A picture in sprites/furniture, such as aquarium.png, replaces the drawn one.
/// </summary>
public partial class HomeFurniture : Node2D
{
    // Where they are in the room, and where the player stands to look at them.
    private static readonly Dictionary<Furniture, Vector2> Corners = new()
    {
        [Furniture.StringLights] = new(0, 16),
        [Furniture.Rug] = new(216, 336),
        [Furniture.WallClock] = new(524, 60),
        [Furniture.Guitar] = new(708, 52),
        [Furniture.RecordPlayer] = new(500, 122),
        [Furniture.Aquarium] = new(158, 152)
    };

    private static readonly (float X, string Color)[] Fish = [(20, "#ff9c50"), (52, "#ffd45e"), (84, "#e86a8a")];

    private readonly List<PixelCanvas> _fish = new();
    private float _time;

    private static HomeInterior Home => GameSession.Instance.Workshop.Home;

    public static float StandAt(Furniture type) => type switch
    {
        Furniture.Aquarium => 214,
        Furniture.RecordPlayer => 538,
        _ => 744
    };

    public override void _Ready() => Refresh();

    public void Refresh()
    {
        UiFactory.Clear(this);
        _fish.Clear();

        foreach (var type in Home.Owned)
            Add(type);
    }

    // Two of them swim back and forth. The last one is Ohm.
    public override void _Process(double delta)
    {
        _time += (float)delta;
        for (var i = 0; i < _fish.Count - 1; i++)
        {
            var swing = _time * (0.5f + i * 0.2f) + i * 2;
            _fish[i].Position = new Vector2(Mathf.Snapped(44 + Mathf.Sin(swing) * 34, 2), 22 + i * 14);
            _fish[i].Scale = new Vector2(Mathf.Cos(swing) < 0 ? -1 : 1, 1);
        }
    }

    private void Add(Furniture type)
    {
        var corner = Corners[type];
        if (ArtStyle.Find($"furniture/{type.ToString().ToLowerInvariant()}") is { } picture)
        {
            AddChild(ArtStyle.CreatePicture(picture, corner));
            return;
        }

        var canvas = new PixelCanvas { Position = corner };
        AddChild(canvas);

        DrawPicture(canvas, type, _fish);
        canvas.Modulate = new Color("#e6d4dc"); // the light in the room
    }

    /// <summary>How big each one is, for a picture in the shop. The lights go all the way across the room, so only a bit is shown.</summary>
    private static Vector2 SizeOf(Furniture type) => type switch
    {
        Furniture.StringLights => new(216, 44),
        Furniture.Rug => new(324, 30),
        Furniture.WallClock => new(48, 48),
        Furniture.Guitar => new(48, 146),
        Furniture.RecordPlayer => new(104, 60),
        _ => new(116, 70)
    };

    /// <summary>A small picture of it, in the middle of the box.</summary>
    public static Control CreateThumbnail(Furniture type, Vector2 box)
    {
        var size = SizeOf(type);
        var zoom = Mathf.Min(1, Mathf.Min(box.X / size.X, box.Y / size.Y));
        var holder = new Control { CustomMinimumSize = box, ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        var canvas = new PixelCanvas { Scale = Vector2.One * zoom, Position = ((box - size * zoom) / 2).Round() };
        holder.AddChild(canvas);
        DrawPicture(canvas, type, []);
        return holder;
    }

    private static void DrawPicture(PixelCanvas canvas, Furniture type, List<PixelCanvas> swimmers)
    {
        switch (type)
        {
            case Furniture.StringLights: DrawStringLights(canvas); break;
            case Furniture.Rug: DrawRug(canvas); break;
            case Furniture.WallClock: canvas.Clock(24, 24, 24); break;
            case Furniture.Guitar: DrawGuitar(canvas); break;
            case Furniture.RecordPlayer: DrawRecordPlayer(canvas); break;
            case Furniture.Aquarium: DrawAquarium(canvas, swimmers); break;
        }
    }

    private static void DrawStringLights(PixelCanvas canvas)
    {
        string[] colors = ["#ffd45e", "#ff8a6a", "#8ad0ff", "#a8e08a"];

        // The wire hangs in soft bows between nails.
        for (var x = 0; x < RoomView.Size.X; x += 4)
        {
            var part = x % 144 / 144f;
            canvas.Rect(x, Mathf.Snapped(6 + 20 * 4 * part * (1 - part), 2), 4, 2, "#261a0e");
        }

        for (var i = 0; i < 21; i++)
        {
            var x = 18 + i * 36;
            var part = x % 144 / 144f;
            var y = Mathf.Snapped(8 + 20 * 4 * part * (1 - part), 2);
            var color = new Color(colors[i % colors.Length]);
            canvas.Ellipse(x + 1, y + 5, 14, 14, new Color(color, 0.12f)).Ellipse(x + 1, y + 5, 8, 8, new Color(color, 0.18f));
            canvas.Rect(x, y, 4, 2, "#373636").Rect(x - 1, y + 2, 6, 6, color).Rect(x, y + 8, 4, 2, color);
        }
    }

    private static void DrawRug(PixelCanvas canvas)
    {
        var (main, dark, light) = ("#7a3f7e", "#56305e", "#e8a86a");
        canvas.Rect(0, 2, 324, 26, "#261a0e").Rect(2, 4, 320, 22, main).Rect(2, 22, 320, 4, dark);
        canvas.Rect(12, 8, 300, 2, light).Rect(12, 18, 300, 2, light);
        for (var x = 24; x < 300; x += 28)
            canvas.Rect(x, 12, 16, 4, light).Rect(x + 4, 10, 8, 8, light).Rect(x + 6, 12, 4, 4, dark);
        for (var y = 4; y < 26; y += 4)
            canvas.Rect(-6, y, 8, 2, light).Rect(322, y, 8, 2, light);
    }

    private static void DrawGuitar(PixelCanvas canvas)
    {
        var wood = new Color("#c98a48");
        var dark = new Color("#261a0e");
        canvas.Rect(22, 0, 4, 6, "#797979");
        canvas.Box(16, 4, 16, 20, "#68402b").Box(20, 22, 8, 66, "#875535");
        canvas.Ellipse(24, 98, 18, 17, dark).Ellipse(24, 124, 24, 21, dark);
        canvas.Ellipse(24, 98, 16, 15, wood).Ellipse(24, 124, 22, 19, wood);
        canvas.Ellipse(18, 118, 10, 12, wood.Lightened(0.15f));
        canvas.Ellipse(24, 106, 8, 8, dark).Box(14, 128, 20, 6, "#68402b");
        canvas.Rect(21, 24, 1, 106, "#e8dcc8").Rect(24, 24, 1, 106, "#e8dcc8").Rect(27, 24, 1, 106, "#e8dcc8");
        for (var y = 30; y < 84; y += 10)
            canvas.Rect(20, y, 8, 1, "#e8dcc8");
    }

    private static void DrawRecordPlayer(PixelCanvas canvas)
    {
        canvas.Wood(0, 40, 104, 10, "#875535").Box(12, 48, 6, 12, "#68402b").Box(86, 48, 6, 12, "#68402b");
        canvas.Box(14, 22, 70, 18, "#a34a3a").Rect(18, 26, 62, 2, "#c96a50");
        canvas.Rect(20, 32, 4, 4, "#e6bd5a").Rect(28, 32, 4, 4, "#e6bd5a");
        canvas.Ellipse(44, 20, 24, 4, new Color("#1c1820")).Ellipse(44, 19, 8, 2, new Color("#e6bd5a"));
        canvas.Rect(72, 6, 4, 16, "#9c9fa0").Rect(58, 12, 16, 2, "#9c9fa0").Rect(56, 12, 4, 6, "#d8d8d8");

        // The only record's cover leans against the wall.
        canvas.Box(84, 14, 18, 26, "#305e8a").Ellipse(93, 26, 5, 5, new Color("#ffd45e"));
    }

    private static void DrawAquarium(PixelCanvas canvas, List<PixelCanvas> swimmers)
    {
        canvas.Ellipse(58, 34, 84, 54, new Color("#6fd0ff", 0.07f)).Ellipse(58, 34, 70, 42, new Color("#6fd0ff", 0.08f));
        canvas.Rect(0, 66, 116, 4, "#4a2e2a");
        canvas.Box(0, 0, 116, 68, "#373636").Rect(4, 8, 108, 56, "#2f7fa8").Rect(4, 8, 108, 4, "#9fe0f0").Rect(4, 12, 108, 14, "#3f95bb");
        canvas.Rect(4, 56, 108, 8, "#d8b880").Rect(10, 54, 20, 2, "#d8b880").Rect(66, 54, 26, 2, "#d8b880");

        // The very small castle, and some weeds.
        canvas.Box(80, 38, 22, 18, "#9c93a6").Rect(80, 34, 4, 6, "#9c93a6").Rect(88, 34, 4, 6, "#9c93a6").Rect(98, 34, 4, 6, "#9c93a6").Rect(88, 46, 6, 10, "#2a2440");
        canvas.Rect(16, 32, 2, 24, "#4f8447").Rect(20, 38, 2, 18, "#64994f").Rect(12, 42, 2, 14, "#64994f").Rect(68, 40, 2, 16, "#4f8447");

        foreach (var (x, color) in Fish)
        {
            var fish = new PixelCanvas { Position = new Vector2(x, 48) };
            fish.Rect(-4, -2, 8, 6, color).Rect(-2, -4, 4, 10, color).Rect(-8, -4, 4, 4, color).Rect(-8, 2, 4, 4, color).Rect(2, -1, 2, 2, "#1c1820");
            canvas.AddChild(fish);
            swimmers.Add(fish);
        }

        // Ohm lives beside the castle.
        swimmers[^1].Position = new Vector2(58, 48);
        canvas.AddChild(new PixelCanvas().Rect(10, 14, 2, 26, new Color(1, 1, 1, 0.35f)).Rect(14, 14, 2, 14, new Color(1, 1, 1, 0.25f)));
    }
}
