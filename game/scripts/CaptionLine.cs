using System.Linq;
using Godot;

/// <summary>
/// What happens right where the player is, as text at the bottom of the screen without a box around it.
/// News that could just as well have been a message on the phone goes to <see cref="NoticeStack"/> instead.
/// Lives in <see cref="GameSession"/>, so the last words are still there when the next room fades in.
/// </summary>
public partial class CaptionLine : CanvasLayer
{
    private const float FadeSeconds = 0.35f;
    private const float Bottom = 628f;
    private const float WindowWidth = 1152f;
    private const float Margin = 16f;

    /// <summary>Beside a panel there has to be at least this much room, otherwise the text waits until it is closed.</summary>
    private const float MinWidth = 240f;
    private static readonly Vector2 Area = new(1000, 120);

    private Label _label = null!;
    private float _secondsLeft;
    private float _shown;

    private static GameSession Session => GameSession.Instance;

    /// <summary>True while there is something to read, so other texts at the bottom can make room.</summary>
    public bool IsShowing => _secondsLeft > 0;

    public override void _Ready()
    {
        // Like the notices: above the panels in the rooms, but below the phone, the notes and the menu.
        Layer = 70;
        _label = UiFactory.CreateLabel();
        _label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.VerticalAlignment = VerticalAlignment.Bottom; // two lines grow upwards
        _label.MouseFilter = Control.MouseFilterEnum.Ignore;
        UiFactory.AddOutline(_label);
        AddChild(_label);
        PlaceBetween((WindowWidth - Area.X) / 2, (WindowWidth + Area.X) / 2);
        Visible = false;
    }

    public void Show(string text)
    {
        // The same thing again only stays longer, without blinking.
        if (_label.Text != text || !IsShowing)
            _shown = 0;

        _label.Text = text;
        _secondsLeft = (3.5f + text.Length * 0.06f) * GameSettings.ReadingFactor;
    }

    public void Clear() => _secondsLeft = 0;

    public override void _Process(double delta)
    {
        // It waits while somebody is talking, just like the notices.
        Visible = IsShowing && !Session.IsAtTitle && !Session.IsClockPaused;
        if (!Visible || Session.IsTransitioning)
            return;

        _label.Visible = FindRoom();
        if (!_label.Visible)
            return;

        _shown += (float)delta;
        _secondsLeft -= (float)delta;
        _label.Modulate = new Color(1, 1, 1, Mathf.Clamp(Mathf.Min(_shown, _secondsLeft) / FadeSeconds, 0, 1));
    }

    /// <summary>In the middle, or beside an open panel that reaches down there.</summary>
    private bool FindRoom()
    {
        var text = _label.GetThemeFont("font").GetMultilineStringSize(_label.Text, HorizontalAlignment.Center, Area.X, _label.GetThemeFontSize("font_size"));
        var inTheMiddle = new Rect2((WindowWidth - text.X) / 2, Bottom - text.Y, text);
        var (left, right) = ((WindowWidth - Area.X) / 2, (WindowWidth + Area.X) / 2);

        foreach (var panel in UiFactory.FindOpenPanels(this).Where(p => p.Intersects(inTheMiddle)))
        {
            var isMoreToTheRight = WindowWidth - panel.End.X >= panel.Position.X;
            (left, right) = isMoreToTheRight ? (panel.End.X + Margin, WindowWidth - Margin) : (Margin, panel.Position.X - Margin);
        }

        PlaceBetween(left, right);
        return right - left >= MinWidth;
    }

    private void PlaceBetween(float left, float right)
    {
        _label.Position = new Vector2(left, Bottom - Area.Y);
        _label.Size = new Vector2(right - left, Area.Y);
    }
}
