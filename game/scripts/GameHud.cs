using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Shop;
using System.Runtime.CompilerServices;

public partial class GameHud: CanvasLayer
{
    private Label _dayLabel = null!;
    private Label _clockLabel = null!;
    private Label _balanceLabel = null!;
    private ProgressBar _reputationBar = null!;
    private Label _hintLabel = null!;
    private Label _messageLabel = null!;

    public override void _Ready()
    {
        var header = new HBoxContainer { Position = new Vector2(40, 24) };
        header.AddThemeConstantOverride("separation", 32);
        AddChild(header);

        _dayLabel = UiFactory.CreateLabel(fontSize: 18);
        _clockLabel = UiFactory.CreateLabel(fontSize: 18);
        _balanceLabel = UiFactory.CreateLabel(fontSize: 18);
        header.AddChild(_dayLabel);
        header.AddChild(_clockLabel);
        header.AddChild(_balanceLabel);
        header.AddChild(UiFactory.CreateLabel("Reputation", 18));

        _reputationBar = new ProgressBar
        {
            MinValue = Reputation.Min,
            MaxValue = Reputation.Max,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(140, 20),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
        };
        header.AddChild(_reputationBar);

        _hintLabel = UiFactory.CreateLabel();
        _hintLabel.Position = new Vector2(40, 564);
        AddChild(_hintLabel);

        _messageLabel = UiFactory.CreateLabel();
        _messageLabel.Position = new Vector2(40, 591);
        _messageLabel.CustomMinimumSize = new Vector2(1072, 0);
        _messageLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        AddChild(_messageLabel);
    }

    public void Refresh(string hint)
    {
        var session = GameSession.Instance;
        var day = session.Day;
        var workshop = session.Workshop;

        _dayLabel.Text = $"Day {session.DayNumber}";
        _clockLabel.Text = day.IsClosed || !day.HasOpened
            ? $"{GameTime.Format(day.CurrentTime)} (closed)"
            : GameTime.Format(day.CurrentTime);
        _balanceLabel.Text = $"Cash: {workshop.Wallet.Balance} kr";
        _reputationBar.Value = workshop.Reputation.Value;
        _reputationBar.TooltipText = $"{workshop.Reputation.Stars:0.0} / 5 stars";

        // The tutorial's goal replaces the usual hint. The bench sends an empty hint because it has its own line.
        var goal = hint == "" ? null : session.Goal;
        _hintLabel.Text = goal is null ? hint : $"Goal: {goal}";
        _hintLabel.Modulate = goal is null ? Colors.White : new Color("#ffc870");
        _messageLabel.Text = session.Message;
    }
}