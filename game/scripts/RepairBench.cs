using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

public partial class RepairBench : Control
{
	private const int StartingBalance = 1000;

	private RepairJobGenerator _generator = null!;
	private Workshop _workshop = null!;
	private RepairJob _job = null!;

	private Label _balanceLabel = null!;
	private Label _customerLabel = null!;
	private Label _priceLabel = null!;
	private Label _messageLabel = null!;
	private VBoxContainer _componentList = null!;
	private Button _handOverButton = null!;

	public override void _Ready()
	{
		var priceList = PriceList.Default();
		_generator = new RepairJobGenerator(new System.Random(), priceList);
		_workshop = new Workshop(new Wallet(StartingBalance), priceList);

		BuildLayout();
		StartNewJob();
	}

	private void BuildLayout()
	{
		var margin = new MarginContainer();
		margin.SetAnchorsPreset(LayoutPreset.FullRect);
		foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
			margin.AddThemeConstantOverride(side, 32);
		AddChild(margin);

		var root = new VBoxContainer();
		root.AddThemeConstantOverride("separation", 16);
		margin.AddChild(root);

		_balanceLabel = new Label();
		_balanceLabel.AddThemeFontSizeOverride("font_size", 18);
		root.AddChild(_balanceLabel);

		_customerLabel = new Label();
		_customerLabel.AddThemeFontSizeOverride("font_size", 22);
		root.AddChild(_customerLabel);

		_priceLabel = new Label();
		root.AddChild(_priceLabel);

		_componentList = new VBoxContainer();
		_componentList.AddThemeConstantOverride("separation", 8);
		root.AddChild(_componentList);

		_messageLabel = new Label();
		root.AddChild(_messageLabel);

		var actions = new HBoxContainer();
		actions.AddThemeConstantOverride("separation", 12);
		root.AddChild(actions);

		_handOverButton = new Button { Text = "Hand back to customer" };
		_handOverButton.Pressed += OnHandOverPressed;
		actions.AddChild(_handOverButton);

		var turnAwayButton = new Button { Text = "Turn away" };
		turnAwayButton.Pressed += OnTurnAwayPressed;
		actions.AddChild(turnAwayButton);
	}

	private void StartNewJob()
	{
		_job = _generator.Generate();
		_customerLabel.Text = $"{_job.CustomerName}: \"{_job.Complaint}\"";
		_priceLabel.Text = $"Customer pays: {_job.Price} kr";
		_messageLabel.Text = "Find the fault and replace the broken part.";
		Refresh();
	}

	private void Refresh()
	{
		_balanceLabel.Text = $"Cash: {_workshop.Wallet.Balance} kr";

		foreach (var child in _componentList.GetChildren())
			child.QueueFree();

		foreach (var component in _job.Device.Components)
			_componentList.AddChild(CreateComponentRow(component));

		_handOverButton.Disabled = !_job.Device.IsWorking;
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
			Text = $"Replace ({_workshop.GetPartCost(component.Type)} kr)",
			Disabled = !_workshop.CanReplace(_job, component.Type)
		};
		replaceButton.Pressed += () => OnReplacePressed(component.Type);
		row.AddChild(replaceButton);

		return row;
	}

	private static string GetStatusText(Component component) =>
		component.IsReplaced ? "New" :
		!component.IsTested ? "?" :
		component.IsBroken ? "Broken" : "OK";

	private void OnTestPressed(ComponentType type)
	{
		var works = _job.Device.TestComponent(type);
		_messageLabel.Text = works ? $"{type} seems fine." : $"{type} is broken!";
		Refresh();
	}

	private void OnReplacePressed(ComponentType type)
	{
		_workshop.ReplaceComponent(_job, type);
		_messageLabel.Text = _job.Device.IsWorking
			? "The phone works again!"
			: $"Replaced {type}, but the phone still doesn't work.";
		Refresh();
	}

	private void OnHandOverPressed()
	{
		var payment = _job.Price;
		_workshop.CompleteJob(_job);
		StartNewJob();
		_messageLabel.Text = $"+{payment} kr! Next customer in line...";
	}

	private void OnTurnAwayPressed()
	{
		StartNewJob();
		_messageLabel.Text = "The customer left grumbling...";
	}
}
