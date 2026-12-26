using Godot;
using RepairGame.Core.Player;
using RepairGame.Core.Saving;

/// <summary>The first thing the player sees: Main Street in the evening, and a way into the game.</summary>
public partial class TitleView : Node2D
{
    private const float PanelX = 700f;

    private Control _menu = null!;
    private VBoxContainer _buttons = null!;
    private SettingsPanel _settings = null!;
    private SavedGames _games = null!;
    private CharacterCreator _creator = null!;
    private Label _title = null!;
    private Label _message = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        BuildStreet();

        var layer = new CanvasLayer();
        AddChild(layer);

        _title = UiFactory.CreateLabel("RepairGame", 24);
        _title.Position = new Vector2(PanelX, 100);
        _title.Size = new Vector2(400, 70);
        _title.HorizontalAlignment = HorizontalAlignment.Center;
        _title.AddThemeColorOverride("font_color", new Color("#ffc870"));
        UiFactory.AddOutline(_title);
        layer.AddChild(_title);

        _message = UiFactory.CreateLabel();
        _message.Position = new Vector2(40, 540);
        _message.CustomMinimumSize = new Vector2(1072, 0);
        _message.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        UiFactory.AddOutline(_message);
        layer.AddChild(_message);

        var panel = new PanelContainer { Position = new Vector2(PanelX, 200), CustomMinimumSize = new Vector2(400, 0) };
        layer.AddChild(panel);
        _menu = panel;
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 24);
        panel.AddChild(margin);

        var content = new VBoxContainer();
        margin.AddChild(content);
        _buttons = new VBoxContainer();
        _buttons.AddThemeConstantOverride("separation", 10);
        content.AddChild(_buttons);

        _settings = new SettingsPanel { Visible = false };
        _settings.Closed += () => ShowSettings(false);
        content.AddChild(_settings);

        _games = new SavedGames();
        _games.NewGameChosen += CreateCharacter;
        _games.GameDeleted += RefreshButtons;
        _games.VisibilityChanged += RefreshMenu;
        layer.AddChild(_games);

        _creator = new CharacterCreator();
        _creator.VisibilityChanged += RefreshMenu;
        layer.AddChild(_creator);

        RefreshButtons();
    }

    /// <summary>Something was changed with a key while the settings were open.</summary>
    public void RefreshSettings() => _settings.Refresh();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("cancel"))
            return;

        _games.Visible = _creator.Visible = false;
        ShowSettings(false);
        GetViewport().SetInputAsHandled();
    }

    private void RefreshButtons()
    {
        UiFactory.Clear(_buttons);
        if (Session.HasGame)
        {
            _buttons.AddChild(UiFactory.CreateMenuButton($"Continue ({Session.Workshop.Player.Name}, day {Session.DayNumber})", Session.Continue));
            _buttons.AddChild(UiFactory.CreateMenuButton("Your games", () => _games.Open("")));
        }

        _buttons.AddChild(UiFactory.CreateMenuButton("New game", ChooseNewGame));
        _buttons.AddChild(UiFactory.CreateMenuButton("Settings", () => ShowSettings(true)));
        _buttons.AddChild(UiFactory.CreateMenuButton("Quit", () => GetTree().Quit()));
        _message.Text = Session.LoadProblem;
    }

    private void ChooseNewGame()
    {
        if (SaveFile.FirstEmpty() is { } slot)
            CreateCharacter(slot);
        else
            _games.Open($"All {SaveSummary.MaxGames} places are taken. Throw a game away to start a new one.");
    }

    private void CreateCharacter(int slot)
    {
        _games.Visible = false;
        _creator.Open(new PlayerProfile(), "Start the game", player => Session.StartNewGame(slot, player));
    }

    private void ShowSettings(bool isOpen)
    {
        _settings.Visible = isOpen;
        _buttons.Visible = !isOpen;
    }

    // The big panels need the place where the menu is.
    private void RefreshMenu() => _menu.Visible = _title.Visible = !_games.Visible && !_creator.Visible;

    private void BuildStreet()
    {
        var stage = Session.Workshop.Upgrades.ShopStage;

        // The street is drawn from above, and the shop is up in the left corner.
        ArtStyle.AddPicture(this, $"town/main_street_{stage}_evening", new Rect2(0, 0, 1800, 1100));
    }
}
