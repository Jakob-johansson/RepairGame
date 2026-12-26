using Godot;

/// <summary>The lights that the town paid for, hanging from lamp to lamp along Main Street. One of them blinks.</summary>
public partial class StreetLights : Node2D
{
    private const float Top = 322f;
    private const float Sag = 34f;
    private const int BlinkingLight = 9;

    private static readonly float[] Poles = [110, 440, 700, 920, 1100, 1360, 1490];
    private static readonly string[] Lights = ["#ffd890", "#ff9a78", "#a8d4ff", "#ffe8b0"];

    private readonly bool _isOn;
    private double _time;

    public StreetLights() : this(false) { }

    public StreetLights(bool isOn) => _isOn = isOn;

    public override void _Process(double delta)
    {
        // Twice a second is enough for something that only blinks.
        var before = (int)(_time * 2);
        _time += delta;
        if (_isOn && (int)(_time * 2) != before)
            QueueRedraw();
    }

    public override void _Draw()
    {
        // Between the lamps it hangs on hooks in the walls.
        for (var i = 1; i < Poles.Length; i += 2)
        {
            DrawRect(new Rect2(Poles[i] - 4, Top - 6, 8, 8), new Color("#2a2438"));
            DrawRect(new Rect2(Poles[i] - 2, Top - 4, 4, 4), new Color("#8a8498"));
        }

        var number = 0;
        for (var i = 0; i + 1 < Poles.Length; i++)
        {
            var width = Poles[i + 1] - Poles[i];
            for (var x = 0f; x < width; x += PixelCanvas.Pixel)
            {
                var y = HeightAt(x / width);
                DrawRect(new Rect2(Poles[i] + x, y, 2, 2), new Color("#2a2438"));
                if ((int)x % 24 == 12)
                    DrawLight(new Vector2(Poles[i] + x, y + 2), number++);
            }
        }
    }

    // A wire hangs like a very flat arch turned upside down.
    private static float HeightAt(float part) => Mathf.Round((Top + Sag * 4 * part * (1 - part)) / 2) * 2;

    private void DrawLight(Vector2 position, int number)
    {
        var color = new Color(Lights[number % Lights.Length]);
        var isLit = _isOn && (number != BlinkingLight || (int)(_time * 2) % 5 != 0);
        if (isLit)
        {
            DrawRect(new Rect2(position + new Vector2(-4, 0), new Vector2(10, 6)), new Color(color, 0.25f));
            DrawRect(new Rect2(position + new Vector2(-2, -2), new Vector2(6, 10)), new Color(color, 0.25f));
        }

        DrawRect(new Rect2(position, new Vector2(2, 2)), new Color("#2a2438"));
        DrawRect(new Rect2(position + new Vector2(-2, 2), new Vector2(4, 4)), isLit ? color : color.Darkened(0.35f));
    }
}
