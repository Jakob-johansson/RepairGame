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

    public void Clear()
    {
        _rects.Clear();
        QueueRedraw();
    }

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

    public PixelCanvas Floor(float x, float y, float width, float height, string color)
    {
        Planks(x, y, width, height, 20, color);
        return Rect(x, y, width, 4, new Color(0.15f, 0.08f, 0.05f, 0.3f));
    }

    // --- Things ---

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
