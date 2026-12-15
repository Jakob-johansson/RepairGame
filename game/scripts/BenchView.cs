using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;

public partial class BenchView : Node2D
{
	private static readonly (Tool Tool, string Name)[] Tools =
	{
		(Tool.HeatGun, "Heat"),
		(Tool.PryTool, "Pry"),
		(Tool.Screwdriver, "Screw"),
		(Tool.Spudger, "Spudger"),
		(Tool.Tweezers, "Tweezers"),
		(Tool.Multimeter, "Meter"),
		(Tool.Adhesive, "Glue"),
		(Tool.Brush, "Brush")
	};

	private static readonly Rect2 CaseRect = new(450, 100, 200, 360);
	private static readonly Rect2 ClosedScreenRect = new(460, 110, 180, 320);
	private static readonly Rect2 ClosedPortRect = new(515, 436, 70, 20);
	private static readonly Rect2 ShieldRect = new(460, 110, 180, 270);

	private static readonly Dictionary<ComponentType, Rect2> SlotRects = new()
	{
		[ComponentType.Battery] = new Rect2(465, 180, 90, 150),
		[ComponentType.Motherboard] = new Rect2(565, 120, 75, 200),
		[ComponentType.Camera] = new Rect2(580, 330, 50, 45),
		[ComponentType.ChargingPort] = new Rect2(515, 415, 70, 30),
		[ComponentType.Screen] = new Rect2(680, 110, 150, 300)
	};

	private static readonly Dictionary<ComponentType, Color> SlotColors = new()
	{
		[ComponentType.Battery] = new Color("#556270"),
		[ComponentType.Motherboard] = new Color("#2e7d32"),
		[ComponentType.Camera] = new Color("#37474f"),
		[ComponentType.ChargingPort] = new Color("#795548"),
		[ComponentType.Screen] = new Color("#1e293b")
	};

	private readonly List<Button> _toolButtons = new();

	private RepairBench _bench = null!;
	private Tool? _selectedTool;
	private GameHud? _hud;
	private Node2D _deviceLayer = null!;
	private Label _ticketLabel = null!;
	private Label _resultLabel = null!;
	private VBoxContainer _jobList = null!;

	private static GameSession Session => GameSession.Instance;
	private Device Device => _bench.Job.Device;

	public override void _Ready()
	{
		var jobs = Session.Day.BenchJobs;
		if (jobs.Count == 0)
		{
			GoBack();
			return;
		}

		BuildDesk();
		BuildTicket();

		_deviceLayer = new Node2D();
		AddChild(_deviceLayer);

		BuildToolTray();
		BuildControls();
		BuildJobList();

		_hud = new GameHud();
		AddChild(_hud);

		var selected = Session.SelectedBenchJob is { } previous && jobs.Contains(previous)
			? previous
			: Session.Day.QuickFixJob
			  ?? jobs.FirstOrDefault(j => !j.Device.IsWorking)
			  ?? jobs[0];

		SelectJob(selected);
	}

	public override void _Process(double delta)
	{
		_hud?.Refresh(BuildHint());
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_hud is null || Session.IsTransitioning)
			return;

		if (@event.IsActionPressed("cancel"))
		{
			GoBack();
			GetViewport().SetInputAsHandled();
			return;
		}

		if (@event is InputEventKey { Pressed: true, Echo: false } key
			&& key.Keycode >= Key.Key1
			&& key.Keycode <= Key.Key8)
		{
			SelectTool(Tools[(int)(key.Keycode - Key.Key1)].Tool);
			GetViewport().SetInputAsHandled();
		}
	}

	// --- Building the scene ---

	private void BuildDesk()
	{
		AddChild(UiFactory.CreateRect(Vector2.Zero, new Vector2(1152, 648), new Color("#7a5a3c")));
		AddChild(UiFactory.CreateRect(new Vector2(320, 70), new Vector2(540, 420), new Color("#2f5d8a")));

		var matLabel = UiFactory.CreateLabel("REPAIR MAT", 12);
		matLabel.Position = new Vector2(330, 74);
		AddChild(matLabel);
	}

	private void BuildTicket()
	{
		var content = CreateSidePanel(new Vector2(30, 70), 260, "CUSTOMER TICKET");

		_ticketLabel = UiFactory.CreateLabel(fontSize: 15);
		_ticketLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_ticketLabel.CustomMinimumSize = new Vector2(228, 0);
		content.AddChild(_ticketLabel);
	}

	private void BuildJobList()
	{
		var content = CreateSidePanel(new Vector2(880, 110), 250, "DEVICES IN THE SHOP");

		_jobList = new VBoxContainer();
		_jobList.AddThemeConstantOverride("separation", 6);
		content.AddChild(_jobList);
	}

	private VBoxContainer CreateSidePanel(Vector2 position, float width, string title)
	{
		var panel = new PanelContainer
		{
			Position = position,
			CustomMinimumSize = new Vector2(width, 0)
		};
		AddChild(panel);

		var margin = new MarginContainer();
		foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
			margin.AddThemeConstantOverride(side, 16);
		panel.AddChild(margin);

		var content = new VBoxContainer();
		content.AddThemeConstantOverride("separation", 10);
		margin.AddChild(content);

		content.AddChild(UiFactory.CreateLabel(title, 14));
		return content;
	}

	private void BuildToolTray()
	{
		var tray = new HBoxContainer { Position = new Vector2(320, 505) };
		tray.AddThemeConstantOverride("separation", 6);
		AddChild(tray);

		for (var i = 0; i < Tools.Length; i++)
		{
			var (tool, name) = Tools[i];
			var button = new Button
			{
				Text = $"{i + 1} {name}",
				ToggleMode = true,
				FocusMode = Control.FocusModeEnum.None
			};
			button.Pressed += () => SelectTool(tool);
			tray.AddChild(button);
			_toolButtons.Add(button);
		}
	}

	private void BuildControls()
	{
		var backButton = new Button
		{
			Text = "Back to shop (Esc)",
			Position = new Vector2(880, 70),
			FocusMode = Control.FocusModeEnum.None
		};
		backButton.Pressed += GoBack;
		AddChild(backButton);

		_resultLabel = UiFactory.CreateLabel(fontSize: 16);
		_resultLabel.Position = new Vector2(320, 545);
		AddChild(_resultLabel);
	}

	// --- Choosing a device and tools ---

	private void SelectJob(RepairJob job)
	{
		Session.SelectedBenchJob = job;
		_bench = Session.Day.OpenBench(job);

		ShowResult(new RepairResult(RepairOutcome.Done,
			$"Working on {job.CustomerName}'s {job.Device.Model.Name}. Pick a tool (1–8) and click."));
		RefreshAll();
	}

	private void SelectTool(Tool tool)
	{
		_selectedTool = tool;

		for (var i = 0; i < Tools.Length; i++)
			_toolButtons[i].ButtonPressed = Tools[i].Tool == tool;
	}

	private void OnTargetClicked(ComponentType? target)
	{
		if (_selectedTool is not { } tool)
		{
			ShowResult(new RepairResult(RepairOutcome.NotPossible, "Pick a tool first (keys 1–8)."));
			return;
		}

		ShowResult(_bench.Use(tool, target));
		RefreshAll();
	}

	private void ShowResult(RepairResult result)
	{
		_resultLabel.Text = result.Message;
		_resultLabel.Modulate = result.Outcome switch
		{
			RepairOutcome.Done => Colors.White,
			RepairOutcome.NotPossible => new Color("#ffd166"),
			RepairOutcome.WrongTool => new Color("#bbbbbb"),
			RepairOutcome.Damaged => new Color("#ff6b6b"),
			_ => Colors.White
		};
	}

	private void GoBack() =>
		Session.ChangeScene(GameSession.ShopScene, GameSession.FromBench);

	// --- Drawing ---

	private void RefreshAll()
	{
		RefreshDevice();
		RefreshTicket();
		RefreshJobList();
	}

	private void RefreshJobList()
	{
		foreach (var child in _jobList.GetChildren())
			child.QueueFree();

		foreach (var job in Session.Day.BenchJobs)
		{
			var button = new Button
			{
				Text = $"{job.CustomerName}, {job.Device.Model.Name}\n{DescribeTiming(job)}"
					   + (job.Device.IsWorking ? "   [done]" : ""),
				ToggleMode = true,
				ButtonPressed = job == _bench.Job,
				FocusMode = Control.FocusModeEnum.None,
				Alignment = HorizontalAlignment.Left,
				CustomMinimumSize = new Vector2(218, 0)
			};
			button.Pressed += () => SelectJob(job);
			_jobList.AddChild(button);
		}
	}

	private static string DescribeTiming(RepairJob job)
	{
		if (job == Session.Day.QuickFixJob)
			return "Waiting at the counter";

		var droppedOff = Session.Workshop.RepairShelf.First(d => d.Job == job);
		var time = GameTime.Format(droppedOff.PickupMinute);
		var today = Session.Day.DayNumber;

		return droppedOff.PickupDay == today ? $"Pickup today {time}"
			: droppedOff.PickupDay == today + 1 ? $"Pickup tomorrow {time}"
			: $"Pickup day {droppedOff.PickupDay} {time}";
	}

	private void RefreshDevice()
	{
		foreach (var child in _deviceLayer.GetChildren())
			child.QueueFree();

		var assembly = Device.Assembly;

		AddClickable(CaseRect, new Color("#2b2f3a"), "", target: null);

		if (assembly.IsClosed)
		{
			AddClickable(ClosedScreenRect, new Color("#111827"),
				assembly.IsHeated ? "Screen (adhesive warm)" : "Screen", target: null);

			if (Device.Model.Components.Contains(ComponentType.ChargingPort))
				AddClickable(ClosedPortRect, SlotColors[ComponentType.ChargingPort], "Port", ComponentType.ChargingPort);

			return;
		}

		foreach (var type in Device.Model.Components)
		{
			if (SlotRects.TryGetValue(type, out var rect))
				AddComponentSlot(type, rect);
		}

		if (assembly.IsShieldOn)
			AddClickable(ShieldRect, new Color("#9aa4ad"), "Shield\n(screwed on)", target: null);
	}

	private void AddComponentSlot(ComponentType type, Rect2 rect)
	{
		var assembly = Device.Assembly;
		var component = Device.GetComponent(type);
		var installed = assembly.IsInstalled(type);
		var connected = assembly.IsConnected(type);

		var label = !installed ? $"{type}\n(empty)"
			: !connected ? $"{type}\n(unplugged)"
			: type.ToString();

		if (installed && component.IsReplaced)
			label += "\nNEW";

		var color = installed ? SlotColors[type] : new Color("#1f2937");
		var slot = AddClickable(rect, color, label, type);

		if (installed && !connected)
			slot.Modulate = new Color(1, 1, 1, 0.6f);
	}

	private ColorRect AddClickable(Rect2 rect, Color color, string text, ComponentType? target)
	{
		var area = new ColorRect
		{
			Position = rect.Position,
			Size = rect.Size,
			Color = color,
			MouseFilter = Control.MouseFilterEnum.Stop,
			MouseDefaultCursorShape = Control.CursorShape.PointingHand
		};

		area.GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
				OnTargetClicked(target);
		};

		if (text != "")
		{
			var label = UiFactory.CreateLabel(text, 13);
			label.Position = new Vector2(6, 2);
			label.Size = rect.Size - new Vector2(12, 4);
			label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			area.AddChild(label);
		}

		_deviceLayer.AddChild(area);
		return area;
	}

	// --- Ticket and hints ---

	private void RefreshTicket()
	{
		var job = _bench.Job;
		var statusLines = Device.Components.Select(c =>
			$"{c.Type}: {GetStatusText(c)}   (stock {_bench.GetStock(c.Type)})");

		_ticketLabel.Text =
			$"{job.CustomerName}\n" +
			$"{Device.Model.Name}\n" +
			(job.IsQuickFix ? "Quick fix, customer is waiting" : "Drop-off") + "\n\n" +
			$"\"{job.Complaint}\"\n\n" +
			$"Pays {job.Price} kr\n\n" +
			string.Join("\n", statusLines);
	}

	private static string GetStatusText(Component component) =>
		component.IsReplaced && !component.IsBroken ? "New" :
		!component.IsTested ? "?" :
		component.IsBroken ? "Broken" : "OK";

	private string BuildHint()
	{
		var assembly = Device.Assembly;
		var nothingBroken = Device.Components.All(c => !c.IsBroken);

		return Device.IsWorking
				? _bench.Job.IsQuickFix
					? "Done! The customer is waiting at the counter."
					: "Done! It's ready for pickup."
			: _bench.Job.IsQuickFix && assembly.IsClosed ? "Lint in the port? Brush it out (8). No need to open it."
			: assembly.IsClosed ? "Heat the edges, then pry it open. Esc: back to the shop."
			: nothingBroken && assembly.IsFullyAssembled && assembly.IsShieldOn ? "Seal it with glue to close it."
			: nothingBroken && assembly.IsFullyAssembled ? "Screw the shield back on, then seal it."
			: assembly.IsShieldOn ? "Unscrew the shield to reach the parts."
			: "Test with the meter. Unplug the battery first, then swap the broken part.";
	}
}
