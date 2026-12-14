using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

public partial class BenchView : Node2D
{
	private static readonly (Tool Tool, string Name)[] Tools =
	{
		(Tool.HeatGun, "Heat gun"),
		(Tool.PryTool, "Pry tool"),
		(Tool.Screwdriver, "Screwdriver"),
		(Tool.Spudger, "Spudger"),
		(Tool.Tweezers, "Tweezers"),
		(Tool.Multimeter, "Multimeter"),
		(Tool.Adhesive, "Adhesive")
	};

	private static readonly Rect2 CaseRect = new(450, 100, 200, 360);
	private static readonly Rect2 ClosedScreenRect = new(460, 110, 180, 340);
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
	private GameHud _hud = null!;
	private Node2D _deviceLayer = null!;
	private Label _ticketLabel = null!;
	private Label _resultLabel = null!;

	private static GameSession Session => GameSession.Instance;
	private Device Device => _bench.Job.Device;

	public override void _Ready()
	{
		if (Session.Day.CurrentJob is null)
		{
			GoBack();
			return;
		}

		_bench = Session.Day.OpenBench();

		BuildDesk();
		BuildTicket();

		_deviceLayer = new Node2D();
		AddChild(_deviceLayer);

		BuildToolTray();
		BuildControls();

		_hud = new GameHud();
		AddChild(_hud);

		ShowResult(new RepairResult(RepairOutcome.Done, "Pick a tool (1–7) and click on the device."));
		RefreshAll();
	}

	public override void _Process(double delta)
	{
		if (_hud is not null)
			_hud.Refresh(BuildHint());
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (Session.IsTransitioning)
			return;

		if (@event.IsActionPressed("cancel"))
		{
			GoBack();
			GetViewport().SetInputAsHandled();
			return;
		}

		if (@event is InputEventKey { Pressed: true, Echo: false } key
			&& key.Keycode >= Key.Key1
			&& key.Keycode <= Key.Key7)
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
		var ticket = new PanelContainer
		{
			Position = new Vector2(30, 70),
			CustomMinimumSize = new Vector2(260, 0)
		};
		AddChild(ticket);

		var margin = new MarginContainer();
		foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
			margin.AddThemeConstantOverride(side, 16);
		ticket.AddChild(margin);

		var content = new VBoxContainer();
		content.AddThemeConstantOverride("separation", 10);
		margin.AddChild(content);

		content.AddChild(UiFactory.CreateLabel("CUSTOMER TICKET", 14));

		_ticketLabel = UiFactory.CreateLabel(fontSize: 15);
		_ticketLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_ticketLabel.CustomMinimumSize = new Vector2(228, 0);
		content.AddChild(_ticketLabel);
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
			Position = new Vector2(890, 70),
			FocusMode = Control.FocusModeEnum.None
		};
		backButton.Pressed += GoBack;
		AddChild(backButton);

		_resultLabel = UiFactory.CreateLabel(fontSize: 16);
		_resultLabel.Position = new Vector2(320, 545);
		AddChild(_resultLabel);
	}

	// --- Tools and clicks ---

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
			ShowResult(new RepairResult(RepairOutcome.NotPossible, "Pick a tool first (keys 1–7)."));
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

	// --- Drawing the device ---

	private void RefreshAll()
	{
		RefreshDevice();
		RefreshTicket();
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
			label.Position = new Vector2(6, 6);
			label.Size = rect.Size - new Vector2(12, 12);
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
		var statusLines = Device.Components.Select(c => $"{c.Type}: {GetStatusText(c)}");

		_ticketLabel.Text =
			$"{job.CustomerName}\n" +
			$"{Device.Model.Name}\n\n" +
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

		return Device.IsWorking ? "All done! Esc to go back, then hand it over at the counter."
			: assembly.IsClosed ? "Heat the edges, then pry it open. Esc: back to the shop."
			: nothingBroken && assembly.IsFullyAssembled && assembly.IsShieldOn ? "Seal it with adhesive to close it."
			: nothingBroken && assembly.IsFullyAssembled ? "Screw the shield back on, then seal it."
			: assembly.IsShieldOn ? "Unscrew the shield to reach the parts."
			: "Test with the multimeter. Unplug the battery first, then swap the broken part.";
	}
}
