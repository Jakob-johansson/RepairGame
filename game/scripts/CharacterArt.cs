using System.Collections.Generic;
using System.Linq;
using Godot;

public enum Facing
{
    Down,
    Up,
    Side
}

/// <summary>
/// Pictures of people: assets/sprites/characters/&lt;name&gt;.png, such as grandma_inga.png. Whoever has none looks like stranger.png.
/// A sheet has rows for side, down and up, and columns for standing, eight steps and reaching.
/// </summary>
public static class CharacterArt
{
    public const string Player = "player";

    private const int CellWidth = 40;
    private const int CellHeight = 66;
    private const int WalkFrames = 9;

    private static readonly Dictionary<string, Texture2D[]> Cache = new();

    /// <summary>The first picture is standing still, the others are the walk.</summary>
    public static Texture2D[] Frames(string name, Facing facing)
    {
        var key = $"{name}/{facing}";
        if (Cache.TryGetValue(key, out var frames))
            return frames;

        var sheet = FindSheet(name);
        var row = facing switch { Facing.Side => 0, Facing.Down => 1, _ => 2 };
        return Cache[key] = Enumerable.Range(0, WalkFrames).Select(column => Cut(sheet, column, row)).ToArray();
    }

    /// <summary>An arm reaching for something.</summary>
    public static Texture2D Reaching(string name) => Cut(FindSheet(name), WalkFrames, 0);

    private static Texture2D FindSheet(string name) =>
        ArtStyle.Find($"characters/{name.ToLowerInvariant().Replace(' ', '_')}")
        ?? ArtStyle.Find("characters/stranger")
        ?? CreatePlaceholder();

    private static ImageTexture CreatePlaceholder()
    {
        var image = Image.CreateEmpty(CellWidth * (WalkFrames + 1), CellHeight * 3, false, Image.Format.Rgba8);
        for (var column = 0; column <= WalkFrames; column++)
            for (var row = 0; row < 3; row++)
                image.FillRect(new Rect2I(column * CellWidth + 12, row * CellHeight + 8, 16, CellHeight - 8), new Color("#8064a2"));
        return ImageTexture.CreateFromImage(image);
    }

    private static AtlasTexture Cut(Texture2D sheet, int column, int row) => new()
    {
        Atlas = sheet,
        Region = new Rect2(column * CellWidth, row * CellHeight, CellWidth, CellHeight)
    };
}
