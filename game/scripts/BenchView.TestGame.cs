using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;

// What a console on the bench shows on its screen, or on the TV beside the shelf. When it works there's a game to try:
// Golfen runs back and forth and catches fish. It's only for fun, nothing depends on it.
public partial class BenchView
{
    private const int FishToCatch = 6;

    private bool _isPlaying;
    private bool _hasWon;
    private int _caught;
    private float _catX;
    private bool _catLooksLeft;
    private readonly List<Vector2> _fish = new();
    private float _nextFish;
    private float _wonAt;

    private bool CanPlay => IsOn && Device.IsWorking;

    private static Rect2 ScreenRect => FromMat(HandheldGlass);

    /// <summary>The screen of the console, or the TV it's plugged into, in its own pixels.</summary>
    private Vector2I ScreenPixels => (Vector2I)(IsTvConsole ? TvGlass.Size / TvDot : ScreenRect.Size / Dot);

    private void StopPlaying()
    {
        _isPlaying = _hasWon = _isDiscOnMat = false;
        _caught = 0;
        _discOut = 0;
        _fish.Clear();
    }

    private void StartPlaying()
    {
        (_isPlaying, _hasWon, _caught, _nextFish) = (true, false, 0, 0.3f);
        _catX = ScreenPixels.X / 2f;
        _fish.Clear();
        Session.Sounds.Play("tap");
    }

    private void PlayGame(float delta)
    {
        if (!_isPlaying || !CanPlay || IsTvConsole && _place != Place.Shelf)
            return;

        var size = ScreenPixels;
        var pointer = IsTvConsole ? _tv.GetLocalMousePosition().X / TvDot : (_pointer.X - ScreenRect.Position.X) / Dot;
        var wanted = Mathf.Clamp(pointer, 7, size.X - 7);
        if (Mathf.Abs(wanted - _catX) > 1)
            _catLooksLeft = wanted < _catX;
        _catX = Mathf.MoveToward(_catX, wanted, 70 * delta);

        _nextFish -= delta;
        if (_nextFish <= 0)
        {
            _nextFish = 0.95f - _caught * 0.06f;
            _fish.Add(new Vector2(GD.RandRange(6, size.X - 6), 6));
        }

        for (var i = _fish.Count - 1; i >= 0; i--)
        {
            _fish[i] += new Vector2(0, (19 + _caught * 2.5f) * delta);
            if (_fish[i].Y > size.Y - 13 && Mathf.Abs(_fish[i].X - _catX) < 8)
            {
                _fish.RemoveAt(i);
                _caught++;
                Session.Sounds.Play("coin");
            }
            else if (_fish[i].Y > size.Y - 4)
            {
                _fish.RemoveAt(i);
            }
        }

        if (_caught < FishToCatch)
            return;

        (_isPlaying, _hasWon, _wonAt) = (false, true, Seconds);
        _fish.Clear();
        Session.Sounds.Play("right");
    }

    // --- Drawing ---

    private Vector2 _screenCorner;

    /// <summary>How big a pixel is on the screen that is being drawn.</summary>
    private float _screenDot = Dot;

    private void DrawHandheldScreen(float pulse)
    {
        (_screenCorner, _screenDot) = ((ScreenRect.Position / Dot).Floor() * Dot, Dot);
        var size = ScreenPixels;
        if (Device.GetComponent(ComponentType.Screen).IsFaulty)
        {
            // The picture is there somewhere, behind lines that shouldn't be.
            if (IsOn)
                for (var x = 3; x < size.X; x += 9)
                    FillScreen(x + x * 7 % 5, 0, 1, size.Y, new Color("#8fd0ff", 0.2f + 0.2f * Mathf.Sin(Seconds * 9 + x)));
        }
        else if (IsOn)
        {
            DrawConsoleScreen(size, pulse);
        }
    }

    private void DrawConsoleScreen(Vector2I size, float pulse)
    {
        if (CanPlay)
            DrawGame(size, pulse);
        else if (Device.Model.IsHandheld && Device.GetComponent(ComponentType.Stick) is { } stick && (stick.IsFaulty || stick.Need is not null || _isHoldingStick))
            DrawStickTest(size);
        else
            DrawProblem(size, pulse);
    }

    private void DrawProblem(Vector2I size, float pulse)
    {
        var isHandheld = Device.Model.IsHandheld;
        var isDiscFine = isHandheld || Device.GetComponent(ComponentType.DiscDrive) is { IsFaulty: false, Need: null };
        FillScreen(0, 0, size.X, size.Y, new Color(isHandheld || !isDiscFine ? "#24305a" : "#6a2430"));
        var middle = new Vector2(size.X / 2f, size.Y / 2f);
        if (isHandheld)
        {
            DrawOnScreen(middle - new Vector2(0, 7), ["#########", "#.......#", "#..# #..#", "#.......#", "#########", " # # # # "], "#8fb4e8");
            Write("NO GAME", middle + new Vector2(0, 7), new Color("#e8f0ff"));
        }
        else if (!isDiscFine)
        {
            DrawOnScreen(middle - new Vector2(0, 8), ["  #####  ", " #     # ", "#   #   #", "#  # #  #", "#   #   #", " #     # ", "  #####  "], "#8fb4e8");
            Write("NO DISC", middle + new Vector2(0, 7), new Color("#e8f0ff"));
        }
        else
        {
            DrawOnScreen(middle - new Vector2(0, 8), ["  #  ", " ##  ", " ### ", "## ##", "#   #", "## ##", " ### "], "#ffb84a");
            Write("TOO HOT", middle + new Vector2(0, 7), new Color("#ffe0c0", 0.5f + 0.5f * pulse));
        }
    }

    private void DrawStickTest(Vector2I size)
    {
        FillScreen(0, 0, size.X, size.Y, new Color("#1c2c40"));
        var middle = new Vector2(size.X / 2, size.Y / 2);
        for (var x = 3; x < size.X; x += 6)
            FillScreen(x, middle.Y, 2, 1, new Color("#34506c"));
        for (var y = 2; y < size.Y; y += 6)
            FillScreen(middle.X, y, 1, 2, new Color("#34506c"));

        var dot = StickDot;
        var isInRing = dot.Length() < RingRadius;
        for (var i = 0; i < 36; i++)
        {
            var isDone = i / 36f < _centredFor / CentreSeconds;
            var at = middle + Vector2.FromAngle(Mathf.Tau * i / 36 - Mathf.Pi / 2) * (RingRadius + 2);
            FillScreen(Mathf.Round(at.X), Mathf.Round(at.Y), 1, 1, new Color(isDone ? "#8df0a8" : isInRing ? "#ffe6b0" : "#7a94b4"));
        }

        var spot = (middle + dot).Clamp(new Vector2(3, 3), size - new Vector2(4, 4)).Round();
        DrawOnScreen(spot, [" # ", "###", " # "], isInRing ? "#8df0a8" : "#ff8a5c");
    }

    private void DrawGame(Vector2I size, float pulse)
    {
        // Dusk over a harbour, and planks to run on.
        FillScreen(0, 0, size.X, size.Y, new Color("#3a3a78"));
        FillScreen(0, size.Y * 0.45f, size.X, size.Y * 0.55f, new Color("#7a4a84"));
        FillScreen(0, size.Y * 0.68f, size.X, size.Y * 0.32f, new Color("#c8687c"));
        for (var i = 0; i < 9; i++)
            FillScreen(i * 23 % size.X, 2 + i * 11 % (size.Y / 3), 1, 1, new Color("#ffe6b0", 0.5f + 0.4f * Mathf.Sin(Seconds * 2 + i)));
        FillScreen(0, size.Y - 5, size.X, 5, new Color("#5a3a44"));
        FillScreen(0, size.Y - 5, size.X, 1, new Color("#a8705c"));

        var catX = _isPlaying ? _catX : size.X / 2f + Mathf.Sin(Seconds * 0.8f) * size.X * 0.28f;
        if (!_isPlaying)
            _catLooksLeft = Mathf.Cos(Seconds * 0.8f) < 0;
        DrawCat(new Vector2(Mathf.Round(catX), size.Y - 9), isHappy: _hasWon);

        if (_isPlaying)
        {
            foreach (var fish in _fish)
                DrawOnScreen(fish.Round(), ["## # ", "#####", "## # "], "#8fe0e8");
            for (var i = 0; i < FishToCatch; i++)
                FillScreen(size.X - 3 - i * 3, 2, 2, 2, new Color(i < _caught ? "#8fe0e8" : "#2c2a58"));
            return;
        }

        var center = new Vector2(size.X / 2, size.Y * 0.3f);
        if (_hasWon)
        {
            Write("ALL OK!", center, new Color("#ffe6b0"));
            for (var i = 0; i < 10; i++) // stars, straight up
                FillScreen(size.X / 2f + Mathf.Sin(i * 2.4f) * 20, size.Y - 10 - Mathf.PosMod((Seconds - _wonAt) * 16 + i * 7, size.Y * 0.6f), 1, 1, new Color("#ffe6b0"));
            return;
        }

        Write("CAT FISH", center - new Vector2(0, 4), new Color("#ffe6b0"));
        Write("PLAY", center + new Vector2(0, 5), new Color("#ffffff", pulse > 0.45f ? 1 : 0.25f));
    }

    /// <summary>Golfen: grey and brown, with a tail that never keeps still.</summary>
    private void DrawCat(Vector2 at, bool isHappy)
    {
        string[] cat = (int)(Seconds * 5) % 2 == 0 || !_isPlaying
            ? ["t       e e", "t      ggggb", " t     gkgkg", " gbbgggggggg", " ggbbgbbggw ", " g g    g g "]
            : [" t      e e", "t      ggggb", "t      gkgkg", " gbbgggggggg", " ggbbgbbggw ", "  gg    gg  "];
        if (isHappy)
            cat[0] = "t       e e";
        var width = cat.Max(row => row.Length);
        for (var y = 0; y < cat.Length; y++)
            for (var x = 0; x < cat[y].Length; x++)
            {
                if (cat[y][x] == ' ')
                    continue;
                var column = _catLooksLeft ? width - 1 - x : x;
                FillScreen(at.X - width / 2 + column, at.Y - 1 + y, 1, 1, new Color(cat[y][x] switch
                {
                    'b' or 't' => "#7a5640",
                    'e' => "#5e4438",
                    'k' => "#1e1a32",
                    'w' => "#f0e6d8",
                    _ => "#a89c98"
                }));
            }
    }

    private void FillScreen(float x, float y, float width, float height, Color color) =>
        _drawOn.DrawRect(new Rect2(_screenCorner + new Vector2(Mathf.Floor(x), Mathf.Floor(y)) * _screenDot, new Vector2(Mathf.Floor(width), Mathf.Ceil(height)) * _screenDot), color);

    private void DrawOnScreen(Vector2 center, string[] rows, string color)
    {
        var corner = (center - new Vector2(rows[0].Length / 2, rows.Length / 2)).Floor();
        for (var y = 0; y < rows.Length; y++)
            for (var x = 0; x < rows[y].Length; x++)
                if (rows[y][x] is '#')
                    FillScreen(corner.X + x, corner.Y + y, 1, 1, new Color(color));
    }

    // Letters of 3x5 pixels, as many as the screens need.
    private static readonly Dictionary<char, string[]> SmallLetters = new()
    {
        ['A'] = [" # ", "# #", "###", "# #", "# #"], ['C'] = [" ##", "#  ", "#  ", "#  ", " ##"],
        ['D'] = ["## ", "# #", "# #", "# #", "## "], ['E'] = ["###", "#  ", "## ", "#  ", "###"],
        ['F'] = ["###", "#  ", "## ", "#  ", "#  "], ['G'] = [" ##", "#  ", "# #", "# #", " ##"],
        ['H'] = ["# #", "# #", "###", "# #", "# #"], ['I'] = ["###", " # ", " # ", " # ", "###"],
        ['K'] = ["# #", "# #", "## ", "# #", "# #"], ['L'] = ["#  ", "#  ", "#  ", "#  ", "###"],
        ['M'] = ["# #", "###", "###", "# #", "# #"], ['N'] = ["## ", "# #", "# #", "# #", "# #"],
        ['O'] = ["###", "# #", "# #", "# #", "###"],
        ['P'] = ["## ", "# #", "## ", "#  ", "#  "],
        ['S'] = [" ##", "#  ", " # ", "  #", "## "], ['T'] = ["###", " # ", " # ", " # ", " # "],
        ['Y'] = ["# #", "# #", " # ", " # ", " # "], ['!'] = [" # ", " # ", " # ", "   ", " # "]
    };

    private void Write(string text, Vector2 center, Color color)
    {
        var x = Mathf.Floor(center.X - (text.Length * 4 - 1) / 2f);
        foreach (var letter in text)
        {
            if (SmallLetters.TryGetValue(letter, out var rows))
                for (var row = 0; row < rows.Length; row++)
                    for (var column = 0; column < 3; column++)
                        if (rows[row][column] == '#')
                            FillScreen(x + column, center.Y - 2 + row, 1, 1, color);
            x += 4;
        }
    }
}
