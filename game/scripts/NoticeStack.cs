using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Small notices in the top right corner that slide in, wait and fade away. Long ones are cut off:
/// a click opens the phone, which has the whole text.
/// Lives in <see cref="GameSession"/>, so a notice stays when the player walks into another room.
/// </summary>
public partial class NoticeStack : CanvasLayer
{
    private const float Width = 240f;
    private const float Right = 1136f;
    private const float Top = 88f;
    private const float Bottom = 624f;
    private const float Gap = 6f;
    private const float FadeSeconds = 0.35f;
    private const int MaxNotices = 3;
    private const int MaxLines = 3;

    /// <summary>See-through until the mouse is over them.</summary>
    private const float RestingAlpha = 0.7f;

    private sealed class Notice
    {
        public required PanelContainer Panel { get; init; }
        public required Label Label { get; init; }
        public required string Text { get; set; }
        public bool IsHint { get; init; }
        public float SecondsLeft { get; set; }
        public float Shown { get; set; }
    }

    private readonly List<Notice> _notices = new();
    private Vector2 _pointer;

    /// <summary>At the computer: only the newest one is shown, in the corner below the page.</summary>
    public bool IsAtBottom { get; set; }

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        // Above the panels in the rooms, but below the phone, the notes and the menu.
        Layer = 70;
    }

    /// <param name="color">The text colour, or null for the usual one.</param>
    /// <param name="isHint">Hints are about the room the player is in, so a new one replaces the last.</param>
    public void Add(string text, Color? color = null, bool isHint = false)
    {
        if (isHint)
            FadeHint();

        // The same thing again, or a sentence more: the notice that is already there is used.
        var notice = _notices.FirstOrDefault(n => text.StartsWith(n.Text));
        if (notice is null)
        {
            notice = Create(text, isHint);
            _notices.Insert(0, notice);
        }

        notice.Text = text;
        notice.Label.Text = text;
        notice.Label.Modulate = color ?? Colors.White;
        notice.SecondsLeft = 4f + text.Length * 0.06f;

        // Too many at once: the oldest one starts to fade. The computer shows one, and all of them are in the phone.
        Fade(IsAtBottom ? _notices.Skip(1).Where(n => !n.IsHint) : _notices.Skip(MaxNotices));
    }

    /// <summary>The hint isn't true anymore.</summary>
    public void FadeHint() => Fade(_notices.Where(n => n.IsHint));

    public void FadeAll() => Fade(_notices);

    private static void Fade(IEnumerable<Notice> notices)
    {
        foreach (var notice in notices)
            notice.SecondsLeft = Mathf.Min(notice.SecondsLeft, FadeSeconds);
    }

    public void Clear()
    {
        foreach (var notice in _notices)
            notice.Panel.QueueFree();
        _notices.Clear();
    }

    public override void _Process(double delta)
    {
        // Nobody reads two things at once, so they wait while somebody is talking.
        Visible = !Session.IsAtTitle && !Session.IsClockPaused;
        if (!Visible || Session.IsTransitioning)
            return;

        var openPanels = UiFactory.FindOpenPanels(this).ToList();
        var y = Top;
        foreach (var notice in _notices.ToList())
        {
            notice.SecondsLeft -= (float)delta;
            if (notice.SecondsLeft <= 0)
            {
                notice.Panel.QueueFree();
                _notices.Remove(notice);
                continue;
            }

            // The height follows from how the text wraps, which isn't known until it has been drawn once.
            var panel = notice.Panel;
            panel.Size = new Vector2(Width, 0);
            var target = new Vector2(Right - Width, IsAtBottom ? Bottom - panel.Size.Y : y);

            // In the way of what the player is reading: it waits, and slides in when there is room again.
            panel.Visible = IsAtBottom
                ? notice == _notices[0] && !notice.IsHint
                : !openPanels.Any(p => p.Intersects(new Rect2(target, panel.Size)));
            if (!panel.Visible)
            {
                notice.Shown = 0;
                if (notice.SecondsLeft > FadeSeconds)
                    notice.SecondsLeft += (float)delta;
                continue;
            }

            var isNew = notice.Shown == 0;
            notice.Shown += (float)delta;
            panel.Position = isNew
                ? target + new Vector2(60, 0)
                : panel.Position.Lerp(target, 1 - Mathf.Exp(-14f * (float)delta));

            var isHovered = IsUnderMouse(notice);
            var alpha = isHovered && IsSomethingBehind ? 0.15f : isHovered ? 1f : RestingAlpha;
            var fade = Mathf.Min(1, Mathf.Min(notice.Shown, notice.SecondsLeft) / FadeSeconds);
            panel.Modulate = new Color(1, 1, 1, alpha * fade);
            y += panel.Size.Y + Gap;
        }
    }

    // The notices don't take the mouse themselves, so a button or a tool behind them can still be used.
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse mouse)
            _pointer = mouse.Position;

        if (!Visible || Session.IsTransitioning || IsSomethingBehind
            || @event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            || _notices.FirstOrDefault(IsUnderMouse) is not { } notice)
            return;

        Fade([notice]);
        Session.OpenPhoneAt(messages: !notice.IsHint);
        GetViewport().SetInputAsHandled();
    }

    private bool IsUnderMouse(Notice notice) => notice.Panel.Visible && notice.Panel.GetGlobalRect().HasPoint(_pointer);

    private bool IsSomethingBehind => GetViewport().GuiGetHoveredControl() is BaseButton { Disabled: false } or PixelHitArea;

    private Notice Create(string text, bool isHint)
    {
        var panel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(Width, 0),
            Modulate = new Color(1, 1, 1, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        // The frame of the big panels is too heavy for something this small.
        panel.AddThemeStyleboxOverride("panel", Skins.CreateBox("#23283ff5", 5, "#a8743f", 2));
        AddChild(panel);

        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 6);
        panel.AddChild(margin);

        var label = UiFactory.CreateLabel();
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(Width - 24, 0);
        label.MaxLinesVisible = MaxLines;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimWordEllipsis;
        margin.AddChild(label);

        return new Notice { Panel = panel, Label = label, Text = text, IsHint = isHint };
    }
}
