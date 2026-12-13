using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;

public partial class RepairBench : Control
{
	private readonly RepairJobGenerator _generator = new(new System.Random());
	private RepairJob _job = null!;

	private Label _customerLabel = null!;
	private Label _messageLabel = null!;
	private VBoxContainer _componentList = null!;
	private Button _handOverButton = null!;

	public override void _Ready()
	{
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

		_customerLabel = new Label();
		_customerLabel.AddThemeFontSizeOverride("font_size", 22);
		root.AddChild(_customerLabel);

		_componentList = new VBoxContainer();
		_componentList.AddThemeConstantOverride("separation", 8);
		root.AddChild(_componentList);

		_messageLabel = new Label();
		root.AddChild(_messageLabel);

		_handOverButton = new Button { Text = "Hand back to customer" };
		_handOverButton.Pressed += OnHandOverPressed;
		root.AddChild(_handOverButton);
	}

	private void StartNewJob()
	{
		_job = _generator.Generate();
		_customerLabel.Text = $"{_job.CustomerName}: \"{_job.Complaint}\"";
		_messageLabel.Text = "Find the fault and replace the broken part.";
		RefreshComponents();
	}

	private void RefreshComponents()
	{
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

		var replaceButton = new Button { Text = "Replace" };
		replaceButton.Pressed += () => OnReplacePressed(component.Type);
		row.AddChild(replaceButton);

		return row;
	}

	private static string GetStatusText(Component component) =>
		!component.IsTested ? "?" : component.IsBroken ? "Broken" : "OK";

	private void OnTestPressed(ComponentType type)
	{
		var works = _job.Device.TestComponent(type);
		_messageLabel.Text = works ? $"{type} seems fine." : $"{type} is broken!";
		RefreshComponents();
	}

	private void OnReplacePressed(ComponentType type)
	{
		_job.Device.ReplaceComponent(type);
		_messageLabel.Text = _job.Device.IsWorking
			? "The phone works again!"
			: $"Replaced {type}, but the phone still doesn't work.";
		RefreshComponents();
	}

	private void OnHandOverPressed()
	{
		_job.Complete();
		StartNewJob();
		_messageLabel.Text = "Happy customer! Next one in line...";
	}
}
