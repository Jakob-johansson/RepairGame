using Godot;

/// <summary>
/// Frames and buttons for the menus, drawn pixel by pixel in the size of the rooms.
/// The corners and edges keep their size and only the middle is stretched (Godot calls that a nine patch).
/// </summary>
public static class PixelFrame
{
    private const int Size = 16;
    private const int Pixel = 2;

    private static readonly Color Outline = new("#120f1c");
    private static readonly Color Brass = new("#a8743f");
    private static readonly Color BrassLight = new("#d9a566");
    private static readonly Color BrassDark = new("#6d4728");

    /// <summary>A dark blue plate in a brass frame, with a rivet in every corner.</summary>
    public static StyleBoxTexture CreatePanel(Color fill)
    {
        var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var edge = DistanceToEdge(x, y);
                image.SetPixel(x, y, edge switch
                {
                    0 => Outline,
                    1 => x == 1 || y == 1 ? BrassLight : BrassDark,
                    2 => Outline,
                    3 => fill.Lightened(0.06f),
                    _ => fill
                });
            }

        foreach (var (cornerX, cornerY) in new[] { (0, 0), (Size - 5, 0), (0, Size - 5), (Size - 5, Size - 5) })
        {
            image.FillRect(new Rect2I(cornerX, cornerY, 5, 5), Outline);
            image.FillRect(new Rect2I(cornerX + 1, cornerY + 1, 3, 3), Brass);
            image.SetPixel(cornerX + 1, cornerY + 1, BrassLight);
            image.SetPixel(cornerX + 3, cornerY + 3, BrassDark);
            image.SetPixel(cornerX + 2, cornerY + 2, Outline);
        }
        CutCorners(image);
        return ToBox(image, margin: 6, contentX: 0, contentY: 0);
    }

    /// <summary>A button with light on its upper edge. Pressed ones are dark there instead.</summary>
    public static StyleBoxTexture CreateButton(Color fill, Color edge, bool isPressed = false)
    {
        var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
                image.SetPixel(x, y,
                    DistanceToEdge(x, y) == 0 ? edge
                    : y == 1 ? (isPressed ? fill.Darkened(0.3f) : fill.Lightened(0.18f))
                    : y == Size - 2 && !isPressed ? fill.Darkened(0.3f)
                    : fill);
        CutCorners(image);
        return ToBox(image, margin: 3, contentX: 10, contentY: 4);
    }

    private static int DistanceToEdge(int x, int y) => Mathf.Min(Mathf.Min(x, y), Mathf.Min(Size - 1 - x, Size - 1 - y));

    private static void CutCorners(Image image)
    {
        foreach (var x in new[] { 0, Size - 1 })
            foreach (var y in new[] { 0, Size - 1 })
                image.SetPixel(x, y, Colors.Transparent);
    }

    private static StyleBoxTexture ToBox(Image image, int margin, int contentX, int contentY)
    {
        image.Resize(Size * Pixel, Size * Pixel, Image.Interpolation.Nearest);
        var box = new StyleBoxTexture { Texture = ImageTexture.CreateFromImage(image) };
        box.SetTextureMarginAll(margin * Pixel);
        box.ContentMarginLeft = box.ContentMarginRight = contentX;
        box.ContentMarginTop = box.ContentMarginBottom = contentY;
        return box;
    }
}
