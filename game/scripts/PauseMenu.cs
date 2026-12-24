using System;
using Godot;

/// <summary>
/// The menu behind Esc. The whole game is paused while it's open, so nothing in the room can happen or be clicked.
/// It lives in <see cref="GameSession"/> and works the same everywhere.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    private Label _title = null!;
    private Label _status = null!;
    private VBoxContainer _buttons = null!;
    private SettingsPanel _settings = null!;
    private VBoxContainer _warning = null!;
    private Label _warningText = null!;
    private Button _leaveButton = null!;
    private Action _leave = () => { };

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        // Above the rooms, but below the black that fades between them.
        Layer = 90;
        Visible = false;
        ProcessMode = ProcessModeEnum.Always;

        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.6f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        // Keeps the panel in the middle, whatever size it gets.
        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(420, 0) };
        center.AddChild(panel);
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 24);
        panel.AddChild(margin);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        margin.AddChild(content);

        _title = UiFactory.CreateLabel();
        _title.HorizontalAlignment = HorizontalAlignment.Center;
        content.AddChild(_title);
        content.AddChild(UiFactory.CreateDivider());

        _buttons = new VBoxContainer();
        _buttons.AddThemeConstantOverride("separation", 10);
        content.AddChild(_buttons);
        _buttons.AddChild(UiFactory.CreateMenuButton("Continue", Close));
        _buttons.AddChild(UiFactory.CreateMenuButton("Settings", () => ShowSettings(true)));
        _buttons.AddChild(UiFactory.CreateMenuButton("Go to title", () => Warn("Yes, go to title", GoToTitle)));
        var quit = UiFactory.CreateMenuButton("Quit", () => Warn("Yes, quit", Quit));
        quit.ThemeTypeVariation = UiFactory.DangerButton;
        _buttons.AddChild(quit);

        _warning = new VBoxContainer();
        _warning.AddThemeConstantOverride("separation", 10);
        content.AddChild(_warning);
        _warningText = UiFactory.CreateLabel();
        _warningText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _warningText.HorizontalAlignment = HorizontalAlignment.Center;
        _warning.AddChild(_warningText);
        _leaveButton = UiFactory.CreateMenuButton("", () => _leave());
        _leaveButton.ThemeTypeVariation = UiFactory.DangerButton;
        _warning.AddChild(_leaveButton);
        _warning.AddChild(UiFactory.CreateMenuButton("No, keep playing", Close));

        _settings = new SettingsPanel();
        _settings.Closed += () => ShowSettings(false);
        content.AddChild(_settings);

        _status = UiFactory.CreateLabel("Going to bed saves the game.");
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _status.HorizontalAlignment = HorizontalAlignment.Center;
        content.AddChild(_status);
    }

    public void Open()
    {
        ShowSettings(false);
        Visible = true;
        GetTree().Paused = true;
    }

    /// <summary>True while the player is asked whether to quit, so closing the window again means yes.</summary>
    public bool IsWarningAboutQuitting => Visible && _warning.Visible && _leave == Quit;

    /// <summary>For when the player closes the window.</summary>
    public void OpenWithQuitWarning()
    {
        Open();
        Warn("Yes, quit", Quit);
    }

    // The game is paused, so this is the only place that hears the keys.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        if (Session.TryShortcut(@event))
            _settings.Refresh();
        else if (!@event.IsActionPressed("cancel"))
            return;
        else if (_settings.Visible || _warning.Visible)
            ShowSettings(false);
        else
            Close();

        GetViewport().SetInputAsHandled();
    }

    private void Close()
    {
        Visible = false;
        GetTree().Paused = false;
    }

    private void Warn(string answer, Action leave)
    {
        _title.Text = $"DAY {Session.DayNumber} ISN'T SAVED";
        _warningText.Text = "The game only saves when you go to bed. If you leave now, everything you did today is lost.";
        _leaveButton.Text = answer;
        _leave = leave;
        _buttons.Visible = false;
        _status.Visible = false;
        _warning.Visible = true;
    }

    private void GoToTitle()
    {
        Close();
        Session.GoToTitle();
    }

    private void Quit() => GetTree().Quit();

    private void ShowSettings(bool show)
    {
        _title.Text = show ? "SETTINGS" : "PAUSED";
        _settings.Visible = show;
        _buttons.Visible = !show;
        _status.Visible = !show;
        _warning.Visible = false;
        _settings.Refresh();
    }
}
