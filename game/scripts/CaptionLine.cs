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
        _label.Position = new Vector2((1152 - Area.X) / 2, Bottom - Area.Y);
        _label.Size = Area;
        _label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.VerticalAlignment = VerticalAlignment.Bottom; // two lines grow upwards
        _label.MouseFilter = Control.MouseFilterEnum.Ignore;
        UiFactory.AddOutline(_label);
        AddChild(_label);
        Visible = false;
    }

    public void Show(string text)
    {
        // The same thing again only stays longer, without blinking.
        if (_label.Text != text || !IsShowing)
            _shown = 0;

        _label.Text = text;
        _secondsLeft = 3.5f + text.Length * 0.06f;
    }

    public void Clear() => _secondsLeft = 0;

    public override void _Process(double delta)
    {
        // It waits while somebody is talking, just like the notices.
        Visible = IsShowing && !Session.IsAtTitle && !Session.IsClockPaused;
        if (!Visible || Session.IsTransitioning)
            return;

        _shown += (float)delta;
        _secondsLeft -= (float)delta;
        _label.Modulate = new Color(1, 1, 1, Mathf.Clamp(Mathf.Min(_shown, _secondsLeft) / FadeSeconds, 0, 1));
    }
}
