using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Town;

public partial class GameHud: CanvasLayer
{
    private const float TopBarHeight = 80f;
    private const float BenchBarHeight = 48f;

    /// <summary>A dark bar behind the text, for scenes that fill the whole window.</summary>
    public bool HasBar { get; init; }

    /// <summary>The bench needs the room below, so there the bar is lower. It also has its own line for hints.</summary>
    public bool IsAtBench { get; init; }

    private Label _dayLabel = null!;
    private Label _clockLabel = null!;
    private Label _balanceLabel = null!;
    private StarRating _stars = null!;
    private Button _phoneButton = null!;
    private Label _controlsLabel = null!;

    public override void _Ready()
    {
        if (HasBar)
            AddChild(UiFactory.CreateRect(Vector2.Zero, new Vector2(1152, TopBarHeight), RenderingServer.GetDefaultClearColor()));

        if (IsAtBench)
        {
            AddChild(UiFactory.CreateRect(Vector2.Zero, new Vector2(1152, BenchBarHeight), RenderingServer.GetDefaultClearColor()));
            AddChild(UiFactory.CreateRect(new Vector2(0, BenchBarHeight), new Vector2(1152, 2), new Color("#4a3a52")));
        }

        var header = new HBoxContainer { Position = new Vector2(IsAtBench ? 24 : 40, IsAtBench ? 8 : 20) };
        header.AddThemeConstantOverride("separation", 24);
        AddChild(header);

        _dayLabel = UiFactory.CreateLabel(fontSize: 18);
        _clockLabel = UiFactory.CreateLabel(fontSize: 18);
        _balanceLabel = UiFactory.CreateLabel(fontSize: 18);
        header.AddChild(_dayLabel);
        header.AddChild(_clockLabel);
        header.AddChild(_balanceLabel);

        _stars = new StarRating();
        header.AddChild(_stars);

        _phoneButton = new Button { FocusMode = Control.FocusModeEnum.None };
        _phoneButton.Pressed += () => GameSession.Instance.OpenPhone();
        Keys.Write(_phoneButton, IsAtBench ? "Phone" : "Phone ({phone})");
        header.AddChild(_phoneButton);

        // Straight on the floor, so it's part of the picture and not one more notice.
        _controlsLabel = UiFactory.CreateLabel();
        Keys.Write(_controlsLabel, (HasBar ? "{move_up}/{move_left}/{move_down}/{move_right}" : "{move_left}/{move_right}")
            + " to walk     {interact} to interact     {phone} for your phone     {menu} for the menu");
        _controlsLabel.Position = new Vector2(0, 596);
        _controlsLabel.Size = new Vector2(1152, 32);
        _controlsLabel.HorizontalAlignment = HorizontalAlignment.Center;
        UiFactory.AddOutline(_controlsLabel);
        AddChild(_controlsLabel);

        // Scenes that are built while the menu is open don't get their first frame until it closes.
        Refresh("");
    }

    /// <param name="hint">What the player could do here. Empty at the bench, which has its own line.</param>
    public void Refresh(string hint)
    {
        var session = GameSession.Instance;
        var day = session.Day;
        var workshop = session.Workshop;

        // The bench has two buttons of its own up here, so there is less room for the date.
        var date = $"day {session.DayNumber}, {Calendar.WeekdayOf(session.DayNumber)}";
        _dayLabel.Text = IsAtBench ? $"D{date[1..]}" : $"{Seasons.Of(session.DayNumber)}, {date}";
        _clockLabel.Text = day.IsClosed || !day.HasOpened
            ? $"{GameTime.Format(day.CurrentTime)} (closed)"
            : GameTime.Format(day.CurrentTime);
        _balanceLabel.Text = $"Cash: {workshop.Wallet.Balance} kr";
        _stars.Value = workshop.Reputation.Value;
        _stars.TooltipText = $"Reputation: {workshop.Reputation.Stars:0.0} / 5 stars";

        // Lights up until the player has read what is new.
        _phoneButton.Modulate = session.HasNewGoal || session.MessageLog.UnreadCount > 0 ? new Color("#ffd890") : Colors.White;
        session.SetHint(hint, canShowGoal: !IsAtBench);

        // Until the shop opens for the first time. By then the player has walked through three rooms.
        _controlsLabel.Visible = session.DayNumber == 1 && !day.HasOpened && hint != "" && !session.IsCaptionShowing;
    }
}