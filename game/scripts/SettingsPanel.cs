using System;
using Godot;

/// <summary>Sound, look and window. Used by both the menu in the game and the title screen.</summary>
public partial class SettingsPanel : VBoxContainer
{
    private Button _soundButton = null!;
    private Label _volumeLabel = null!;
    private Button _lookButton = null!;
    private Button _windowButton = null!;

    private static GameSession Session => GameSession.Instance;

    public event Action? Closed;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 10);

        var volume = new HBoxContainer();
        volume.AddThemeConstantOverride("separation", 10);
        AddChild(volume);
        volume.AddChild(MenuButton("-", () => ChangeVolume(-1), 48));
        _volumeLabel = UiFactory.CreateLabel();
        _volumeLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _volumeLabel.HorizontalAlignment = HorizontalAlignment.Center;
        volume.AddChild(_volumeLabel);
        volume.AddChild(MenuButton("+", () => ChangeVolume(1), 48));

        _soundButton = MenuButton("", () => GameSettings.SetMuted(!GameSettings.IsMuted));
        _lookButton = MenuButton("", Session.SwitchLook);
        _windowButton = MenuButton("", () => GameSettings.SetFullscreen(!GameSettings.IsFullscreen));
        AddChild(_soundButton);
        AddChild(_lookButton);
        AddChild(_windowButton);
        AddChild(MenuButton("Back", () => Closed?.Invoke()));
        Refresh();
    }

    public void Refresh()
    {
        _volumeLabel.Text = $"Volume: {GameSettings.Volume}";
        _soundButton.Text = GameSettings.IsMuted ? "Sound: off (M)" : "Sound: on (M)";
        _lookButton.Text = GameSettings.IsModernLook ? "Look: evening (F2)" : "Look: classic (F2)";
        _windowButton.Text = GameSettings.IsFullscreen ? "Window: full screen (F11)" : "Window: normal (F11)";
    }

    private static void ChangeVolume(int change)
    {
        GameSettings.SetVolume(GameSettings.Volume + change);
        Session.Sounds.Play("coin");
    }

    private Button MenuButton(string text, Action run, int width = 0)
    {
        var button = UiFactory.CreateMenuButton(text, run, width);
        button.Pressed += Refresh;
        return button;
    }
}
