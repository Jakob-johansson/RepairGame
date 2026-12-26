using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Player;

public enum Facing
{
    Down,
    Up,
    Side
}

/// <summary>
/// Pictures of people: assets/sprites/characters/&lt;name&gt;.png, such as grandma_inga.png. Whoever has none looks like stranger.png.
/// A sheet has rows for side, down and up, and columns for standing, eight steps, reaching, sitting and drinking.
/// </summary>
public static class CharacterArt
{
    public const string Player = "player";

    private const int CellWidth = 40;
    private const int CellHeight = 66;
    private const int WalkFrames = 9;

    private static readonly Dictionary<string, Texture2D[]> Cache = new();

    // The player can change clothes, so their pictures are only kept as long as they come from the same sheet.
    private static readonly Dictionary<Facing, Texture2D[]> PlayerCache = new();
    private static Texture2D? _playerSheet;

    /// <summary>The first picture is standing still, the others are the walk.</summary>
    public static Texture2D[] Frames(string name, Facing facing)
    {
        if (name == Player)
            return PlayerFrames(facing);

        var key = $"{name}/{facing}";
        return Cache.TryGetValue(key, out var frames) ? frames : Cache[key] = CutWalk(FindSheet(name), facing);
    }

    private static Texture2D[] PlayerFrames(Facing facing)
    {
        var sheet = FindSheet(Player);
        if (sheet != _playerSheet)
        {
            _playerSheet = sheet;
            PlayerCache.Clear();
        }

        return PlayerCache.TryGetValue(facing, out var frames) ? frames : PlayerCache[facing] = CutWalk(sheet, facing);
    }

    /// <summary>One picture of somebody who isn't in the game yet, for the character creator.</summary>
    public static Texture2D PlayerFrame(PlayerProfile player, int frame, Facing facing) =>
        Cut(PlayerPainter.Sheet(player) ?? FindSheet("stranger"), frame, RowOf(facing));

    private static int RowOf(Facing facing) => facing switch { Facing.Side => 0, Facing.Down => 1, _ => 2 };

    private static Texture2D[] CutWalk(Texture2D sheet, Facing facing) =>
        Enumerable.Range(0, WalkFrames).Select(column => (Texture2D)Cut(sheet, column, RowOf(facing))).ToArray();

    /// <summary>An arm reaching for something.</summary>
    public static Texture2D Reaching(string name) => Cut(FindSheet(name), WalkFrames, 0);

    /// <summary>On a chair with a cup, seen from the side. There is one picture with the cup on the table and one with it at the mouth.</summary>
    public static Texture2D Sitting(string name, bool drinks) => Cut(FindSheet(name), WalkFrames + (drinks ? 2 : 1), 0);

    private static Texture2D FindSheet(string name) =>
        (name == Player ? PlayerPainter.Sheet(GameSession.Instance.Workshop.Player) : null)
        ?? ArtStyle.Find($"characters/{name.ToLowerInvariant().Replace(' ', '_')}")
        ?? ArtStyle.Find("characters/stranger")
        ?? CreatePlaceholder();

    private static ImageTexture CreatePlaceholder()
    {
        var image = Image.CreateEmpty(CellWidth * (WalkFrames + 3), CellHeight * 3, false, Image.Format.Rgba8);
        for (var column = 0; column < WalkFrames + 3; column++)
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
