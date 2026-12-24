using System;
using Godot;
using RepairGame.Core.Days;

/// <summary>The player's own phone, without anything on it: the body, the line with the clock, and the button that leads home.</summary>
public partial class PhoneCase : Panel
{
    private const float SlideSeconds = 0.18f;
    private static readonly Vector2 BodySize = new(400, 588);
    private static readonly Vector2 Place = new((1152 - 400) / 2f, 40);

    public event Action? HomePressed;

    /// <summary>Where the apps put their things.</summary>
    public VBoxContainer Content { get; } = new();

    private Label _clock = null!;
    private Label _date = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Position = Place;
        Size = BodySize;
        Theme = Skins.App;
        AddThemeStyleboxOverride("panel", Skins.CreateBox("#14121f", 26, "#4a4660", 3));

        var screen = new Panel { Position = new Vector2(14, 28), Size = BodySize - new Vector2(28, 78) };
        screen.AddThemeStyleboxOverride("panel", Skins.CreateBox("#25213d", 6));
        AddChild(screen);
        AddChild(UiFactory.CreateRect(new Vector2(BodySize.X / 2 - 30, 12), new Vector2(60, 5), new Color("#38344c")));

        var column = new VBoxContainer { Position = new Vector2(14, 6), Size = screen.Size - new Vector2(28, 16) };
        column.AddThemeConstantOverride("separation", 8);
        screen.AddChild(column);

        var status = new HBoxContainer();
        column.AddChild(status);
        _clock = Skins.CreateText("", Skins.Dim);
        _clock.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        status.AddChild(_clock);
        _date = Skins.CreateText("", Skins.Dim);
        status.AddChild(_date);

        Content.SizeFlagsVertical = SizeFlags.ExpandFill;
        Content.AddThemeConstantOverride("separation", 8);
        column.AddChild(Content);

        var home = new Button
        {
            Position = new Vector2(BodySize.X / 2 - 32, BodySize.Y - 42),
            Size = new Vector2(64, 28),
            FocusMode = FocusModeEnum.None,
            TooltipText = "Home"
        };
        home.AddThemeStyleboxOverride("normal", Skins.CreateBox("#25213d", 12, "#5b5676", 2));
        home.AddThemeStyleboxOverride("hover", Skins.CreateBox("#4f4880", 12, "#a596d8", 2));
        home.AddThemeStyleboxOverride("pressed", Skins.CreateBox("#14121f", 12, "#5b5676", 2));
        home.Pressed += () => HomePressed?.Invoke();
        AddChild(home);
    }

    public void ShowTime()
    {
        _clock.Text = GameTime.Format(Session.Day.CurrentTime);
        _date.Text = $"{Calendar.WeekdayOf(Session.DayNumber)}, day {Session.DayNumber}";
    }

    /// <summary>Comes up from the pocket.</summary>
    public void SlideIn()
    {
        Position = Place + new Vector2(0, 90);
        var tween = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(this, "position", Place, SlideSeconds);
    }

    /// <summary>The line at the top of an app: its icon and its name.</summary>
    public static HBoxContainer CreateAppBar(string app)
    {
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 10);
        var icon = new Control { CustomMinimumSize = Vector2.One * AppIcon.TileSize / 2 };
        icon.AddChild(new AppIcon(app) { Scale = Vector2.One / 2 });
        bar.AddChild(icon);
        bar.AddChild(Skins.CreateText(app, Skins.Gold));
        return bar;
    }
}
