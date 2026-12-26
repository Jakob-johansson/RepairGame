using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>Sound, picture, keys and the game itself. Used by both the menu in the game and the title screen, and lies in the middle of the window.</summary>
public partial class SettingsPanel : CenterContainer
{
    private const float PageWidth = 740;
    private const float PageHeight = 372;

    private static readonly string[] OffOn = ["Off", "On"];

    private readonly Dictionary<Button, Control> _pages = new();
    private readonly Dictionary<KeyAction, Button> _keyButtons = new();

    /// <summary>Shows the values again, when one of them has been changed with a key or a button.</summary>
    private event Action Changed = () => { };

    private HBoxContainer _tabs = null!;
    private Label _keyHint = null!;
    private KeyAction? _waitsForKey;

    private static GameSession Session => GameSession.Instance;

    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer();
        AddChild(panel);
        var margin = UiFactory.CreateMargin(20);
        panel.AddChild(margin);
        var content = UiFactory.CreateColumn(12);
        margin.AddChild(content);

        _tabs = UiFactory.CreateRow(8);
        content.AddChild(_tabs);
        content.AddChild(UiFactory.CreateDivider());

        BuildSound(AddPage(content, "Sound"));
        BuildPicture(AddPage(content, "Picture"));
        BuildKeys(AddPage(content, "Keys"));
        BuildGamepad(AddPage(content, "Gamepad"));
        BuildGame(AddPage(content, "Game"));

        content.AddChild(UiFactory.CreateMenuButton("Back", () => Closed?.Invoke()));
        ShowPage(_pages.Keys.First());
        Refresh();
    }

    public void Refresh()
    {
        StopWaiting("");
        Changed();
    }

    // --- The pages ---

    private VBoxContainer AddPage(Container content, string name)
    {
        var page = UiFactory.CreateColumn(10);
        page.CustomMinimumSize = new Vector2(PageWidth, PageHeight);
        content.AddChild(page);

        var tab = UiFactory.CreateMenuButton(name, () => { });
        tab.ToggleMode = true;
        tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        tab.Pressed += () => ShowPage(tab);
        _tabs.AddChild(tab);
        _pages[tab] = page;
        return page;
    }

    private void ShowPage(Button chosen)
    {
        foreach (var (tab, page) in _pages)
            page.Visible = tab.ButtonPressed = tab == chosen;
        StopWaiting("");
    }

    private void BuildSound(Container page)
    {
        AddVolume(page, "Everything", SoundChannel.All);
        AddVolume(page, "Music", SoundChannel.Music);
        AddVolume(page, "Tools and things", SoundChannel.Effects);
        AddVolume(page, "Footsteps", SoundChannel.Steps);
        AddVolume(page, "Rain", SoundChannel.Weather);
        AddSwitch(page, "Sound", () => !GameSettings.IsMuted, on => GameSettings.SetMuted(!on), "mute");
        AddSwitch(page, "Mute in the background", () => GameSettings.IsQuietWhenAway, GameSettings.SetQuietWhenAway);
    }

    private void BuildPicture(Container page)
    {
        AddSwitch(page, "Full screen", () => GameSettings.IsFullscreen, GameSettings.SetFullscreen, "fullscreen");

        // Only the sizes that fit on this screen.
        var sizes = Enumerable.Range(0, GameSettings.BiggestWindow + 1).Select(GameSettings.SizeOf).Select(s => $"{s.X} x {s.Y}").ToArray();
        AddChoice(page, "Size of the window", sizes, () => Mathf.Min(GameSettings.WindowSize, sizes.Length - 1), GameSettings.SetWindowSize);
        AddSwitch(page, "V-Sync", () => GameSettings.HasVSync, GameSettings.SetVSync);
        AddNote(page, "Turn it off if the mouse feels slow, and on if the picture tears.");
    }

    private void BuildGamepad(Container page)
    {
        AddChoice(page, "Speed of the pointer", ["Slow", "Normal", "Fast"], () => GameSettings.PointerSpeed, GameSettings.SetPointerSpeed);
        AddNote(page, "Press any button on the gamepad, and the game switches over. Move the mouse, and it switches back.");

        var table = new GridContainer { Columns = 2 };
        table.AddThemeConstantOverride("h_separation", 28);
        table.AddThemeConstantOverride("v_separation", 2);
        page.AddChild(table);
        foreach (var (button, does) in new[]
                 {
                     ("Left stick", "Walk, and point at things"), ("Right stick", "Scroll, and point slowly at the bench"),
                     ("D-pad", "Walk, and jump to the next button"), ("A / Cross", "Use, talk, click. Hold it to drag"),
                     ("B / Circle", "Go back, put the tool down"), ("X / Square, Y / Triangle", "Phone, notes"),
                     ("LB RB / L1 R1", "Change tool"), ("LT RT / L2 R2", "Shelves, bench and soldering"),
                     ("View Menu / Share Options", "Journal at the bench, menu")
                 })
        {
            table.AddChild(Skins.CreateText(button, Skins.Gold));
            table.AddChild(UiFactory.CreateLabel(does));
        }
    }

    private void BuildGame(Container page)
    {
        AddChoice(page, "Language", Language.Names, () => GameSettings.LanguageNumber, GameSettings.SetLanguage);
        AddChoice(page, "Text in conversations", ["Slow", "Normal", "Fast", "At once"], () => GameSettings.TextSpeed, GameSettings.SetTextSpeed);
        AddChoice(page, "Notices stay", ["Short", "Normal", "Long"], () => GameSettings.ReadingTime, GameSettings.SetReadingTime);
        AddSwitch(page, "Tips in the rooms", () => GameSettings.ShowsTips, GameSettings.SetShowsTips);
        AddChoice(page, "Pace of the day", ["Normal", "Calm"], () => GameSettings.DayPace, GameSettings.SetDayPace);
        AddSwitch(page, "Pause in the background", () => GameSettings.PausesWhenAway, GameSettings.SetPausesWhenAway);
        AddNote(page, "On a calm day the clock goes slower. Everything else is the same.");
    }

    // --- Rows ---

    private static HBoxContainer AddRow(Container page, string name)
    {
        var row = UiFactory.CreateRow(10);
        page.AddChild(row);
        var label = UiFactory.CreateLabel();
        Keys.Write(label, name);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);
        return row;
    }

    private static void AddNote(Container page, string text)
    {
        var note = Skins.CreateText(text, Skins.Dim, wraps: true);
        page.AddChild(note);
    }

    private void AddVolume(Container page, string name, SoundChannel channel)
    {
        var row = AddRow(page, name);
        var bar = new VolumeBar();
        bar.Chosen += Choose;
        row.AddChild(SmallButton("-", () => Choose(GameSettings.GetVolume(channel) - 1)));
        row.AddChild(bar);
        row.AddChild(SmallButton("+", () => Choose(GameSettings.GetVolume(channel) + 1)));
        Changed += () => bar.Show(GameSettings.GetVolume(channel));

        void Choose(int volume)
        {
            GameSettings.SetVolume(channel, volume);
            Session.Sounds.Preview(channel);
            Changed();
        }
    }

    /// <param name="action">The key that does the same thing, if there is one.</param>
    private void AddSwitch(Container page, string name, Func<bool> get, Action<bool> set, string? action = null) =>
        AddChoice(page, action is null ? name : $"{name} ({{{action}}})", OffOn, () => get() ? 1 : 0, value => set(value == 1));

    private void AddChoice(Container page, string name, string[] options, Func<int> get, Action<int> set)
    {
        var row = AddRow(page, name);
        var value = UiFactory.CreateLabel();
        value.CustomMinimumSize = new Vector2(170, 0);
        value.HorizontalAlignment = HorizontalAlignment.Center;
        value.VerticalAlignment = VerticalAlignment.Center;
        value.AddThemeStyleboxOverride("normal", Skins.CreateInset(6));

        row.AddChild(SmallButton("<", () => Step(-1)));
        row.AddChild(value);
        row.AddChild(SmallButton(">", () => Step(1)));
        Changed += () => value.Text = options[get()];

        void Step(int step)
        {
            set((get() + step + options.Length) % options.Length);
            Changed();
        }
    }

    private static Button SmallButton(string text, Action run) => UiFactory.CreateMenuButton(text, run, 44);

    // --- Keys ---

    private void BuildKeys(Container page)
    {
        var columns = new GridContainer { Columns = 2 };
        columns.AddThemeConstantOverride("h_separation", 28);
        columns.AddThemeConstantOverride("v_separation", 2);
        page.AddChild(columns);

        // Down the first column and then the second one, so what belongs together stays together.
        var half = (Keys.All.Count + 1) / 2;
        for (var i = 0; i < half; i++)
            foreach (var action in Keys.All.Where((_, place) => place % half == i))
                AddKey(columns, action);

        var bottom = UiFactory.CreateRow(10);
        page.AddChild(bottom);
        _keyHint = Skins.CreateText("", Skins.Dim);
        _keyHint.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _keyHint.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        bottom.AddChild(_keyHint);
        var reset = new Button { Text = "Reset the keys", FocusMode = FocusModeEnum.None };
        reset.Pressed += () =>
        {
            Keys.Reset();
            StopWaiting("All keys are back to normal.");
        };
        bottom.AddChild(reset);
    }

    private void AddKey(Container columns, KeyAction action)
    {
        var row = UiFactory.CreateRow(10);
        row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        columns.AddChild(row);
        var label = UiFactory.CreateLabel(action.Name);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);

        var button = new Button { CustomMinimumSize = new Vector2(96, 38), FocusMode = FocusModeEnum.None, ToggleMode = true };
        button.Pressed += () => WaitForKey(action);
        row.AddChild(button);
        _keyButtons[action] = button;
    }

    private void WaitForKey(KeyAction action)
    {
        StopWaiting($"{action.Name}: press the new key. Esc to cancel.");
        _waitsForKey = action;
        _keyButtons[action].ButtonPressed = true;
        _keyButtons[action].Text = "...";
    }

    private void StopWaiting(string hint)
    {
        _waitsForKey = null;
        _keyHint.Text = hint != "" ? hint : "Click on a key to change it. The arrows work too.";
        foreach (var (action, button) in _keyButtons)
        {
            button.ButtonPressed = false;
            button.Text = Keys.KeyOf(action.Action);
        }
    }

    // Before everything else, because the new key could be one that already does something.
    public override void _Input(InputEvent @event)
    {
        if (_waitsForKey is not { } action || !IsVisibleInTree() || @event is not InputEventKey { Pressed: true, Echo: false } pressed)
            return;

        GetViewport().SetInputAsHandled();
        if (pressed.PhysicalKeycode == Key.Escape)
        {
            StopWaiting("");
            return;
        }

        if (!Keys.CanUse(pressed.PhysicalKeycode))
        {
            _keyHint.Text = "That key can't be used. Try another one.";
            return;
        }

        var other = Keys.Set(action, pressed.PhysicalKeycode);
        StopWaiting(other is null ? $"{action.Name} is now {Keys.KeyOf(action.Action)}." : $"{action.Name} and {other.Name} have swapped keys.");
        Session.Sounds.Play("snap");
    }
}
