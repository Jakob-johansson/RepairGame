using Godot;

/// <summary>The first thing the player sees: Main Street in the evening, and a way into the game.</summary>
public partial class TitleView : Node2D
{
    private const float PanelX = 700f;

    private VBoxContainer _buttons = null!;
    private VBoxContainer _confirm = null!;
    private SettingsPanel _settings = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        BuildStreet();

        var layer = new CanvasLayer();
        AddChild(layer);

        var title = UiFactory.CreateLabel("RepairGame", 24);
        title.Position = new Vector2(PanelX, 100);
        title.Size = new Vector2(400, 70);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.AddThemeColorOverride("font_color", new Color("#ffc870"));
        UiFactory.AddOutline(title);
        layer.AddChild(title);

        var panel = new PanelContainer { Position = new Vector2(PanelX, 200), CustomMinimumSize = new Vector2(400, 0) };
        layer.AddChild(panel);
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 24);
        panel.AddChild(margin);

        var content = new VBoxContainer();
        margin.AddChild(content);
        BuildButtons(content);
        BuildConfirm(content);

        _settings = new SettingsPanel();
        _settings.Closed += () => Show(_buttons);
        content.AddChild(_settings);

        var message = UiFactory.CreateLabel(Session.LoadProblem);
        message.Position = new Vector2(40, 540);
        message.CustomMinimumSize = new Vector2(1072, 0);
        message.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        UiFactory.AddOutline(message);
        layer.AddChild(message);

        Show(_buttons);
    }

    /// <summary>Something was changed with a key while the settings were open.</summary>
    public void RefreshSettings() => _settings.Refresh();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("cancel"))
            return;

        Show(_buttons);
        GetViewport().SetInputAsHandled();
    }

    private void BuildButtons(Container parent)
    {
        _buttons = CreateColumn(parent);

        if (Session.HasGame)
        {
            _buttons.AddChild(UiFactory.CreateMenuButton($"Continue (day {Session.DayNumber})", Session.Continue));
            _buttons.AddChild(UiFactory.CreateMenuButton("New game", () => Show(_confirm)));
        }
        else
        {
            _buttons.AddChild(UiFactory.CreateMenuButton("New game", Session.StartNewGame));
        }

        _buttons.AddChild(UiFactory.CreateMenuButton("Settings", () => Show(_settings)));
        _buttons.AddChild(UiFactory.CreateMenuButton("Quit", () => GetTree().Quit()));
    }

    private void BuildConfirm(Container parent)
    {
        _confirm = CreateColumn(parent);
        var question = UiFactory.CreateLabel(
            $"Start over from day 1? Your shop on day {Session.DayNumber} stays until you go to bed for the first time. Then the new one takes its place.");
        question.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _confirm.AddChild(question);
        _confirm.AddChild(UiFactory.CreateMenuButton("Yes, start over", Session.StartNewGame));
        _confirm.AddChild(UiFactory.CreateMenuButton("No, go back", () => Show(_buttons)));
    }

    private static VBoxContainer CreateColumn(Container parent)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        parent.AddChild(column);
        return column;
    }

    private void Show(Control page)
    {
        foreach (var other in new Control[] { _buttons, _confirm, _settings })
            other.Visible = other == page;
    }

    private void BuildStreet()
    {
        var stage = Session.Workshop.Upgrades.ShopStage;

        // The street is drawn from above, and the shop is up in the left corner.
        if (ArtStyle.Find($"town/main_street_{stage}_evening") is { } street)
        {
            AddChild(ArtStyle.CreatePicture(street, Vector2.Zero));
            return;
        }

        var ground = new PixelCanvas();
        AddChild(ground);
        ground.Rect(0, 0, 1152, 648, "#5f8f55").Rect(0, 440, 1152, 70, "#b3a899").Rect(0, 510, 1152, 138, "#5d5a5e");
        AddChild(TownArt.Create("repair_shop", new Vector2(330, 440), c => TownArt.RepairShop(c, stage)));
        AddChild(TownArt.Create("lamp", new Vector2(110, 502), TownArt.Lamp));
        AddChild(TownArt.Create("tree", new Vector2(600, 430), TownArt.Tree));
        AddChild(new CanvasModulate { Color = new Color("#8a86b0") });
    }
}
