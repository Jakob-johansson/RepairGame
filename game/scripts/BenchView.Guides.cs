using System.Collections.Generic;
using Godot;

// Repair by hand: what shows the way when something is heated, opened, glued or cleaned.
// Everything is drawn in small pixels right on the device, so it looks like the glue itself and not like buttons.
public partial class BenchView
{
    /// <summary>The size of one drawn pixel on the screen.</summary>
    private const float Dot = 2f;

    /// <summary>How far the dashes wander in a second, in pixels of the screen.</summary>
    private const float DashSpeed = 14f;
    private const int DashLength = 12;

    // From cold to hot. Few colours, like in the pictures.
    private static readonly Color[] WarmthColors =
        [new("#6f6a9c"), new("#94587e"), new("#c8584e"), new("#f08a3c"), new("#ffc25a")];

    private static readonly Color HintColor = new("#ffb84a");
    private static readonly Color GuideShadow = new("#1a1426");

    /// <summary>One step along the edge of the device.</summary>
    /// <param name="Along">How far around the edge it is, 0-1, clockwise from the top left corner.</param>
    /// <param name="Out">The way out from the device.</param>
    private readonly record struct EdgeStep(Vector2 Position, float Along, float Distance, Vector2 Out);

    private readonly List<EdgeStep> _edge = new();
    private Rect2 _edgeRect;

    /// <summary>The same way around as <see cref="HeatSpot"/>, but with round corners and a step for every pixel.</summary>
    private List<EdgeStep> Edge
    {
        get
        {
            var rect = ClosedBodyRect.Grow(-3);
            if (rect == _edgeRect && _edge.Count > 0)
                return _edge;

            _edgeRect = rect;
            _edge.Clear();
            _edge.AddRange(StepsAround(rect, IsPhone ? 12f : 8f));
            return _edge;
        }
    }

    /// <summary>Clockwise around something with round corners, one step for every pixel.</summary>
    private static IEnumerable<EdgeStep> StepsAround(Rect2 rect, float radius)
    {
        var inner = rect.Grow(-radius);
        var length = (rect.Size.X + rect.Size.Y) * 2;
        for (var distance = 0f; distance < length; distance += Dot)
        {
            var point = PointOnEdge(rect, distance);
            var center = point.Clamp(inner.Position, inner.End);
            var outwards = (point - center).Normalized();
            yield return new EdgeStep(center + outwards * radius, distance / length, distance, outwards);
        }
    }

    private static Vector2 PointOnEdge(Rect2 edge, float along) =>
        along < edge.Size.X ? edge.Position + new Vector2(along, 0)
        : (along -= edge.Size.X) < edge.Size.Y ? new Vector2(edge.End.X, edge.Position.Y + along)
        : (along -= edge.Size.Y) < edge.Size.X ? new Vector2(edge.End.X - along, edge.End.Y)
        : new Vector2(edge.Position.X, edge.End.Y - (along - edge.Size.X));

    private static float Seconds => Time.GetTicksMsec() / 1000f;

    /// <summary>True on the dashes of a line that slowly moves forward, to show that something should follow it.</summary>
    private static bool IsOnDash(float distance) =>
        Mathf.PosMod(distance - Seconds * DashSpeed, DashLength * 2) < DashLength;

    /// <summary>One pixel, on the same grid as all the others.</summary>
    /// <summary>The layer that is being drawn right now: the hands, or something at the soldering station.</summary>
    private CanvasItem _drawOn = null!;

    private void DrawDot(Vector2 at, Color color, float size = Dot) =>
        _drawOn.DrawRect(new Rect2((at / Dot).Floor() * Dot, Vector2.One * size), color);

    /// <summary>A small picture made of text: every letter is a pixel, and a space is nothing.</summary>
    private void DrawPixels(Vector2 center, string[] rows, System.Func<char, Color> colorOf, float alpha = 1)
    {
        var corner = center - new Vector2(rows[0].Length, rows.Length) * Dot / 2;
        for (var y = 0; y < rows.Length; y++)
            for (var x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] == ' ')
                    continue;
                var color = colorOf(rows[y][x]);
                DrawDot(corner + new Vector2(x, y) * Dot, color with { A = color.A * alpha });
            }
    }

    // --- Heat ---

    /// <summary>The warmth between two spots is somewhere between theirs, so the glow has no steps in it.</summary>
    private float WarmthAt(float along)
    {
        var place = along * HeatSpotCount;
        var spot = (int)place;
        return Mathf.Lerp(_warmth[spot % HeatSpotCount], _warmth[(spot + 1) % HeatSpotCount], place - spot);
    }

    /// <summary>The glue under the edge starts to glow, from purple to yellow.</summary>
    private void DrawHeat()
    {
        for (var i = 0; i < Edge.Count; i++)
        {
            var warmth = WarmthAt(Edge[i].Along);
            if (warmth > 0.02f)
                DrawWarmth(Edge[i], i, warmth);
            else if (IsOnDash(Edge[i].Distance))
                DrawDot(Edge[i].Position, HintColor with { A = 0.75f });
        }
    }

    /// <summary>One warm pixel of an edge, with hot air and steam around it.</summary>
    private void DrawWarmth(EdgeStep step, int number, float warmth)
    {
        var flicker = (int)(Seconds * 8);
        var color = WarmthColors[Mathf.Clamp((int)(warmth * WarmthColors.Length), 0, WarmthColors.Length - 1)];
        DrawDot(step.Position, color);
        DrawDot(step.Position - step.Out * Dot, color with { A = 0.55f });

        // The warm air around it: loose pixels that never stay in the same place.
        if (warmth > 0.4f && (number * 7 + flicker * 5) % 11 < 4)
            DrawDot(step.Position + step.Out * Dot * (1 + (number + flicker) % 3), color with { A = 0.45f });
        if (warmth > 0.7f && number % 17 == 0)
            DrawSteam(step.Position, number);
    }

    private void DrawSteam(Vector2 from, int seed)
    {
        var age = Mathf.PosMod(Seconds * 0.8f + seed * 0.37f, 1);
        var at = from + new Vector2(Mathf.Round(Mathf.Sin(age * 6 + seed) * 2) * Dot, -age * 26);
        DrawDot(at, new Color("#fff0d8", 0.4f * (1 - age)), age < 0.5f ? Dot * 2 : Dot);
    }

    // --- Opening ---

    /// <summary>The spot that is closest to a step. After the last one it's the first again.</summary>
    private static int SpotAt(EdgeStep step, int count) => Mathf.RoundToInt(step.Along * count) % count;

    /// <summary>The warm glue glows until the pick has been there. Then there is a gap, with light on the lifted glass.</summary>
    private void DrawPrySpots(float alpha)
    {
        foreach (var step in Edge)
        {
            if (_isLoose[SpotAt(step, PrySpotCount)])
            {
                DrawDot(step.Position, GuideShadow);
                DrawDot(step.Position + step.Out * Dot, GuideShadow);
                DrawDot(step.Position - step.Out * Dot, new Color("#d8f0ff", 0.9f));
            }
            else
            {
                DrawDot(step.Position, WarmthColors[3] with { A = 0.5f + 0.3f * alpha });
                if (IsOnDash(step.Distance))
                    DrawDot(step.Position + step.Out * Dot, WarmthColors[4] with { A = alpha });
            }
        }
    }

    // --- Glue ---

    /// <summary>A string of glue, a little uneven like from a real tube. Where there is none yet, thin dashes show the way.</summary>
    private void DrawGlue(float alpha)
    {
        for (var i = 0; i < Edge.Count; i++)
        {
            var step = Edge[i];
            if (!Device.Assembly.IsGlued && !_hasGlue[SpotAt(step, HeatSpotCount)])
            {
                if (IsOnDash(step.Distance))
                    DrawDot(step.Position, HintColor with { A = 0.45f + 0.4f * alpha });
                continue;
            }

            var isThick = i % 9 < 5;
            DrawDot(step.Position - step.Out * Dot * 2, GuideShadow with { A = 0.5f });
            DrawDot(step.Position - step.Out * Dot, new Color("#cdbb8c"));
            DrawDot(step.Position, new Color("#f2e6c0"));
            if (isThick)
                DrawDot(step.Position + step.Out * Dot, new Color("#dccb9c"));
            if (i % 9 is 1 or 2)
                DrawDot(step.Position, Colors.White);
        }
    }

    // --- Screws ---

    private static readonly string[] ScrewHead =
    [
        "  ooooo  ",
        " ohhhhmo ",
        "ohhmmmmmo",
        "ohmmmmmmo",
        "ohmmmmmmo",
        "ommmmmmso",
        "ommmmmsso",
        " ommmsso ",
        "  ooooo  "
    ];

    private static readonly string[] ScrewHole =
    [
        " ooo ",
        "oooos",
        "oooos",
        "oooos",
        " sss "
    ];

    // A laptop has room for small ones only.
    private static readonly string[] SmallScrewHead =
    [
        " ooo ",
        "ohhmo",
        "ohmmo",
        "ommso",
        " ooo "
    ];

    private static readonly string[] SmallScrewHole =
    [
        "ooo",
        "ooo",
        "sss"
    ];

    private void DrawScrew(Vector2 at, float turned, float glow)
    {
        var (head, hole, slot, reach) = IsScrewed ? (SmallScrewHead, SmallScrewHole, 1, 8) : (ScrewHead, ScrewHole, 2, 11);
        if (turned >= 1)
        {
            DrawPixels(at, hole, pixel => pixel == 'o' ? new Color("#120e1c") : new Color("#8e8aa8"));
            return;
        }

        // Corners around the screw instead of a ring, so the metal can still be seen.
        foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
        {
            var place = at + corner * reach - Vector2.One;
            DrawDot(place, HintColor with { A = glow });
            DrawDot(place - new Vector2(corner.X * Dot, 0), HintColor with { A = glow });
            DrawDot(place - new Vector2(0, corner.Y * Dot), HintColor with { A = glow });
        }

        // It lifts a little on its way out.
        var lift = new Vector2(0, -Mathf.Round(turned * 3) * Dot / 2);
        DrawPixels(at + new Vector2(2, 2) - lift, head, _ => GuideShadow, 0.35f);
        DrawPixels(at + lift, head, pixel => pixel switch
        {
            'o' => new Color("#2a2438"),
            'h' => new Color("#f0eefc"),
            's' => new Color("#8480a0"),
            _ => new Color("#bcb8d0")
        });

        var direction = Vector2.FromAngle(0.6f - turned * Mathf.Tau * (IsWatch ? 1 : 2));
        for (var i = -slot; i <= slot; i++)
            DrawDot(at + lift + direction * i * Dot, new Color("#2a2438"));
    }

    // --- Where a part goes ---

    /// <summary>Corners around an empty place, with a faint light in the middle.</summary>
    private void DrawFrame(Rect2 rect, Color color)
    {
        _drawOn.DrawRect(rect.Grow(-Dot), new Color(color, color.A * 0.13f));
        var length = Mathf.Clamp(Mathf.Min(rect.Size.X, rect.Size.Y) * 0.3f, 6, 22);
        foreach (var (corner, x, y) in new[]
            {
                (rect.Position, 1, 1), (new Vector2(rect.End.X, rect.Position.Y), -1, 1),
                (new Vector2(rect.Position.X, rect.End.Y), 1, -1), (rect.End, -1, -1)
            })
        {
            // The corner itself is cut, like on the panels.
            for (var i = Dot; i <= length; i += Dot)
            {
                DrawDot(corner + new Vector2(i * x, 0), color);
                DrawDot(corner + new Vector2(0, i * y), color);
            }
        }
    }

    // --- Lint and green crust ---

    /// <summary>Balls of dust from a pocket: soft, uneven, and with a loose thread or two.</summary>
    private static readonly string[][] LintShapes =
    [
        ["  l  ", " lmm ", "lmmmd", " mmd ", "  d l"],
        ["l  l ", " lmmd", "lmmmd", " dmd "],
        [" lm ", "lmmd", " dd "],
        ["t   ", " tt ", "   t", "  t "],
        ["lm", "md"]
    ];

    private static readonly string[][] CrustShapes =
    [
        [" gl ", "gglg", " dg "],
        ["gl  ", "dglg", "  dg"],
        ["lg", "gd"]
    ];

    private static Color LintColorOf(char pixel) => pixel switch
    {
        'l' => new Color("#d9d4de"),
        'd' => new Color("#6e6880"),
        't' => new Color("#8fa6c8"), // a thread from a pair of jeans
        _ => new Color("#a7a1b2")
    };

    private static Color CrustColorOf(char pixel) => pixel switch
    {
        'l' => new Color("#8fe0c0"),
        'd' => new Color("#24705f"),
        _ => new Color("#3fa58c")
    };
}
