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
    private Button _quitAnyway = null!;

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

        _buttons = new VBoxContainer();
        _buttons.AddThemeConstantOverride("separation", 10);
        content.AddChild(_buttons);
        _buttons.AddChild(UiFactory.CreateMenuButton("Continue", Close));
        _buttons.AddChild(UiFactory.CreateMenuButton("Save", Save));
        _buttons.AddChild(UiFactory.CreateMenuButton("Settings", () => ShowSettings(true)));
        _buttons.AddChild(UiFactory.CreateMenuButton("Save and go to title", SaveAndGoToTitle));
        _buttons.AddChild(UiFactory.CreateMenuButton("Save and quit", Session.SaveAndQuit));
        _quitAnyway = UiFactory.CreateMenuButton("Quit without saving", () => GetTree().Quit());
        _buttons.AddChild(_quitAnyway);

        _settings = new SettingsPanel();
        _settings.Closed += () => ShowSettings(false);
        content.AddChild(_settings);

        _status = UiFactory.CreateLabel();
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _status.HorizontalAlignment = HorizontalAlignment.Center;
        content.AddChild(_status);
    }

    public void Open()
    {
        _quitAnyway.Visible = false;
        _status.Text = "The game also saves at every door, when you sleep and when you quit.";
        ShowSettings(false);
        Visible = true;
        GetTree().Paused = true;
    }

    /// <summary>For when the player wants to quit but the save can't be written.</summary>
    public void OpenWithSaveProblem()
    {
        Open();
        ShowSaveProblem();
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
        else if (_settings.Visible)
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

    private void Save()
    {
        if (Session.TrySave())
            _status.Text = "Saved!";
        else
            ShowSaveProblem();
    }

    private void SaveAndGoToTitle()
    {
        if (!Session.TrySave())
        {
            ShowSaveProblem();
            return;
        }

        Close();
        Session.GoToTitle();
    }

    private void ShowSaveProblem()
    {
        _status.Text = "The game could not be saved! Is the disk full?";
        _quitAnyway.Visible = true;
    }

    private void ShowSettings(bool show)
    {
        _title.Text = show ? "SETTINGS" : "PAUSED";
        _settings.Visible = show;
        _buttons.Visible = !show;
        _status.Visible = !show;
        _settings.Refresh();
    }
}
