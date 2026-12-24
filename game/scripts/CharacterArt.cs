using System.Collections.Generic;
using System.Linq;
using Godot;

public enum Facing
{
    Down,
    Up,
    Side
}

/// <summary>The colours that tell people apart until they have sprites of their own.</summary>
public sealed record CharacterLook(
    string Name, string Hair, string Shirt, string Pants, string Skin = "#e8b98f", bool LongHair = false, bool Bun = false)
{
    public static readonly CharacterLook Player = new("player", "#5a3a28", "#d08a45", "#3f4a63");

    private static readonly CharacterLook[] People =
    [
        new("Grandma Inga", "#d9d6d2", "#9b6a9e", "#6d4a72", Bun: true),
        new("Sune", "#6d6a66", "#3d4a45", "#2c2f36", "#d8a67c"),
        new("Agneta", "#c98a3f", "#4f7cac", "#3c4454", LongHair: true),
        new("Mehmet", "#2b2320", "#5f8f5a", "#4a4038", "#c98f63"),
        new("Lisa", "#8e3f2e", "#e0b44f", "#46597a", LongHair: true),
        new("Kevin", "#e0c078", "#c0504d", "#39424f"),
        new("Emelie", "#8a4a38", "#4a4a5e", "#3a4468", Bun: true),
        new("Ralf", "#2b2430", "#5a3048", "#2e2e40", "#d8a67c"),
        new("Viggo", "#e0c078", "#c0403a", "#2c2f36"),
        new("Nilla", "#b5532f", "#3f7a6a", "#46402f", LongHair: true),
        new("Seller 1", "#8b8782", "#8a5a3c", "#3c4454"),
        new("Seller 2", "#5a3a28", "#c98aa0", "#46597a", LongHair: true),
        new("Seller 3", "#2b2320", "#a67c09", "#373636", "#c98f63"),
        new("Oskar", "#b5653a", "#3f6a8c", "#3a3854"),
        new("Fatima", "#2b2028", "#8c4a6a", "#33344a", "#c48c60", LongHair: true),
        new("Hugo", "#5a4030", "#6a8a4a", "#46424e"),
        new("Ellen", "#d8b468", "#5a8a8c", "#3b4c7c", LongHair: true),
        new("Goran", "#8b8782", "#6a4a3a", "#3a3854", "#d49a70"),
        new("Amina", "#2a2026", "#c88a3a", "#4a3a5a", "#8a5a40", Bun: true),
        new("Nils", "#c8b070", "#4a5a7c", "#2f2f42"),
        new("Maja", "#6a3a2c", "#a85a8c", "#38498a", Bun: true),
        new("Tariq", "#1f1a20", "#7a3c3c", "#383e58", "#c48c60"),
        new("Sonja", "#c4c0cc", "#4a7a6a", "#4a3a62", Bun: true),
        new("Axel", "#3a2a26", "#c8a03c", "#38498a"),
        new("Ines", "#4a2a24", "#c0584a", "#33344a", "#d49a70", LongHair: true),
        new("Bengt", "#a8a4a8", "#3c5a44", "#4a424e"),
        new("Linnea", "#e0c484", "#7a6aa8", "#46597a", LongHair: true),
        new("Otto", "#6d6a66", "#4a4a6a", "#3a3038"),
        new("Yasmin", "#30202a", "#3a8a7a", "#3b4c7c", "#8a5a40", LongHair: true)
    ];

    public static CharacterLook For(string name) =>
        People.FirstOrDefault(p => p.Name == name) ?? new CharacterLook(name, "#4a352a", "#8064a2", "#3c4454");
}

/// <summary>
/// Pictures of people. Put a png in assets/sprites/characters to replace the drawn one, with the feet at the bottom:
/// "grandma_inga.png" for the rooms (facing right), and "grandma_inga_down.png", "_up" and "_side" for the town.
/// </summary>
public static class CharacterArt
{
    private const string Folder = "res://assets/sprites/characters/";
    private const string Outline = "#261a0e";

    // A sheet in the evening style: rows for side, down and up, and columns for standing, eight steps and reaching.
    private const int CellWidth = 40;
    private const int CellHeight = 66;
    private const int WalkFrames = 9;

    private static readonly Dictionary<string, Texture2D[]> Cache = new();

    // One letter per pixel: H hair, h shaded hair, S skin, E eye, T shirt, D shaded shirt, P pants, B shoes.
    private static readonly string[] RoomBody =
    [
        "...HHHHH....", "..HHHHHHH...", ".HHHHHHHHH..", ".HHHHSSSSH..", ".HHHSSSESS..", ".HHSSSSESS..",
        ".HHSSSSSSS..", "..HSSSSSS...", "....SSSS....", "...TTTTTT...", "..TTTTTTTT..", "..TDDTTTTT..",
        "..TDDTTTTT..", "..TDDTTTTT..", "..TDDTTTTT..", "...SSTTTT...", "..PPPPPPPP.."
    ];

    private static readonly string[][] RoomLegs =
    [
        ["..PPPPPPP...", "..PPP.PPP...", "..PPP.PPP...", "..PPP.PPP...", "..BBBBBBBB.."],
        ["..PPPPPPPP..", ".PPPP.PPPP..", ".PPP...PPP..", "PPP....PPP..", "BBB....BBBB."],
        ["..PPPPPPP...", "...PPPPP....", "...PPPPP....", "...PPPPP....", "...BBBBBB..."]
    ];

    private static readonly string[] TownFront =
    [
        "...HHHHHH...", "..HHHHHHHH..", "..HHHHHHHH..", "..HSSSSSSH..", "..HSESSESH..", "..HSSSSSSH..", "...SSSSSS...",
        "..TTTTTTTT..", ".TTTTTTTTTT.", ".TDTTTTTTDT.", ".SDTTTTTTDS.", "..PPPPPPPP.."
    ];

    private static readonly string[] TownBack =
    [
        "...HHHHHH...", "..HHHHHHHH..", "..HHHHHHHH..", "..HHHHHHHH..", "..HHHHHHHH..", "..HHHHHHHH..", "...SSSSSS...",
        "..TTTTTTTT..", ".TTTTTTTTTT.", ".TDTTTTTTDT.", ".SDTTTTTTDS.", "..PPPPPPPP.."
    ];

    private static readonly string[] TownSide =
    [
        "...HHHHHH...", "..HHHHHHHH..", "..HHHHHHHH..", "..HHHSSSSS..", "..HHSSSESS..", "..HHSSSSSS..", "...SSSSSS...",
        "...TTTTTT...", "...TDDTTT...", "...TDDTTT...", "...TSSTTT...", "...PPPPPP..."
    ];

    private static readonly string[][] TownLegs =
    [
        ["..PPP..PPP..", "..BBB..BBB.."],
        ["..PPP..PPP..", "..BBB......."],
        ["..PPP..PPP..", ".......BBB.."]
    ];

    private static readonly string[][] TownSideLegs =
    [
        ["...PPPPPP...", "...BBBBBB..."],
        ["..PPP..PPP..", "..BB....BBB."],
        ["....PPPP....", "....BBBB...."]
    ];

    /// <summary>The first picture is standing still, the others are steps. A sprite file has only one picture.</summary>
    public static Texture2D[] ForRoom(CharacterLook look) =>
        FromSheet(look, Facing.Side) ?? Get(look, "", () => Frames(look, WithHair(look, RoomBody, 1, 1), RoomLegs));

    public static Texture2D[] ForTown(CharacterLook look, Facing facing) => FromSheet(look, facing) ?? facing switch
    {
        Facing.Up => Get(look, "_up", () => Frames(look, WithHair(look, TownBack, 2, 8), TownLegs)),
        Facing.Side => Get(look, "_side", () => Frames(look, WithHair(look, TownSide, 2, 1), TownSideLegs)),
        _ => Get(look, "_down", () => Frames(look, WithHair(look, TownFront, 1, 10), TownLegs))
    };

    /// <summary>An arm reaching for something, or null if there is no such picture.</summary>
    public static Texture2D? Reaching(CharacterLook look) =>
        FindSheet(look) is { } sheet ? Cut(sheet, WalkFrames, 0) : null;

    private static Texture2D? FindSheet(CharacterLook look) =>
        ArtStyle.Find($"characters/{FileName(look)}") ?? ArtStyle.Find("characters/stranger");

    private static Texture2D[]? FromSheet(CharacterLook look, Facing facing)
    {
        if (FindSheet(look) is not { } sheet)
            return null;

        var key = $"modern/{look.Name}/{facing}";
        if (Cache.TryGetValue(key, out var frames))
            return frames;

        var row = facing switch { Facing.Side => 0, Facing.Down => 1, _ => 2 };
        return Cache[key] = Enumerable.Range(0, WalkFrames).Select(column => Cut(sheet, column, row)).ToArray();
    }

    private static Texture2D Cut(Texture2D sheet, int column, int row) => new AtlasTexture
    {
        Atlas = sheet,
        Region = new Rect2(column * CellWidth, row * CellHeight, CellWidth, CellHeight)
    };

    private static string FileName(CharacterLook look) => look.Name.ToLowerInvariant().Replace(' ', '_');

    private static Texture2D[] Get(CharacterLook look, string suffix, System.Func<Texture2D[]> draw)
    {
        var key = FileName(look) + suffix;
        if (Cache.TryGetValue(key, out var textures))
            return textures;

        var path = $"{Folder}{key}.png";
        return Cache[key] = ResourceLoader.Exists(path) ? [GD.Load<Texture2D>(path)] : draw();
    }

    // Long hair hangs down over the shoulders, a bun sits on top of the head.
    private static string[] WithHair(CharacterLook look, string[] body, int left, int right)
    {
        var rows = body.ToArray();

        if (look.LongHair)
            for (var y = 6; y <= 9; y++)
                rows[y] = Paint(Paint(rows[y], left, 'H'), right, 'H');

        return look.Bun ? ["....HHHH....", "....HHHH....", "....hhhh....", .. rows] : rows;
    }

    private static string Paint(string row, int index, char letter) =>
        row[..index] + letter + row[(index + 1)..];

    private static Texture2D[] Frames(CharacterLook look, string[] body, string[][] legs) =>
        legs.Select(l => Draw(look, [.. body, .. l])).ToArray<Texture2D>();

    private static ImageTexture Draw(CharacterLook look, string[] rows)
    {
        var colors = new Dictionary<char, Color>
        {
            ['H'] = new(look.Hair),
            ['h'] = new Color(look.Hair).Darkened(0.35f),
            ['S'] = new(look.Skin),
            ['E'] = new(Outline),
            ['T'] = new(look.Shirt),
            ['D'] = new Color(look.Shirt).Darkened(0.22f),
            ['P'] = new(look.Pants),
            ['B'] = new("#4a3025")
        };

        var fine = Smooth(rows);
        var width = fine.GetLength(0) + 2;
        var height = fine.GetLength(1) + 2;
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);

        char At(int x, int y) =>
            x >= 0 && y >= 0 && x < fine.GetLength(0) && y < fine.GetLength(1) ? fine[x, y] : '.';

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var (column, row) = (x - 1, y - 1);
            var letter = At(column, row);

            if (letter == '.')
            {
                if (At(column - 1, row) != '.' || At(column + 1, row) != '.' || At(column, row - 1) != '.' || At(column, row + 1) != '.')
                    image.SetPixel(x, y, new Color(Outline));
                continue;
            }

            // Light from the top left, like everything on the repair bench.
            var color = colors[letter];
            if (letter != 'E' && At(column, row - 1) != letter && At(column, row - 1) is not ('E' or 'D'))
                color = color.Lightened(0.2f);
            else if (letter != 'E' && (At(column + 1, row) == '.' || At(column, row + 1) is not ('E' or '.') && At(column, row + 1) != letter))
                color = color.Darkened(0.2f);

            image.SetPixel(x, y, color);
        }

        return ImageTexture.CreateFromImage(image);
    }

    // Doubles the resolution and rounds off the corners (the classic Scale2x method for pixel art).
    private static char[,] Smooth(string[] rows)
    {
        var fine = new char[rows[0].Length * 2, rows.Length * 2];

        char At(int x, int y) =>
            y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length ? rows[y][x] : '.';

        for (var y = 0; y < rows.Length; y++)
        for (var x = 0; x < rows[0].Length; x++)
        {
            var (here, up, right, left, down) = (At(x, y), At(x, y - 1), At(x + 1, y), At(x - 1, y), At(x, y + 1));
            fine[x * 2, y * 2] = left == up && left != down && up != right ? up : here;
            fine[x * 2 + 1, y * 2] = up == right && up != left && right != down ? right : here;
            fine[x * 2, y * 2 + 1] = down == left && down != right && left != up ? left : here;
            fine[x * 2 + 1, y * 2 + 1] = right == down && right != up && down != left ? down : here;
        }

        return fine;
    }
}
