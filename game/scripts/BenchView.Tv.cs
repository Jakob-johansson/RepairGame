using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

/// <summary>
/// The TV beside the shelf with devices. A console that is screwed together stands in front of it and shows what is wrong,
/// or a game when it works. The rest of the time the TV knows what the weather will be tomorrow.
/// </summary>
public partial class BenchView
{
    /// <summary>The picture of the whole corner, beside the shelf. The places below are in it.</summary>
    private static readonly Rect2 TvCorner = new(490, 98, 644, 466);

    private static readonly Rect2 TvGlass = new(TvCorner.Position + new Vector2(126, 52), new Vector2(392, 220));
    private static readonly Rect2 TvConsolePlace = new(TvCorner.Position + new Vector2(96, 304), new Vector2(212, 140));
    private static readonly Rect2 TvPadPlace = new(TvCorner.Position + new Vector2(356, 350), new Vector2(112, 72));

    /// <summary>The games are made for small screens, so their pixels are big here.</summary>
    private const float TvDot = 4f;

    private Control _tv = null!;
    private Label _tvCaption = null!;

    private bool IsPluggedIn => IsTvConsole && Device.Assembly.IsClosed;

    private void BuildTv(Node2D shelf)
    {
        ArtStyle.AddPicture(shelf, "bench/tv_corner", TvCorner);

        _tv = new Control { Position = TvGlass.Position, Size = TvGlass.Size, ClipContents = true, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        _tv.Draw += DrawTv;
        _tv.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && IsPluggedIn && CanPlay)
                StartPlaying();
        };
        shelf.AddChild(_tv);
        _tvCaption = AddText(shelf, "", new Vector2(502, 564));
    }

    /// <summary>What stands on the table in front of the TV.</summary>
    private void RefreshTv()
    {
        _tvCaption.Text = DescribeTv();
        _tv.MouseDefaultCursorShape = IsPluggedIn && CanPlay ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;
        if (Session.Workshop.Upgrades.Has(UpgradeType.ConsoleCorner))
            AddDevicePicture("devices/test_pad", TvPadPlace);
        if (!IsPluggedIn)
            return;

        // The cable goes behind the console, up to the TV.
        var cable = new PixelCanvas();
        _shelfContent.AddChild(cable);
        var start = TvConsolePlace.Position + new Vector2(150, 8);
        for (var i = 0; i <= 20; i++)
            cable.Rect(start.X + i * 2, start.Y - Mathf.Round(Mathf.Sin(i / 20f * Mathf.Pi) * 7) * 2, 4, 4, "#1e1a32");

        cable.Rect(TvConsolePlace.Position.X + 6, TvConsolePlace.End.Y - 2, TvConsolePlace.Size.X, 6, new Color(GuideShadow, 0.5f));
        AddDevicePicture($"devices/{Device.Model.Id}/console_closed", TvConsolePlace);
    }

    // The pictures of the devices are already twice as big, like on the mat.
    private void AddDevicePicture(string name, Rect2 place)
    {
        if (ArtStyle.Find(name) is not { } texture)
            return;

        var picture = ArtStyle.CreatePicture(texture, place.Position);
        picture.Scale = Vector2.One;
        _shelfContent.AddChild(picture);
    }

    private string DescribeTv()
    {
        if (IsPluggedIn)
            return !IsOn ? "No signal. The console gets no power."
                : CanPlay ? "It works! Click the TV to play."
                : HasStuckDisc ? "It can't find its disc. Something is stuck in the slot."
                : Device.GetComponent(ComponentType.DiscDrive).IsFaulty ? "It can't read any discs."
                : "After a minute it says that it's too hot.";
        if (IsTvConsole)
            return "Put the console together, and then you can plug it in here.";

        var tomorrow = Session.DayNumber + 1;
        return Weather.IsRainy(tomorrow) ? "Rain tomorrow: fewer customers, and no hurry."
            : Weather.IsSnowy(tomorrow) ? "Snow tomorrow. People come anyway."
            : "No rain tomorrow. The usual queue, then.";
    }

    // --- The picture ---

    private void DrawTv()
    {
        if (_isBenchEmpty)
            return;

        _drawOn = _tv;
        (_screenCorner, _screenDot) = (Vector2.Zero, TvDot);
        var size = (Vector2I)(TvGlass.Size / TvDot);
        if (!IsPluggedIn)
            DrawForecast();
        else if (IsOn)
            DrawConsoleScreen(size, 0.5f + 0.5f * Mathf.Sin(Seconds * 4));
        else
            DrawNoSignal(size);

        // A little of the lamp is seen in the glass.
        (_screenCorner, _screenDot) = (Vector2.Zero, Dot);
        for (var y = 0; y < 70; y++)
            FillScreen(150 - y, y, 14, 1, new Color(1, 1, 1, 0.035f));
    }

    private void DrawNoSignal(Vector2I size)
    {
        FillScreen(0, 0, size.X, size.Y, new Color("#1c2440"));

        // The sign wanders around, like it does on every TV that nobody has turned off.
        var text = Language.Of("NO SIGNAL");
        var room = new Vector2(size.X - text.Length * 4 - 12, size.Y - 13);
        var corner = new Vector2(Mathf.PingPong(Seconds * 7, room.X), Mathf.PingPong(Seconds * 5, room.Y));
        FillScreen(corner.X, corner.Y, text.Length * 4 + 11, 13, new Color("#34406c"));
        Write(text, corner + new Vector2(text.Length * 2 + 5, 6), new Color("#c8d4f0"));
    }

    private void DrawForecast()
    {
        _screenDot = Dot;
        var (width, height) = (TvGlass.Size.X / Dot, TvGlass.Size.Y / Dot);
        var tomorrow = Session.DayNumber + 1;
        var (isRainy, isSnowy) = (Weather.IsRainy(tomorrow), Weather.IsSnowy(tomorrow));
        var isGrey = isRainy || isSnowy;

        var (high, low) = isRainy ? (new Color("#3c4670"), new Color("#7480a4")) : isSnowy ? (new Color("#6a7ca8"), new Color("#b8c4dc")) : (new Color("#3f7cc0"), new Color("#a8d8f0"));
        for (var i = 0; i * 9 < height; i++)
            FillScreen(0, i * 9, width, 9, high.Lerp(low, Mathf.Min(1, i / 8f)));

        if (!isGrey)
        {
            FillCircle(140, 32, 17 + Mathf.Sin(Seconds) * 1.2f, new Color("#ffe08a", 0.35f));
            FillCircle(140, 32, 13, new Color("#ffd060"));
            FillCircle(138, 30, 9, new Color("#ffe8a0"));
        }

        // Hills, in the colours of the season outside.
        var hill = new Color(isSnowy ? "#e8eef8" : Seasons.Of(tomorrow) switch
        {
            Season.Winter => "#dce4f0", Season.Autumn => "#c08848", _ => "#5c9a58"
        });
        FillCircle(46, 122, 58, hill.Darkened(isRainy ? 0.35f : 0.12f));
        FillCircle(150, 138, 70, hill.Darkened(isRainy ? 0.25f : 0));

        if (isGrey)
            for (var i = 0; i < 26; i++)
            {
                var fall = Mathf.PosMod(Seconds * (isRainy ? 60 : 14) + i * i * 7.3f, 52);
                var x = 96 + i * 37 % 84 + (isSnowy ? Mathf.Round(Mathf.Sin(Seconds + i) * 2) : 0);
                FillScreen(x, 36 + fall, isRainy ? 1 : 2, isRainy ? 4 : 2, new Color(isRainy ? "#a8d8ff" : "#ffffff", 0.9f));
            }
        var drift = Mathf.Round(Mathf.Sin(Seconds * 0.3f) * 5);
        DrawCloud(new Vector2(isGrey ? 138 : 168, isGrey ? 30 : 44) + new Vector2(drift, 0), isGrey ? 1.5f : 0.8f, new Color(isRainy ? "#c8cce0" : "#f8f8ff"));
        if (isGrey)
            DrawCloud(new Vector2(178 - drift, 46), 0.7f, new Color(isRainy ? "#a8aec8" : "#e8ecf8"));

        var font = _tvCaption.GetThemeFont("font");
        var size = UiFactory.ToPixelFontSize(32);
        foreach (var (text, y, color) in new[] { ("Tomorrow", 52, "#e8f0ff"), (isRainy ? "Rain" : isSnowy ? "Snow" : "Sun", 88, "#ffffff") })
        {
            _tv.DrawString(font, new Vector2(24, y + 2), Language.Of(text), fontSize: size, modulate: new Color("#1a1426", 0.55f));
            _tv.DrawString(font, new Vector2(22, y), Language.Of(text), fontSize: size, modulate: new Color(color));
        }
    }

    private void DrawCloud(Vector2 at, float zoom, Color color)
    {
        foreach (var (x, y, radius) in new[] { (-15, 3, 7), (-6, -2, 10), (6, -5, 12), (17, 2, 8) })
            FillCircle(at.X + x * zoom, at.Y + y * zoom + 2, radius * zoom, color.Darkened(0.16f));
        foreach (var (x, y, radius) in new[] { (-15, 3, 7), (-6, -2, 10), (6, -5, 12), (17, 2, 8) })
            FillCircle(at.X + x * zoom, at.Y + y * zoom, radius * zoom, color);
    }

    private void FillCircle(float x, float y, float radius, Color color)
    {
        for (var row = -Mathf.Floor(radius); row <= radius; row++)
        {
            var half = Mathf.Round(Mathf.Sqrt(radius * radius - row * row));
            FillScreen(x - half, y + row, half * 2 + 1, 1, color);
        }
    }
}
