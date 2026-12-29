using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Player;

/// <summary>
/// Paints the player the way they chose to look. The pictures in sprites/player come from player.py: a body, and layers with hair
/// and clothes to put on top of it. Most pixels there are codes, that say which part they belong to and how light they are.
/// For now the player chooses between a few ready-made figures instead: see <see cref="Figures"/>.
/// </summary>
public static class PlayerPainter
{
    private const int CellWidth = 40;
    private const int CellHeight = 66;
    private const int Columns = 12;
    private const int Rows = 3;
    private const int FirstSitting = 10;
    private const int SheetWidth = CellWidth * Columns;
    private const int SheetHeight = CellHeight * Rows;

    /// <summary>The alpha of a pixel that is a code: red is the number of one of the <see cref="Tones"/>.</summary>
    private const byte CodeAlpha = 254;

    /// <summary>The alpha of a pixel that takes away what is under it, such as the hair that doesn't fit in a hat.</summary>
    private const byte HoleAlpha = 253;

    private static readonly Vector2I PortraitSize = new(60, 78);

    private enum Part { Hair, Skin, Top, Pants, Shoes, Hat }

    /// <summary>One of the few colours a part is painted in: the one the player chose, darker, and then a bit closer to another colour.</summary>
    private record Tone(Part Part, float Darker = 0, string Towards = "#000000", float Amount = 0);

    // The same order as TONES in player.py.
    private static readonly Tone[] Tones =
    [
        new(Part.Hair, 0.42f, "#2a1648", 0.18f), new(Part.Hair, 0.2f, "#2a1648", 0.1f), new(Part.Hair), new(Part.Hair, 0, "#ffd8a8", 0.15f),
        new(Part.Skin, 0.26f, "#8a3048", 0.18f), new(Part.Skin, 0.11f, "#c05848", 0.12f), new(Part.Skin), new(Part.Skin, 0.42f, "#8a2030", 0.42f),
        new(Part.Top, 0.38f, "#2a1648", 0.2f), new(Part.Top, 0.18f, "#2a1648", 0.1f), new(Part.Top), new(Part.Top, 0, "#ffe8c8", 0.13f),
        new(Part.Pants, 0.36f, "#2a1648", 0.18f), new(Part.Pants), new(Part.Pants, 0, "#ffe8c8", 0.13f),
        new(Part.Shoes, 0.55f, "#2a1648", 0.25f), new(Part.Shoes, 0.3f, "#2a1648", 0.12f), new(Part.Shoes), new(Part.Shoes, 0, "#ffffff", 0.3f),
        new(Part.Hat, 0.36f, "#2a1648", 0.18f), new(Part.Hat), new(Part.Hat, 0, "#ffe8c8", 0.18f)
    ];

    // How much lower the head is in each picture: it bobs up and down in the walk.
    private static readonly int[] Bob = [1, 1, 0, 0, 1, 1, 0, 0];

    private static readonly Dictionary<string, byte[]> Layers = new();
    private static PlayerProfile? _painted;
    private static ImageTexture? _sheet;
    private static ImageTexture? _portrait;

    /// <summary>
    /// The figures from PixelLab: characters/player.png, player_2.png and so on. A new one only needs its picture. They have no layers,
    /// so hair and clothes can't be chosen. Take all of them away, and those choices are back.
    /// </summary>
    public static IReadOnlyList<int> Figures { get; } = Enumerable.Range(1, 9).TakeWhile(number => ArtStyle.Find(PictureOf(number)) != null).ToList();

    private static string PictureOf(int figure) => figure == 1 ? "characters/player" : $"characters/player_{figure}";

    /// <summary>All pictures of the player, in the same places as in the sheets of everybody else. Null if the pictures are missing.</summary>
    public static Texture2D? Sheet(PlayerProfile player)
    {
        Paint(player);
        return _sheet;
    }

    public static Texture2D? Portrait(PlayerProfile player)
    {
        Paint(player);
        return _portrait;
    }

    // Only the last one is kept. In the character creator there is a new one for every click.
    private static void Paint(PlayerProfile player)
    {
        if (player == _painted)
            return;

        _painted = player;
        _sheet = _portrait = null;
        if ((Load(PictureOf(player.FigureOrClosest())) ?? Load(PictureOf(1))) is { } figure)
        {
            Keep(figure);
            return;
        }

        if (Load("player/body") is not { } body)
            return;

        var tones = Tones.Select(tone => Mix(ColorOf(player, tone.Part), tone)).ToArray();
        var pixels = new byte[SheetWidth * SheetHeight * 4];
        AddLayer(pixels, body, tones);
        if (player.Clothes != Clothes.Hoodie)
            AddLayer(pixels, NameOf(player.Clothes), tones);
        if (player.Gender == Gender.Woman)
            MakeSlimmer(pixels);
        foreach (var name in HeadLayersOf(player))
            AddLayer(pixels, name, tones);
        MakeShorter(pixels, player.Height switch { Height.Tall => 0, Height.Medium => 2, _ => 4 });

        Keep(pixels);
    }

    private static void Keep(byte[] pixels)
    {
        var image = Image.CreateFromData(SheetWidth, SheetHeight, false, Image.Format.Rgba8, pixels);
        _sheet = ImageTexture.CreateFromImage(image);
        _portrait = PaintPortrait(image);
    }

    private static IEnumerable<string> HeadLayersOf(PlayerProfile player)
    {
        if (player.Gender == Gender.Woman)
            yield return "lashes";
        if (player.FacialHair != FacialHair.None)
            yield return NameOf(player.FacialHair);
        yield return NameOf(player.Hair);
        if (player.HasGlasses)
            yield return "glasses";
        if (player.Headwear != Headwear.None)
            yield return NameOf(player.Headwear);
    }

    private static string NameOf(Enum choice) => choice.ToString().ToLowerInvariant();

    private static byte[]? Load(string name)
    {
        if (Layers.TryGetValue(name, out var pixels))
            return pixels;
        if (ArtStyle.Find(name)?.GetImage() is not { } image)
            return null;

        image.Convert(Image.Format.Rgba8);
        return image.GetWidth() == SheetWidth && image.GetHeight() == SheetHeight ? Layers[name] = image.GetData() : null;
    }

    private static void AddLayer(byte[] pixels, string name, Color[] tones)
    {
        if (Load($"player/{name}") is { } layer)
            AddLayer(pixels, layer, tones);
    }

    private static void AddLayer(byte[] pixels, byte[] layer, Color[] tones)
    {
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var alpha = layer[i + 3];
            if (alpha == 0)
                continue;

            if (alpha == CodeAlpha)
            {
                var color = tones[layer[i]];
                pixels[i] = (byte)color.R8;
                pixels[i + 1] = (byte)color.G8;
                pixels[i + 2] = (byte)color.B8;
            }
            else
            {
                Array.Copy(layer, i, pixels, i, 3);
            }

            pixels[i + 3] = alpha == HoleAlpha ? (byte)0 : (byte)255;
        }
    }

    private static Color Mix(Color color, Tone tone) => color.Darkened(tone.Darker).Lerp(new Color(tone.Towards), tone.Amount);

    private static Color ColorOf(PlayerProfile player, Part part) => new(part switch
    {
        Part.Hair => player.HairColor,
        Part.Skin => player.SkinColor,
        Part.Top => player.TopColor,
        Part.Pants => player.PantsColor,
        Part.Shoes => player.ShoeColor,
        _ => player.HatColor
    });

    // --- The body ---

    private static int HeadStart(int column)
    {
        var isWalking = column is > 0 and <= 8;
        return column >= FirstSitting ? 16 : 3 + (isWalking ? Bob[column - 1] : 0);
    }

    /// <summary>From the front and the back, one column of pixels is taken out on each side below the head.</summary>
    private static void MakeSlimmer(byte[] pixels)
    {
        for (var row = 1; row < Rows; row++)
            for (var column = 0; column < Columns; column++)
                for (var y = HeadStart(column) + 16; y < CellHeight; y++)
                {
                    var line = Offset(column, row, 0, y);
                    Array.Copy(pixels, line, pixels, line + 4, 16 * 4);
                    Array.Copy(pixels, line + 24 * 4, pixels, line + 23 * 4, 16 * 4);
                }
    }

    /// <summary>Rows are taken out of the legs, and everything above moves down.</summary>
    private static void MakeShorter(byte[] pixels, int rows)
    {
        for (var cell = 0; cell < Columns * Rows; cell++)
        {
            var (column, row) = (cell % Columns, cell / Columns);
            for (var i = 0; i < rows; i++)
            {
                var knee = column >= FirstSitting ? 57 : HeadStart(column) + (i % 2 == 0 ? 53 : 50);
                for (var y = knee; y > 0; y--)
                    Array.Copy(pixels, Offset(column, row, 0, y - 1), pixels, Offset(column, row, 0, y), CellWidth * 4);
                Array.Clear(pixels, Offset(column, row, 0, 0), CellWidth * 4);
            }
        }
    }

    private static int Offset(int column, int row, int x, int y) =>
        ((row * CellHeight + y) * SheetWidth + column * CellWidth + x) * 4;

    // --- The portrait ---

    /// <summary>Head and shoulders from the picture that looks at you, like bust() in townsfolk.py: every pixel is four in the portrait.</summary>
    private static ImageTexture PaintPortrait(Image sheet)
    {
        const int spaceAbove = 4;
        var size = PortraitSize / 2;

        var figure = sheet.GetRegion(new Rect2I(0, CellHeight, CellWidth, CellHeight));
        var top = figure.GetUsedRect().Position.Y;
        var bust = figure.GetRegion(new Rect2I((CellWidth - size.X) / 2, top, size.X, size.Y - spaceAbove));
        bust.Resize(bust.GetWidth() * 2, bust.GetHeight() * 2, Image.Interpolation.Nearest);

        var portrait = ArtStyle.Find("portraits/backdrop")?.GetImage() ?? Image.CreateEmpty(PortraitSize.X, PortraitSize.Y, false, Image.Format.Rgba8);
        portrait.Convert(Image.Format.Rgba8);
        portrait.BlendRect(bust, new Rect2I(Vector2I.Zero, bust.GetSize()), new Vector2I(0, spaceAbove * 2));
        return ImageTexture.CreateFromImage(portrait);
    }
}
