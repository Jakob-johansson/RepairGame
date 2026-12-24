using System;
using Godot;

/// <summary>
/// Cracks in the glass, drawn on top of a screen of any size: from the corner it landed on, out over the glass.
/// Drawn in code, so every phone, tablet and laptop has them without pictures of their own.
/// </summary>
public partial class ScreenCracks : Control
{
    /// <summary>The same pixel size as the things on the bench.</summary>
    private const float Pixel = 2.4f;

    /// <param name="glass">The part of the screen that is glass, as shares of its size.</param>
    public static ScreenCracks On(Control screen, Rect2 glass) => new()
    {
        Position = screen.Size * glass.Position,
        Size = screen.Size * glass.Size,
        ClipContents = true,
        MouseFilter = MouseFilterEnum.Ignore
    };

    public override void _Draw()
    {
        // Always the same cracks, or they would jump around every time the bench is drawn again.
        var random = new Random(5);
        var landed = Size * new Vector2(0.74f, 0.2f);
        var reach = Size.Length();
        var arms = new Vector2[9][];

        for (var arm = 0; arm < arms.Length; arm++)
        {
            var angle = Mathf.Tau * (arm + random.NextSingle() * 0.6f) / arms.Length;
            var length = reach * (0.3f + random.NextSingle() * 0.6f);
            var points = arms[arm] = new Vector2[6];
            points[0] = landed;
            for (var i = 1; i < points.Length; i++)
            {
                angle += (random.NextSingle() - 0.5f) * 0.55f;
                points[i] = points[i - 1] + Vector2.FromAngle(angle) * length * i / 15;
                DrawCrack(points[i - 1], points[i], 0.95f - i * 0.1f);
            }
        }

        // The web around the place where it landed.
        for (var ring = 1; ring <= 2; ring++)
        {
            for (var arm = 0; arm < arms.Length; arm++)
            {
                if (random.Next(4) > 0)
                    DrawCrack(arms[arm][ring], arms[(arm + 1) % arms.Length][ring], 0.6f);
            }
        }

        DrawRect(new Rect2(Snap(landed) - Vector2.One * Pixel, Vector2.One * Pixel * 3), new Color("#eef4ff"));
    }

    private void DrawCrack(Vector2 from, Vector2 to, float alpha)
    {
        var steps = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / Pixel));
        for (var i = 0; i <= steps; i++)
        {
            var at = Snap(from.Lerp(to, (float)i / steps));
            DrawRect(new Rect2(at + Vector2.One * Pixel, Vector2.One * Pixel), new Color(0.03f, 0.03f, 0.08f, alpha * 0.5f));
            DrawRect(new Rect2(at, Vector2.One * Pixel), new Color(0.82f, 0.88f, 0.98f, alpha));
        }
    }

    private static Vector2 Snap(Vector2 point) => (point / Pixel).Floor() * Pixel;
}
