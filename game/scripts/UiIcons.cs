using System.Collections.Generic;
using Godot;
using RepairGame.Core.Devices;

/// <summary>Small one-coloured symbols for buttons and labels. They are white here, and get their colour where they are used.</summary>
public static class UiIcons
{
    private const int Pixel = 2;

    // One letter per pixel, everything but a dot is drawn.
    private static readonly Dictionary<string, string[]> Symbols = new()
    {
        ["battery"] = ["...###...", ".#######.", ".#.....#.", ".#..#..#.", ".#.##..#.", ".#..##.#.", ".#..#..#.", ".#.....#.", ".#######."],
        ["screen"] = [".#######.", ".#.....#.", ".#...#.#.", ".#..#..#.", ".#.....#.", ".#.....#.", ".#######.", ".###.###.", ".#######."],
        ["port"] = ["..#...#..", "..#...#..", ".#######.", ".#######.", ".#######.", "..#####..", "...###...", "....#....", "....#...."],
        ["board"] = ["..#.#.#..", ".#######.", "##.....##", ".#.###.#.", "##.###.##", ".#.###.#.", "##.....##", ".#######.", "..#.#.#.."],
        ["camera"] = [".........", "..###....", "#########", "###...###", "##.###.##", "##.###.##", "###...###", "#########", "........."],
        ["keyboard"] = [".........", "#########", "#.#.#.#.#", "#########", "##.#.#.##", "#########", "##.....##", "#########", "........."],
        ["fan"] = ["..##.....", "..###..##", "...##.###", ".....###.", ".##.#.##.", ".###.....", "###.##...", "##..###..", ".....##.."],
        ["phone"] = ["..#####..", "..#...#..", "..#...#..", "..#...#..", "..#...#..", "..#...#..", "..#####..", "..##.##..", "..#####.."],
        ["tablet"] = ["#########", "#.......#", "#.......#", "#.......#", "#.......#", "#.......#", "#########", "####.####", "#########"],
        ["laptop"] = [".#######.", ".#.....#.", ".#.....#.", ".#.....#.", ".#.....#.", ".#######.", ".........", "#########", "#########"],
        ["clock"] = ["..#####..", ".#.....#.", "#...#...#", "#...#...#", "#...###.#", "#.......#", "#.......#", ".#.....#.", "..#####.."],
        ["no"] = ["..#####..", ".##...##.", "###....##", "#.##....#", "#..##...#", "#...##..#", "##...####", ".##...##.", "..#####.."],
        ["cross"] = [".........", ".##...##.", ".###.###.", "..#####..", "...###...", "..#####..", ".###.###.", ".##...##.", "........."],
        ["yes"] = [".........", ".......##", "......##.", ".....##..", "##..##...", ".####....", "..##.....", ".........", "........."],
        ["coin"] = ["..#####..", ".#######.", "###...###", "##.######", "##...####", "####..###", "###..####", ".#######.", "..#####.."],
        ["wrench"] = [".....##..", "....##...", "....##..#", "....#####", "...#####.", "..###....", ".###.....", "###......", "##......."],
        ["door"] = [".######..", ".#....#..", ".#....#..", ".#....#..", ".#...##..", ".#....#..", ".#....#..", ".#....#..", "########."],
        ["cup"] = ["..#..#...", "...#..#..", ".........", "#######..", "#######.#", "#######.#", "########.", ".#####...", "........."],
        ["left"] = [".....##..", "....##...", "...##....", "..##.....", "..##.....", "...##....", "....##...", ".....##..", "........."],
        ["right"] = ["..##.....", "...##....", "....##...", ".....##..", ".....##..", "....##...", "...##....", "..##.....", "........."]
    };

    private static readonly Dictionary<string, Texture2D> Textures = new();

    public static Texture2D Get(string name)
    {
        if (Textures.TryGetValue(name, out var known))
            return known;

        var symbol = Symbols[name];
        var image = Image.CreateEmpty(symbol[0].Length, symbol.Length, false, Image.Format.Rgba8);
        for (var y = 0; y < symbol.Length; y++)
            for (var x = 0; x < symbol[y].Length; x++)
                if (symbol[y][x] != '.')
                    image.SetPixel(x, y, Colors.White);
        image.Resize(image.GetWidth() * Pixel, image.GetHeight() * Pixel, Image.Interpolation.Nearest);
        return Textures[name] = ImageTexture.CreateFromImage(image);
    }

    public static Texture2D For(ComponentType part) => Get(part switch
    {
        ComponentType.Battery => "battery",
        ComponentType.Screen => "screen",
        ComponentType.ChargingPort => "port",
        ComponentType.Motherboard => "board",
        ComponentType.Camera => "camera",
        ComponentType.Keyboard => "keyboard",
        _ => "fan"
    });

    public static Texture2D For(DeviceModel model) => Get(model.Category switch
    {
        DeviceCategory.Tablet => "tablet",
        DeviceCategory.Laptop => "laptop",
        _ => "phone"
    });

    /// <summary>The symbol beside a text, in the middle of the line.</summary>
    public static TextureRect Create(Texture2D icon, Color color) => new()
    {
        Texture = icon,
        Modulate = color,
        StretchMode = TextureRect.StretchModeEnum.KeepCentered,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };
}
