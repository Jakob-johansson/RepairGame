using System.Collections.Generic;
using Godot;
using RepairGame.Core.Days;

/// <summary>A small bubble with a symbol: what a customer wants, or how they feel when they leave.</summary>
public partial class SpeechBubble : Node2D
{
    private const int SymbolSize = 9;

    // Every symbol is a picture made of letters, one per pixel. Colours tells what they mean, and a dot is empty.
    private static readonly Dictionary<char, Color> Colours = new()
    {
        ['#'] = new Color("#2b2440"),
        ['r'] = new Color("#d0484e"),
        ['b'] = new Color("#4a86c8"),
        ['y'] = new Color("#e0a030"),
        ['g'] = new Color("#4c9a58")
    };

    private static readonly Dictionary<CustomerWish, string[]> Symbols = new()
    {
        [CustomerWish.NoPower] =
            [".........", "########.", "#......#.", "#rr....##", "#rr....##", "#rr....##", "#......#.", "########.", "........."],
        [CustomerWish.Screen] =
            [".#######.", ".#bb#bb#.", ".#bb#bb#.", ".#b#bbb#.", ".#bb#bb#.", ".#bbb#b#.", ".#bb#bb#.", ".#######.", ".###.###."],
        [CustomerWish.Charging] =
            ["....yyy..", "...yyy...", "..yyy....", ".yyyyyy..", "...yyy...", "..yyy....", "..yy.....", ".yy......", ".y......."],
        [CustomerWish.Camera] =
            [".........", "..###....", "#########", "#..###..#", "#.#bbb#.#", "#.#bbb#.#", "#..###..#", "#########", "........."],
        [CustomerWish.Keyboard] =
            [".........", ".........", "#########", "#.#.#.#.#", "##.#.#.##", "#.#####.#", "#########", ".........", "........."],
        [CustomerWish.Game] =
            [".........", ".#######.", "#bbbbbbb#", "#b#bbbrb#", "####bbbb#", "#b#bbrbb#", "#bb###bb#", ".##...##.", "........."],
        [CustomerWish.Heat] =
            ["....r....", "...rr....", "...rrr...", "..rryrr..", ".rryyrr..", ".rryyyrr.", ".rryyyrr.", "..rryrr..", "...rrr..."],
        [CustomerWish.Apps] =
            ["#########", "#.......#", "#.rr.bb.#", "#.rr.bb.#", "#.......#", "#.gg.yy.#", "#.gg.yy.#", "#.......#", "#########"],
        [CustomerWish.Pulse] =
            [".........", ".........", "....r....", "....r....", "...r.r...", "rrrr.r.rr", ".....r.r.", "......r..", "........."],
        [CustomerWish.Water] =
            ["....b....", "...bb....", "...bbb...", "..bbbbb..", ".bbbbbbb.", ".b.bbbbb.", ".b.bbbbb.", "..b.bbb..", "...bbb..."],
        [CustomerWish.Pickup] =
            [".........", ".......gg", "......ggg", ".....ggg.", "gg..ggg..", "ggggg....", ".ggg.....", "..g......", "........."],
        [CustomerWish.Promise] =
            [".........", ".rr...rr.", "rrrr.rrrr", "rrrrrrrrr", "rrrrrrrrr", ".rrrrrrr.", "..rrrrr..", "...rrr...", "....r...."],
        [CustomerWish.Buying] =
            ["...yyy...", "..yyyyy..", ".yy###yy.", ".y#yyyyy.", ".yy###yy.", ".yyyyy#y.", ".yy###yy.", "..yyyyy..", "...yyy..."]
    };

    private static readonly string[] HappyFace =
        [".........", "..#...#..", "..#...#..", ".........", ".........", ".g.....g.", "..g...g..", "...ggg...", "........."];

    private static readonly string[] SadFace =
        [".........", "..#...#..", "..#...#..", ".........", "...rrr...", "..r...r..", ".r.....r.", ".........", "........."];

    // Something new to read.
    private static readonly string[] News =
        ["...rrr...", "...rrr...", "...rrr...", "...rrr...", "...rrr...", "...rrr...", ".........", "...rrr...", "...rrr..."];

    private string[] _symbol = HappyFace;

    public void Show(CustomerWish wish) => Show(Symbols[wish]);

    public void ShowMood(bool happy) => Show(happy ? HappyFace : SadFace);

    public void ShowNews() => Show(News);

    private void Show(string[] symbol)
    {
        _symbol = symbol;
        QueueRedraw();
    }

    // The origin is the tip of the bubble, just above the name.
    public override void _Draw()
    {
        var outline = new Color("#2b2440");
        var paper = new Color("#f4eef8");

        // Cut corners: a wide and a tall rectangle on top of each other.
        Fill(-7, -18, 15, 15, outline);
        Fill(-8, -17, 17, 13, outline);
        Fill(-1, -3, 3, 1, outline);
        Fill(0, -2, 1, 1, outline);
        Fill(-7, -17, 15, 13, paper);
        Fill(0, -4, 1, 2, paper);

        for (var y = 0; y < SymbolSize; y++)
            for (var x = 0; x < SymbolSize; x++)
                if (Colours.TryGetValue(_symbol[y][x], out var colour))
                    Fill(x - 4, y - 15, 1, 1, colour);
    }

    private void Fill(int x, int y, int width, int height, Color color) =>
        DrawRect(new Rect2(new Vector2(x, y) * PixelCanvas.Pixel, new Vector2(width, height) * PixelCanvas.Pixel), color);
}
