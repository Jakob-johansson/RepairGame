using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Shop;

public partial class GameHud: CanvasLayer
{
    private const float TopBarHeight = 80f;
    private const float BottomBarTop = 560f;

    /// <summary>Dark bars behind the text, for scenes that fill the whole window.</summary>
    public bool HasBars { get; init; }

    private Label _dayLabel = null!;
    private Label _clockLabel = null!;
    private Label _balanceLabel = null!;
    private StarRating _stars = null!;
    private Label _hintLabel = null!;
    private Label _messageLabel = null!;

    public override void _Ready()
    {
        if (HasBars)
        {
            var dark = RenderingServer.GetDefaultClearColor();
            AddChild(UiFactory.CreateRect(Vector2.Zero, new Vector2(1152, TopBarHeight), dark));
            AddChild(UiFactory.CreateRect(new Vector2(0, BottomBarTop), new Vector2(1152, 88), dark));
        }

        var header = new HBoxContainer { Position = new Vector2(40, 20) };
        header.AddThemeConstantOverride("separation", 24);
        AddChild(header);

        _dayLabel = UiFactory.CreateLabel(fontSize: 18);
        _clockLabel = UiFactory.CreateLabel(fontSize: 18);
        _balanceLabel = UiFactory.CreateLabel(fontSize: 18);
        header.AddChild(_dayLabel);
        header.AddChild(_clockLabel);
        header.AddChild(_balanceLabel);
        header.AddChild(UiFactory.CreateLabel("Reputation", 18));

        _stars = new StarRating();
        header.AddChild(_stars);

        var notesButton = new Button { Text = "Notes (N)", FocusMode = Control.FocusModeEnum.None };
        notesButton.Pressed += () => GameSession.Instance.OpenNotes();
        header.AddChild(notesButton);

        _hintLabel = UiFactory.CreateLabel();
        _hintLabel.Position = new Vector2(40, 564);
        AddChild(_hintLabel);

        _messageLabel = UiFactory.CreateLabel();
        _messageLabel.Position = new Vector2(40, 591);
        _messageLabel.CustomMinimumSize = new Vector2(1072, 0);
        _messageLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        AddChild(_messageLabel);

        // Scenes that are built while the menu is open don't get their first frame until it closes.
        Refresh("");
    }

    public void Refresh(string hint)
    {
        var session = GameSession.Instance;
        var day = session.Day;
        var workshop = session.Workshop;

        _dayLabel.Text = $"Day {session.DayNumber}, {Calendar.WeekdayOf(session.DayNumber)}";
        _clockLabel.Text = day.IsClosed || !day.HasOpened
            ? $"{GameTime.Format(day.CurrentTime)} (closed)"
            : GameTime.Format(day.CurrentTime);
        _balanceLabel.Text = $"Cash: {workshop.Wallet.Balance} kr";
        _stars.Value = workshop.Reputation.Value;
        _stars.TooltipText = $"{workshop.Reputation.Stars:0.0} / 5 stars";

        // The tutorial's goal replaces the usual hint. The bench sends an empty hint because it has its own line.
        var goal = hint == "" ? null : session.Goal;
        _hintLabel.Text = goal is null ? hint : $"Goal: {goal}";
        _hintLabel.Modulate = goal is null ? Colors.White : new Color("#ffc870");
        _messageLabel.Text = session.Message;
    }
}