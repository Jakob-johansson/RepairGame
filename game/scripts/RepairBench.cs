using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

public partial class RepairBench : Control
{
	private const int StartingBalance = 1000;
	private const float GameMinutesPerSecond = 1f;

	private readonly System.Random _random = new();
	private RepairJobGenerator _generator = null!;
	private Workshop _workshop = null!;
	private WorkDay _day = null!;
	private int _dayNumber;
	private float _minuteAccumulator;

	private VBoxContainer _dayPanel = null!;
	private VBoxContainer _benchPanel = null!;
	private VBoxContainer _summaryPanel = null!;
	private VBoxContainer _componentList = null!;

	private Label _dayLabel = null!;
	private Label _clockLabel = null!;
	private Label _balanceLabel = null!;
	private Label _queueLabel = null!;
	private Label _customerLabel = null!;
	private Label _priceLabel = null!;
	private Label _messageLabel = null!;
	private Label _summaryLabel = null!;

	private Button _nextCustomerButton = null!;
	private Button _handOverButton = null!;

	public override void _Ready()
	{
		var priceList = PriceList.Default();
		_generator = new RepairJobGenerator(_random, priceList);
		_workshop = new Workshop(new Wallet(StartingBalance), priceList);

		BuildLayout();
		StartNextDay();
	}

	public override void _Process(double delta)
	{
		if (_summaryPanel.Visible)
			return;

		_minuteAccumulator += (float)delta * GameMinutesPerSecond;
		var minutes = (int)_minuteAccumulator;

		if (minutes > 0)
		{
			_minuteAccumulator -= minutes;
			_day.Advance(minutes);
		}

		UpdateStatus();

		if (_day.IsOver)
			ShowSummary();
	}

	private void BuildLayout()
	{
		var margin = new MarginContainer();
		margin.SetAnchorsPreset(LayoutPreset.FullRect);
		foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
			margin.AddThemeConstantOverride(side, 32);
		AddChild(margin);

		var root = new VBoxContainer();
		margin.AddChild(root);

		_dayPanel = CreateVBox(16);
		root.AddChild(_dayPanel);

		var header = new HBoxContainer();
		header.AddThemeConstantOverride("separation", 32);
		_dayPanel.AddChild(header);

		_dayLabel = CreateLabel(18);
		_clockLabel = CreateLabel(18);
		_balanceLabel = CreateLabel(18);
		header.AddChild(_dayLabel);
		header.AddChild(_clockLabel);
		header.AddChild(_balanceLabel);

		_queueLabel = CreateLabel(16);
		_dayPanel.AddChild(_queueLabel);

		_nextCustomerButton = new Button { Text = "Take next customer" };
		_nextCustomerButton.Pressed += OnNextCustomerPressed;
		_dayPanel.AddChild(_nextCustomerButton);

		_benchPanel = CreateVBox(12);
		_dayPanel.AddChild(_benchPanel);

		_customerLabel = CreateLabel(22);
		_priceLabel = CreateLabel(16);
		_benchPanel.AddChild(_customerLabel);
		_benchPanel.AddChild(_priceLabel);

		_componentList = CreateVBox(8);
		_benchPanel.AddChild(_componentList);

		var actions = new HBoxContainer();
		actions.AddThemeConstantOverride("separation", 12);
		_benchPanel.AddChild(actions);

		_handOverButton = new Button { Text = "Hand back to customer" };
		_handOverButton.Pressed += OnHandOverPressed;
		actions.AddChild(_handOverButton);

		var turnAwayButton = new Button { Text = "Turn away" };
		turnAwayButton.Pressed += OnTurnAwayPressed;
		actions.AddChild(turnAwayButton);

		_messageLabel = CreateLabel(16);
		_dayPanel.AddChild(_messageLabel);

		_summaryPanel = CreateVBox(16);
		_summaryPanel.Visible = false;
		root.AddChild(_summaryPanel);

		_summaryLabel = CreateLabel(20);
		_summaryPanel.AddChild(_summaryLabel);

		var nextDayButton = new Button { Text = "Start next day" };
		nextDayButton.Pressed += StartNextDay;
		_summaryPanel.AddChild(nextDayButton);
	}

	private static VBoxContainer CreateVBox(int separation)
	{
		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", separation);
		return box;
	}

	private static Label CreateLabel(int fontSize)
	{
		var label = new Label();
		label.AddThemeFontSizeOverride("font_size", fontSize);
		return label;
	}

	private void StartNextDay()
	{
		_dayNumber++;
		_day = new WorkDay(_dayNumber, _workshop, _generator, _random);
		_minuteAccumulator = 0;

		_summaryPanel.Visible = false;
		_dayPanel.Visible = true;
		_messageLabel.Text = _dayNumber == 1
			? "Dad's old shop is open. The first customer is waiting."
			: "A new day at the shop.";

		RefreshBench();
		UpdateStatus();
	}

	private void UpdateStatus()
	{
		_dayLabel.Text = $"Day {_dayNumber}";
		_clockLabel.Text = _day.IsClosed
			? $"{GameTime.Format(_day.CurrentTime)} (closed)"
			: GameTime.Format(_day.CurrentTime);
		_balanceLabel.Text = $"Cash: {_workshop.Wallet.Balance} kr";
		_queueLabel.Text = BuildQueueText();
		_nextCustomerButton.Disabled = !_day.CanTakeNextCustomer;
	}

	private string BuildQueueText()
	{
		if (_day.Queue.Count == 0)
			return _day.IsClosed ? "The shop is closed. Finish your last job." : "No one in line.";

		var lines = _day.Queue.Select(c =>
			$"  • {c.Job.CustomerName} (patience: {c.PatienceLeft(_day.CurrentTime)} min)");

		return $"In line ({_day.Queue.Count}):\n{string.Join("\n", lines)}";
	}

	private void RefreshBench()
	{
		var job = _day.CurrentJob;

		_benchPanel.Visible = job is not null;
		_nextCustomerButton.Visible = job is null;

		foreach (var child in _componentList.GetChildren())
			child.QueueFree();

		if (job is null)
			return;

		_customerLabel.Text = $"{job.CustomerName}: \"{job.Complaint}\"";
		_priceLabel.Text = $"Customer pays: {job.Price} kr";

		foreach (var component in job.Device.Components)
			_componentList.AddChild(CreateComponentRow(component));

		_handOverButton.Disabled = !job.Device.IsWorking;
	}

	private HBoxContainer CreateComponentRow(Component component)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 12);

		row.AddChild(new Label
		{
			Text = component.Type.ToString(),
			CustomMinimumSize = new Vector2(160, 0)
		});

		row.AddChild(new Label
		{
			Text = GetStatusText(component),
			CustomMinimumSize = new Vector2(100, 0)
		});

		var testButton = new Button { Text = "Test" };
		testButton.Pressed += () => OnTestPressed(component.Type);
		row.AddChild(testButton);

		var replaceButton = new Button
		{
			Text = $"Replace ({_day.GetPartCost(component.Type)} kr)",
			Disabled = !_day.CanReplace(component.Type)
		};
		replaceButton.Pressed += () => OnReplacePressed(component.Type);
		row.AddChild(replaceButton);

		return row;
	}

	private static string GetStatusText(Component component) =>
		component.IsReplaced ? "New" :
		!component.IsTested ? "?" :
		component.IsBroken ? "Broken" : "OK";

	private void OnNextCustomerPressed()
	{
		_day.TakeNextCustomer();
		_messageLabel.Text = "Find the fault and replace the broken part.";
		RefreshBench();
	}

	private void OnTestPressed(ComponentType type)
	{
		var works = _day.TestComponent(type);
		_messageLabel.Text = works ? $"{type} seems fine." : $"{type} is broken!";
		RefreshBench();
	}

	private void OnReplacePressed(ComponentType type)
	{
		_day.ReplaceComponent(type);
		_messageLabel.Text = _day.CurrentJob!.Device.IsWorking
			? "The phone works again!"
			: $"Replaced {type}, but the phone still doesn't work.";
		RefreshBench();
	}

	private void OnHandOverPressed()
	{
		var payment = _day.CurrentJob!.Price;
		_day.CompleteCurrentJob();
		_messageLabel.Text = $"+{payment} kr! Happy customer.";
		RefreshBench();
	}

	private void OnTurnAwayPressed()
	{
		_day.TurnAwayCurrentJob();
		_messageLabel.Text = "The customer left grumbling...";
		RefreshBench();
	}

	private void ShowSummary()
	{
		var report = _day.Report;

		_dayPanel.Visible = false;
		_summaryPanel.Visible = true;
		_summaryLabel.Text =
			$"Day {report.DayNumber} is over\n\n" +
			$"Repairs completed: {report.CompletedJobs}\n" +
			$"Earned: {report.Earned} kr\n" +
			$"Spent on parts: {report.PartsCost} kr\n" +
			$"Profit: {report.Profit} kr\n\n" +
			$"Customers who gave up: {report.LostCustomers}\n" +
			$"Turned away: {report.TurnedAway}\n\n" +
			$"Cash: {_workshop.Wallet.Balance} kr";
	}
}
