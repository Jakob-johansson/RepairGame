using Godot;
using RepairGame.Core.Shop;

/// <summary>The reputation as five stars, where the last one can be partly filled.</summary>
public partial class StarRating : TextureProgressBar
{
    private const int Stars = 5;
    private const int StarSize = 11;
    private const int StepBetween = StarSize + 1;

    private static readonly string[] Star =
    [
        ".....#.....",
        "....###....",
        "....###....",
        "###########",
        ".#########.",
        "..#######..",
        "...#####...",
        "..#######..",
        "..###.###..",
        ".##.....##.",
        "..........."
    ];

    public StarRating()
    {
        MinValue = Reputation.Min;
        MaxValue = Reputation.Max;
        TextureUnder = CreateStars(ArtStyle.Pick("#5a4030", "#3a3560"));
        TextureProgress = CreateStars("#f0b848");
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    private static ImageTexture CreateStars(string color)
    {
        var image = Image.CreateEmpty(Stars * StepBetween - 1, StarSize, false, Image.Format.Rgba8);

        for (var star = 0; star < Stars; star++)
            for (var y = 0; y < StarSize; y++)
                for (var x = 0; x < StarSize; x++)
                    if (Star[y][x] == '#')
                        image.SetPixel(star * StepBetween + x, y, new Color(color));

        // The same size of pixels as everything else in the game.
        image.Resize(image.GetWidth() * PixelCanvas.Pixel, image.GetHeight() * PixelCanvas.Pixel, Image.Interpolation.Nearest);
        return ImageTexture.CreateFromImage(image);
    }
}
