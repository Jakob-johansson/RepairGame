using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Draws pixel art in the same style as the repair bench: thin dark outlines, a light edge at the top and left,
/// cut corners, calm surfaces and wood with wavy grain. Used for rooms and buildings until there are real sprites.
/// Everything is drawn by one node, which is much lighter than one node per rectangle.
/// </summary>
public partial class PixelCanvas : Node2D
{
    /// <summary>One art pixel is this many screen pixels. Sprites in town/ and characters/ are scaled by this too.</summary>
    public const int Pixel = 2;

    private readonly List<(Rect2 Rect, Color Color)> _rects = new();

    // --- Basic shapes ---

    public PixelCanvas Rect(float x, float y, float width, float height, string color) =>
        Rect(x, y, width, height, new Color(color));

    public PixelCanvas Rect(float x, float y, float width, float height, Color color)
    {
        if (width > 0 && height > 0)
            _rects.Add((new Rect2(x, y, width, height), color));
        return this;
    }

    /// <summary>A raised part: dark outline with cut corners, light from the top left.</summary>
    public PixelCanvas Box(float x, float y, float width, float height, string color)
    {
        var fill = new Color(color);
        CutRect(x, y, width, height, fill.Darkened(0.62f));
        Rect(x + 2, y + 2, width - 4, height - 4, fill);
        Rect(x + 4, y + 2, width - 8, 2, fill.Lightened(0.28f));
        Rect(x + 2, y + 4, 2, height - 8, fill.Lightened(0.16f));
        Rect(x + 4, y + height - 4, width - 8, 2, fill.Darkened(0.2f));
        return Rect(x + width - 4, y + 4, 2, height - 8, fill.Darkened(0.2f));
    }

    /// <summary>A recess, like the compartments of the repair mat: shadow at the top left, light at the bottom.</summary>
    public PixelCanvas Inset(float x, float y, float width, float height, string color)
    {
        var fill = new Color(color);
        CutRect(x - 2, y - 2, width + 4, height + 4, fill.Lightened(0.24f));
        CutRect(x, y, width, height, fill.Darkened(0.6f));
        Rect(x + 2, y + 2, width - 4, height - 4, fill);
        Rect(x + 2, y + 2, width - 4, 4, fill.Darkened(0.22f));
        return Rect(x + 2, y + 6, 2, height - 8, fill.Darkened(0.14f));
    }

    /// <summary>A round shape with an outline and light from the top left. Used for leaves and treetops.</summary>
    public PixelCanvas Blob(float centerX, float centerY, float radiusX, float radiusY, string color)
    {
        var fill = new Color(color);
        Ellipse(centerX, centerY, radiusX, radiusY, fill.Darkened(0.55f));
        Ellipse(centerX, centerY, radiusX - 2, radiusY - 2, fill.Darkened(0.16f));
        return Ellipse(centerX - 2, centerY - 3, radiusX - 5, radiusY - 5, fill);
    }

    public PixelCanvas Ellipse(float centerX, float centerY, float radiusX, float radiusY, Color color)
    {
        for (var y = -radiusY; y < radiusY; y += 2)
        {
            var part = (y + 1) / radiusY;
            var half = Mathf.Snapped(radiusX * Mathf.Sqrt(Mathf.Max(0, 1 - part * part)), 2);
            Rect(centerX - half, centerY + y, half * 2, 2, color);
        }

        return this;
    }

    // --- Materials ---

    /// <summary>A wooden box with grain, like the desk.</summary>
    public PixelCanvas Wood(float x, float y, float width, float height, string color)
    {
        Box(x, y, width, height, color);
        return Grain(x + 6, y + 4, width - 12, height - 8, new Color(color));
    }

    /// <summary>Horizontal boards with light edges, dark gaps and notched ends.</summary>
    public PixelCanvas Planks(float x, float y, float width, float height, float boardHeight, string color)
    {
        var wood = new Color(color);
        var random = SeedAt(x, y);

        for (var top = y; top < y + height; top += boardHeight)
        {
            var visible = Mathf.Min(boardHeight, y + height - top);
            Rect(x, top, width, visible, wood);
            Rect(x, top, width, 2, wood.Lightened(0.3f));
            Rect(x, top + visible - 2, width, 2, wood.Darkened(0.45f));
            Grain(x, top + 4, width, visible - 8, wood);

            for (var end = x + random.Next(30, 130) * 2; end < x + width - 8; end += random.Next(90, 170) * 2)
            {
                Rect(end - 2, top + 2, 2, visible - 4, wood.Lightened(0.2f));
                Rect(end, top, 2, visible, wood.Darkened(0.45f));
                Rect(end + 2, top + 2, 2, visible - 4, wood.Lightened(0.3f));
                Rect(end - 2, top, 6, 2, wood.Darkened(0.45f));
            }
        }

        return this;
    }

    public PixelCanvas Bricks(float x, float y, float width, float height, string color)
    {
        var brick = new Color(color);
        var random = SeedAt(x, y);
        Rect(x, y, width, height, brick.Darkened(0.38f));

        var row = 0;
        for (var top = y; top < y + height; top += 14, row++)
        for (var left = x - row % 2 * 16; left < x + width; left += 32)
        {
            var from = Mathf.Max(left, x);
            var to = Mathf.Min(left + 30, x + width);
            var tall = Mathf.Min(12, y + height - top);
            var tint = random.Next(5) switch { 0 => brick.Darkened(0.1f), 1 => brick.Lightened(0.07f), _ => brick };

            Rect(from, top, to - from, tall, tint);
            Rect(from, top, to - from, 2, tint.Lightened(0.14f));
        }

        return this;
    }

    /// <summary>Plaster with a few cracks, wood panels along the bottom and a beam along the ceiling.</summary>
    public PixelCanvas Wall(float x, float y, float width, float height, string plaster, string wood)
    {
        const float PanelHeight = 112;
        var paint = new Color(plaster);
        var panel = new Color(wood);
        var random = SeedAt(x, width);

        Rect(x, y, width, height, paint);
        for (var i = 0; i < width / 40; i++)
        {
            var left = x + random.Next(0, (int)width / 2 - 20) * 2;
            var top = y + 40 + random.Next(0, 130) * 2;
            var tone = i % 2 == 0 ? paint.Lightened(0.08f) : paint.Darkened(0.06f);
            Rect(left, top, random.Next(6, 18) * 2, 2, tone).Rect(left + 6, top + 2, random.Next(3, 9) * 2, 2, tone);
        }

        // The corners and the ceiling are in shadow.
        for (var step = 0; step < 4; step++)
        {
            Rect(x, y, width, 20 + step * 12, new Color(0.15f, 0.08f, 0.05f, 0.08f));
            Rect(x, y, 12 + step * 14, height, new Color(0.15f, 0.08f, 0.05f, 0.05f));
            Rect(x + width - 12 - step * 14, y, 12 + step * 14, height, new Color(0.15f, 0.08f, 0.05f, 0.05f));
        }

        Wood(x - 4, y, width + 8, 18, wood);

        // Upright boards. Each one has a light edge and a dark gap.
        var panelTop = y + height - PanelHeight;
        Rect(x, panelTop, width, PanelHeight, panel);
        for (var left = x; left < x + width; left += 36)
        {
            Rect(left, panelTop, 2, PanelHeight, panel.Darkened(0.42f));
            Rect(left + 2, panelTop, 2, PanelHeight, panel.Lightened(0.16f));

            var streak = random.Next(4, 14) * 2;
            Rect(left + streak, panelTop + 20 + random.Next(0, 12) * 2, 2, 24, panel.Darkened(0.12f));
            Rect(left + streak + 2, panelTop + 42 + random.Next(0, 8) * 2, 2, 20, panel.Darkened(0.12f));
        }

        Box(x - 4, panelTop - 4, width + 8, 12, wood);
        return Box(x - 4, y + height - 14, width + 8, 16, wood);
    }

    /// <summary>A spot where the plaster has fallen off and the bricks show.</summary>
    public PixelCanvas BarePatch(float x, float y, float width, float height)
    {
        var edge = new Color("#8d6a49");
        Rect(x + 8, y - 4, width - 20, height + 8, edge).Rect(x - 4, y + 10, width + 8, height - 24, edge);
        Bricks(x + 10, y, width - 24, height, "#a0523a");
        return Bricks(x, y + 14, width, height - 28, "#a0523a");
    }

    public PixelCanvas Floor(float x, float y, float width, float height, string color)
    {
        Planks(x, y, width, height, 20, color);
        return Rect(x, y, width, 4, new Color(0.15f, 0.08f, 0.05f, 0.3f));
    }

    // --- Things ---

    /// <summary>A door with two recessed panels and a handle.</summary>
    public PixelCanvas Door(float x, float y, float width, float height, string color)
    {
        Wood(x - 10, y - 10, width + 20, height + 10, "#875535");
        Box(x, y, width, height, color);
        Inset(x + 12, y + 14, width - 24, height * 0.36f, color);
        Inset(x + 12, y + height * 0.56f, width - 24, height * 0.34f, color);
        Box(x + width - 14, y + height * 0.46f, 8, 14, "#5a4a30");
        return Rect(x + width - 12, y + height * 0.48f, 4, 6, "#e6bd5a");
    }

    /// <summary>A ceiling lamp with soft light below it.</summary>
    public PixelCanvas Lamp(float x, float ceiling, float floor)
    {
        // Three cones of light that get wider towards the floor.
        var top = ceiling + 58;
        foreach (var spread in new[] { 0.24f, 0.36f, 0.48f })
        for (var y = top; y < floor; y += 4)
        {
            var half = Mathf.Snapped(18 + (y - top) * spread, 2);
            Rect(x - half, y, half * 2, Mathf.Min(4, floor - y), new Color(1f, 0.84f, 0.52f, 0.05f));
        }

        Rect(x - 1, ceiling, 2, 34, "#261a0e");
        Box(x - 6, ceiling + 28, 12, 10, "#797979");
        for (var row = 0; row < 8; row++)
            Rect(x - 12 - row * 3, ceiling + 36 + row * 2, 24 + row * 6, 2, row == 0 ? "#6296c4" : row == 7 ? "#18304a" : "#305e8a");
        return Rect(x - 14, ceiling + 52, 28, 4, "#ffe9a8").Rect(x - 8, ceiling + 56, 16, 2, "#fff6d8");
    }

    /// <summary>A leafy plant in a clay pot.</summary>
    public PixelCanvas Plant(float x, float floor)
    {
        foreach (var (reach, height, color) in new[]
        {
            (-30, 58, "#3f6e3a"), (30, 54, "#3f6e3a"), (-20, 78, "#4f8447"), (22, 74, "#4f8447"),
            (-8, 90, "#64994f"), (10, 86, "#64994f"), (-34, 40, "#4f8447"), (34, 38, "#4f8447")
        })
            Leaf(x, floor - 38, reach, height - 38, new Color(color));

        Box(x - 18, floor - 40, 36, 10, "#b5613a");
        return Box(x - 14, floor - 32, 28, 32, "#b5613a");
    }

    /// <summary>A picture frame with a small landscape in it.</summary>
    public PixelCanvas Picture(float x, float y, float width, float height)
    {
        Wood(x, y, width, height, "#875535");
        Rect(x + 8, y + 8, width - 16, height - 16, "#a9c6cf");

        // A hill that gets wider further down.
        for (var row = 0; row < 6; row++)
            Rect(x + width * 0.35f - 6 - row * 2, y + height - 28 + row * 2, 12 + row * 4, 2, "#7d9a6a");

        Rect(x + 8, y + height - 16, width - 16, 8, "#5f8450");
        return Ellipse(x + width - 20, y + 18, 5, 5, new Color("#f5dc8c"));
    }

    /// <summary>A round wall clock. It always says closing time, which is what everybody hopes.</summary>
    public PixelCanvas Clock(float centerX, float centerY, float radius) =>
        Ellipse(centerX, centerY, radius, radius, new Color("#261a0e"))
            .Ellipse(centerX, centerY, radius - 2, radius - 2, new Color("#a66e43"))
            .Ellipse(centerX, centerY, radius - 7, radius - 7, new Color("#f0e8d6"))
            .Rect(centerX - 1, centerY - radius + 10, 2, 4, "#5a4636").Rect(centerX - 1, centerY + radius - 14, 2, 4, "#5a4636")
            .Rect(centerX - radius + 10, centerY - 1, 4, 2, "#5a4636").Rect(centerX + radius - 14, centerY - 1, 4, 2, "#5a4636")
            .Rect(centerX - 1, centerY - radius + 15, 2, radius - 15, "#261a0e")
            .Rect(centerX + 1, centerY + 1, 4, 4, "#261a0e").Rect(centerX + 5, centerY + 5, 4, 4, "#261a0e").Rect(centerX - 2, centerY - 2, 4, 4, "#a00a0a");

    public PixelCanvas Phone(float x, float y, float width, float height, string color, string screen)
    {
        Box(x, y, width, height, color);
        return Rect(x + 4, y + 5, width - 8, height - 11, screen)
            .Rect(x + 4, y + 5, 2, height - 13, new Color(screen).Lightened(0.3f));
    }

    /// <summary>A cardboard box with tape and a label.</summary>
    public PixelCanvas Carton(float x, float y, float width, float height)
    {
        Box(x, y, width, height, "#bb8350");
        Rect(x + width / 2 - 4, y + 2, 8, height - 4, "#d7a16c");
        return Rect(x + 6, y + height - 14, 10, 6, "#e8dcc8");
    }

    public PixelCanvas Computer(float x, float y)
    {
        Box(x + 16, y + 40, 20, 10, "#5d5d5d").Box(x + 8, y + 48, 36, 6, "#797979");
        return Box(x, y, 52, 42, "#b8b2b2").Inset(x + 6, y + 6, 40, 26, "#1f4a3c")
            .Rect(x + 12, y + 14, 18, 2, "#7fd0a0").Rect(x + 12, y + 18, 26, 2, "#7fd0a0").Rect(x + 12, y + 22, 12, 2, "#7fd0a0")
            .Rect(x + 40, y + 36, 4, 2, "#a00a0a");
    }

    public override void _Draw()
    {
        foreach (var (rect, color) in _rects)
            DrawRect(rect, color);
    }

    // --- Helpers ---

    private void CutRect(float x, float y, float width, float height, Color color)
    {
        Rect(x + 2, y, width - 4, 2, color);
        Rect(x, y + 2, width, height - 4, color);
        Rect(x + 2, y + height - 2, width - 4, 2, color);
    }

    // Long, gently bent lines, alternating darker and lighter than the wood.
    private PixelCanvas Grain(float x, float y, float width, float height, Color wood)
    {
        if (width < 24 || height < 6)
            return this;

        var random = SeedAt(x, y);
        var count = Mathf.Clamp((int)(width * height / 2200), 1, 60);

        for (var i = 0; i < count; i++)
        {
            var length = Mathf.Min(width, random.Next(16, 80) * 2);
            var left = x + random.Next(0, (int)((width - length) / 2) + 1) * 2;
            var bend = Mathf.Min(height * 0.4f, 9) * (random.Next(2) == 0 ? 1 : -1);
            var middle = y + height * (0.25f + 0.5f * (float)random.NextDouble());
            var color = i % 2 == 0 ? wood.Darkened(0.2f) : wood.Lightened(0.13f);

            // Steps at the same height are drawn as one long rectangle.
            var (runStart, runY) = (0f, float.NaN);
            for (var step = 0f; step <= length; step += 2)
            {
                var part = step / length * 2 - 1;
                var lineY = Mathf.Clamp(Mathf.Snapped(middle + bend * (part * part - 0.5f), 2), y, y + height - 2);
                if (lineY == runY && step < length)
                    continue;

                if (!float.IsNaN(runY))
                    Rect(left + runStart, runY, step - runStart, 2, color);
                (runStart, runY) = (step, lineY);
            }
        }

        return this;
    }

    // A leaf that rises from the pot and bends outwards.
    private void Leaf(float x, float y, float reach, float height, Color color)
    {
        for (var step = 0; step <= 20; step++)
        {
            var part = step / 20f;
            var leafX = Mathf.Snapped(x + reach * part * part, 2);
            var leafY = Mathf.Snapped(y - height * Mathf.Sin(part * 2.2f), 2);
            var size = part is < 0.15f or > 0.85f ? 4 : 8;
            Rect(leafX - size / 2, leafY - 2, size, 6, color.Darkened(0.3f));
            Rect(leafX - size / 2, leafY - 2, size, 4, color);
            Rect(leafX - size / 2, leafY - 2, size / 2, 2, color.Lightened(0.2f));
        }
    }

    // The same place always gets the same pattern.
    private static Random SeedAt(float x, float y) => new((int)(x * 31 + y * 17) & 0xffff);
}
