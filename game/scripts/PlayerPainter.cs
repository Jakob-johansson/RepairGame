using System;
using System.Collections.Generic;
using Godot;
using RepairGame.Core.Player;

/// <summary>
/// Paints the player the way they chose to look. The pictures in sprites/player come from people.py: a figure, and layers with hair
/// and clothes to put on top of it. Most pixels there are codes, that say which part they belong to and how light they are.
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

    /// <summary>The alpha of a pixel that is a code. See ColorCodes in people.py.</summary>
    private const byte CodeAlpha = 254;

    private const int PortraitSize = 56;

    // How much lower the head is in each picture: it bobs up and down in the walk.
    private static readonly int[] Bob = [1, 1, 0, 0, 1, 1, 0, 0];

    private static readonly Dictionary<string, byte[]> Layers = new();
    private static PlayerProfile? _painted;
    private static ImageTexture? _sheet;
    private static ImageTexture? _portrait;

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
        var isCombed = player.Hair != HairStyle.Messy;
        if (Load(isCombed ? "player/neat" : "player/messy") is not { } figure)
            return;

        var colors = new[]
        {
            new Color(player.HairColor), new Color(player.SkinColor), new Color(player.TopColor), new Color(player.PantsColor),
            new Color(player.ShoeColor), new Color("#e8dcc8"), new Color(player.HatColor)
        };
        var pixels = new byte[SheetWidth * SheetHeight * 4];
        AddLayer(pixels, figure, colors);
        KeepUsualColors(pixels, figure, colors);
        foreach (var name in LayersOf(player))
        {
            if (Load($"player/{name}") is { } layer)
                AddLayer(pixels, layer, colors);
        }

        if (player.Gender == Gender.Woman)
            MakeSlimmer(pixels);
        MakeShorter(pixels, player.Height switch { Height.Tall => 0, Height.Medium => 2, _ => 4 });

        var image = Image.CreateFromData(SheetWidth, SheetHeight, false, Image.Format.Rgba8, pixels);
        _sheet = ImageTexture.CreateFromImage(image);
        _portrait = PaintPortrait(image);
    }

    private static IEnumerable<string> LayersOf(PlayerProfile player)
    {
        if (player.Gender == Gender.Woman)
            yield return "lashes";
        if (player.FacialHair != FacialHair.None)
            yield return NameOf(player.FacialHair);
        if (player.HasGlasses)
            yield return "glasses";
        if (player.Hair is HairStyle.Long or HairStyle.Bun)
            yield return NameOf(player.Hair);
        if (player.Clothes != Clothes.Hoodie)
            yield return NameOf(player.Clothes);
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

    private static void AddLayer(byte[] pixels, byte[] layer, Color[] colors)
    {
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var alpha = layer[i + 3];
            if (alpha == 0)
                continue;

            var color = alpha == CodeAlpha
                ? Mix(colors[layer[i]], layer[i + 1] / 100f, isShade: layer[i + 2] == 1)
                : new Color(layer[i] / 255f, layer[i + 1] / 255f, layer[i + 2] / 255f);
            pixels[i] = (byte)color.R8;
            pixels[i + 1] = (byte)color.G8;
            pixels[i + 2] = (byte)color.B8;
            pixels[i + 3] = 255;
        }
    }

    /// <summary>The same two ways to change a colour as in people.py.</summary>
    private static Color Mix(Color color, float light, bool isShade)
    {
        if (isShade)
            return light >= 1 ? color.Lightened(light - 1) : color.Darkened(1 - light);

        var strength = Mathf.Min(1.45f, 0.25f + 0.75f * light);
        return new Color(Mathf.Min(1, color.R * strength), Mathf.Min(1, color.G * strength), Mathf.Min(1, color.B * strength));
    }

    /// <summary>Parts in their usual colour are copied from the picture they were made from, which has more shades in it.</summary>
    private static void KeepUsualColors(byte[] pixels, byte[] figure, Color[] colors)
    {
        if (Load("characters/player") is not { } original)
            return;

        var usual = new PlayerProfile();
        var usualColors = new[] { usual.HairColor, usual.SkinColor, usual.TopColor, usual.PantsColor, usual.ShoeColor };
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (figure[i + 3] == CodeAlpha && figure[i] < usualColors.Length && colors[figure[i]] == new Color(usualColors[figure[i]]))
                Array.Copy(original, i, pixels, i, 4);
        }
    }

    // --- The body ---

    private static int HeadStart(int column, int row)
    {
        var isWalking = column is > 0 and <= 8;
        return column >= FirstSitting ? 14 : 6 + (isWalking ? Bob[column - 1] : 0);
    }

    /// <summary>From the front and the back, one column of pixels is taken out on each side below the head.</summary>
    private static void MakeSlimmer(byte[] pixels)
    {
        for (var row = 1; row < Rows; row++)
            for (var column = 0; column < Columns; column++)
                for (var y = HeadStart(column, row) + 20; y < CellHeight; y++)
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
                var knee = column >= FirstSitting ? 57 : HeadStart(column, row) + (i % 2 == 0 ? 52 : 49);
                for (var y = knee; y > 0; y--)
                    Array.Copy(pixels, Offset(column, row, 0, y - 1), pixels, Offset(column, row, 0, y), CellWidth * 4);
                Array.Clear(pixels, Offset(column, row, 0, 0), CellWidth * 4);
            }
        }
    }

    private static int Offset(int column, int row, int x, int y) =>
        ((row * CellHeight + y) * SheetWidth + column * CellWidth + x) * 4;

    // --- The portrait ---

    /// <summary>Head and shoulders from the picture that looks at you, in front of the same wall as in the other portraits.</summary>
    private static ImageTexture PaintPortrait(Image sheet)
    {
        var portrait = ArtStyle.Find("portraits/backdrop")?.GetImage() ?? Image.CreateEmpty(PortraitSize, PortraitSize, false, Image.Format.Rgba8);
        portrait.Convert(Image.Format.Rgba8);

        var figure = sheet.GetRegion(new Rect2I(0, CellHeight, CellWidth, CellHeight));
        var top = figure.GetUsedRect().Position.Y;
        var head = figure.GetRegion(new Rect2I(6, top, PortraitSize / 2, 26));
        head.Resize(PortraitSize, 52, Image.Interpolation.Nearest);
        portrait.BlendRect(head, new Rect2I(Vector2I.Zero, head.GetSize()), new Vector2I(0, 4));
        return ImageTexture.CreateFromImage(portrait);
    }
}
