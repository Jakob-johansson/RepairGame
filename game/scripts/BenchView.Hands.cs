using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;
using RepairGame.Core.Stock;

/// <summary>
/// Repairing by hand (H switches between this and the old way). A tool is held in the hand and used with the mouse button down,
/// and parts are dragged out of the phone, back in, or straight from the drawer.
/// Everything happens in one see-through layer on top of the mat, so the old way of clicking is left alone underneath.
/// </summary>
public partial class BenchView
{
	private const int HeatSpotCount = 24;
	private const int PrySpotCount = 14;
	private const int MostScrews = 6;

	// How long things take, in seconds of holding the button.
	private const float HeatSeconds = 0.45f;
	private const float ScrewSeconds = 0.45f;
	private const float MeasureSeconds = 0.5f;

	// How close to a spot the mouse has to be, in screen pixels.
	private const float HeatReach = 62f;
	private const float PryReach = 30f;
	private const float ScrewReach = 26f;

	/// <summary>How far the brush has to be moved, in screen pixels.</summary>
	private const float ScrubLength = 420f;

	/// <summary>Moving less than this with the button down is a click and not a drag.</summary>
	private const float DragStart = 10f;

	private static readonly Tool[] HandTools = [Tool.HeatGun, Tool.PryTool, Tool.Screwdriver, Tool.Multimeter, Tool.Adhesive, Tool.Brush];

	// The drawer with new parts, above the mat. It has the same place as the tray in the old way.
	private static readonly Rect2 DrawerRect = new(396, 54, 386, 82);
	private static readonly Rect2 OldBoxRect = new(790, 54, 64, 82);

	// Covers the drawer and the mat, but none of the tools.
	private static readonly Rect2 HandsRect = new(300, 54, 566, 474);

	private enum GrabbedFrom { Phone, Mat, Drawer }

	private readonly float[] _warmth = new float[HeatSpotCount];
	private readonly bool[] _isLoose = new bool[PrySpotCount];
	private readonly bool[] _hasGlue = new bool[HeatSpotCount];

	/// <summary>How far each screw has been turned, on its way out or in.</summary>
	private readonly float[] _turned = new float[MostScrews];
	private float _measured;
	private float _scrubbed;
	private float _nextSound;
	private bool _hasCleanedContacts;

	private HandsOnRepair _repair = null!;
	private Control _hands = null!;
	private Node2D _drawer = null!;
	private Node2D _drawerContent = null!;
	private TextureRect _heldTool = null!;
	private Texture2D? _heldToolPicture;
	private Button _wayButton = null!;

	private Vector2 _pointer;
	private Vector2 _pressedAt;
	private bool _isHolding;
	private ComponentType? _grabbed;
	private GrabbedFrom _grabbedFrom;
	private Control? _draggedIcon;
	private Vector2 _grabOffset;

	private static bool UsesHands => GameSettings.IsHandsOn;
	private bool IsPhone => Device.Model.Category == DeviceCategory.Phone;
	private bool IsLaptop => Device.Model.IsScrewed;

	private ComponentType CoverPart => HandsOnRepair.CoverOf(Device.Model);
	private ComponentType DustyPart => HandsOnRepair.DustyPartOf(Device.Model);

	/// <summary>Four in the shield, or six in the cover of a laptop.</summary>
	private int ScrewCount => IsLaptop ? 6 : 4;
	private bool HasScrewsLeft => IsLaptop ? Device.Assembly.IsClosed : Device.Assembly is { IsOpen: true, IsShieldOn: true };

	/// <summary>The inside can't be reached, also when the cover of a laptop only lies there without its screws.</summary>
	private bool IsCovered => Device.Assembly.IsClosed || Device.Assembly.IsCoverOn;

	/// <summary>The shield is held in its place, ready for its screws.</summary>
	private bool IsFittingShield => UsesHands && !IsLaptop && _selectedTool == Tool.Screwdriver
		&& Device.Assembly is { IsOpen: true, IsShieldOn: false } && _repair.HasEveryPart;

	private bool AreScrewsGoingIn => IsFittingShield || Device.Assembly.IsCoverOn;

	/// <summary>A laptop has six kinds of parts, so there the places are narrower.</summary>
	private Rect2 DrawerSlot(int index)
	{
		var width = Device.Model.Components.Count > 5 ? 62 : 75;
		return new Rect2(404 + index * width, 80, width - 5, 50);
	}

	// --- Building ---

	private void BuildHands()
	{
		_drawer = new Node2D();
		AddChild(_drawer);

		var wood = "#5a3f4c";
		var boxes = new PixelCanvas();
		_drawer.AddChild(boxes);
		boxes.Box(DrawerRect.Position.X, DrawerRect.Position.Y, DrawerRect.Size.X, DrawerRect.Size.Y, wood)
			.Box(OldBoxRect.Position.X, OldBoxRect.Position.Y, OldBoxRect.Size.X, OldBoxRect.Size.Y, "#46323f")
			.Inset(OldBoxRect.Position.X + 6, 80, OldBoxRect.Size.X - 12, 50, "#2c2a3a");
		AddText(_drawer, "OLD", OldBoxRect.Position + new Vector2(14, -2));

		_drawerContent = new Node2D();
		_drawer.AddChild(_drawerContent);

		_hands = new Control { Position = HandsRect.Position, Size = HandsRect.Size, MouseFilter = Control.MouseFilterEnum.Stop };
		_hands.GuiInput += OnHandsInput;
		_hands.Draw += DrawHands;
		AddChild(_hands);

		_heldTool = new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Visible = false,
			ZIndex = 3
		};
		AddChild(_heldTool);

		_wayButton = new Button { Position = new Vector2(Desk(18, 0).X, 525), FocusMode = Control.FocusModeEnum.None };
		_wayButton.Pressed += SwitchWay;
		AddChild(_wayButton);
	}

	private void SwitchWay()
	{
		if (Session.IsClockPaused || IsSliding)
			return;

		LetGo();
		Session.SwitchRepairWay();
		if (Device.Assembly.IsCoverOn) // the old way doesn't have this step
			_repair.LiftCover();
		PutDownTool();
		StartGestures();
		ShowResult(new RepairResult(RepairOutcome.Done,
			UsesHands ? "By hand: hold a tool and use it, and drag the parts."
			: "The old way: pick a tool (1-8) and click."));
		RefreshAll();
	}

	/// <summary>Forgets half finished work, like an edge that is only warm on one side.</summary>
	private void StartGestures()
	{
		System.Array.Clear(_warmth);
		System.Array.Clear(_isLoose);
		System.Array.Clear(_hasGlue);
		System.Array.Clear(_turned);
		_measured = _scrubbed = 0;
		_lint.Clear();
		_hasCleanedContacts = false;

		// The tray isn't used, so nothing may be left on it.
		if (UsesHands)
		{
			foreach (var part in Session.Workshop.Tray.ToList())
				Session.Workshop.PutBack(part);
		}
	}

	private void RefreshHands()
	{
		var isOn = UsesHands;
		_drawer.Visible = isOn;
		_hands.Visible = isOn;
		_tray.Visible = !isOn;
		_toolRoll.Texture = ArtStyle.Find(isOn ? "bench/tool_roll_hands" : "bench/tool_roll");
		_wayButton.Text = GameSettings.IsHandsOn ? "By hand (H)" : "Old way (H)";

		for (var i = 0; i < Tools.Length; i++)
		{
			var isHeld = isOn && Tools[i].Tool == _selectedTool && Tools[i].Tool != Tool.Multimeter;
			// Tools that the hands replace aren't on the desk at all, or they would look like something is missing.
			var isUsed = !isOn || IsHandTool(Tools[i].Tool);
			_toolAreas[i].Visible = isUsed;
			_toolAreas[i].Modulate = new Color(1, 1, 1, isHeld ? 0.15f : 1);
			_toolShadows[i].Visible = isUsed && !isHeld;
		}

		if (isOn)
			RefreshDrawer();
	}

	private void RefreshDrawer()
	{
		UiFactory.Clear(_drawerContent);
		var workshop = Session.Workshop;
		var model = Device.Model;
		AddText(_drawerContent, $"NEW PARTS: {model.Name}", new Vector2(406, 52));

		var canvas = new PixelCanvas();
		_drawerContent.AddChild(canvas);
		for (var i = 0; i < model.Components.Count; i++)
		{
			var part = PartKey.For(model, model.Components[i]);
			var slot = DrawerSlot(i);
			var count = workshop.Inventory.GetCount(part);
			canvas.Inset(slot.Position.X, slot.Position.Y, slot.Size.X, slot.Size.Y, "#2c2a3a");

			var icon = CreatePartIcon(model, part.Component, new Rect2(slot.End - PartIconSize - new Vector2(1, 2), PartIconSize));
			icon.Modulate = new Color(1, 1, 1, count > 0 ? 1 : 0.22f);
			_drawerContent.AddChild(icon);

			if (count > 0)
				AddText(_drawerContent, $"{count}", slot.Position + new Vector2(4, 24));
			else if (workshop.GetOrdered(part) > 0)
				AddTag(_drawerContent, "soon", slot.Position + new Vector2(slot.Size.X / 2 - 24, 28), "#2f6f9f");
			else if (workshop.GetInBoxes(part) > 0)
				AddTag(_drawerContent, "box", slot.Position + new Vector2(slot.Size.X / 2 - 20, 28), "#2f6f9f");
			else if (workshop.Notes.GetCount(part) > 0)
				AddTag(_drawerContent, "noted", slot.Position + new Vector2(slot.Size.X / 2 - 28, 28), "#a8842c");
			else
				AddText(_drawerContent, "none", slot.Position + new Vector2(slot.Size.X / 2 - 22, 24), "#ff9c84");
		}

		AddText(_drawerContent, $"x{workshop.ScrapParts}", new Vector2(OldBoxRect.Position.X + 16, 90));
	}

	// --- Tools in the hand ---

	private bool IsHandTool(Tool tool) => HandTools.Contains(tool) && !(IsLaptop && tool == Tool.Adhesive);

	private void SelectHandTool(Tool tool)
	{
		if (!IsHandTool(tool))
		{
			ShowResult(new RepairResult(RepairOutcome.WrongTool, tool == Tool.Adhesive
				? "No glue in a laptop. It only has screws."
				: "No tool needed. Drag the part, and the cable comes along."));
			return;
		}

		Session.Sounds.Play("pick_up");
		if (_selectedTool == tool)
		{
			PutDownTool();
			RefreshHands();
			RefreshDevice();
			return;
		}

		_selectedTool = tool;
		_measured = 0;
		var spot = Tools.First(t => t.Tool == tool);
		var path = spot.SpritePath;
		_heldToolPicture = tool != Tool.Multimeter && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
		RefreshHands();
		RefreshDevice(); // the shield is held in place with the screwdriver
	}

	private void PutDownTool()
	{
		_selectedTool = null;
		_heldToolPicture = null;
		for (var i = 0; i < Tools.Length; i++)
		{
			_toolAreas[i].Position = _toolPositions[i];
			_toolShadows[i].Position = _toolPositions[i] + Desk(1, 1);
		}
	}

	/// <summary>The end of the tool that touches the phone, as a share of its picture.</summary>
	private static Vector2 TipOf(Tool? tool) => tool switch
	{
		Tool.Screwdriver or Tool.Adhesive => new Vector2(0.5f, 0),
		Tool.PryTool => new Vector2(0.5f, 0.95f),
		_ => new Vector2(0.02f, 0.5f)
	};

	private void MoveHeldTool()
	{
		_heldTool.Visible = UsesHands && _heldToolPicture is not null && _grabbed is null && !_isAtShelf && !Session.IsClockPaused;
		if (!_heldTool.Visible)
			return;

		if (IsDigging(out var hole))
		{
			MoveDiggingBrush(hole);
			return;
		}

		_heldTool.Texture = _heldToolPicture;
		_heldTool.Size = _heldToolPicture!.GetSize() * ToolScale;
		_heldTool.Rotation = 0;

		// The heat gun is long, so it turns around instead of covering the phone.
		var tip = TipOf(_selectedTool);
		_heldTool.FlipH = _selectedTool == Tool.HeatGun && _pointer.X < BodyRect.GetCenter().X;
		if (_heldTool.FlipH)
			tip.X = 1 - tip.X;

		var isWorking = _isHolding && _selectedTool is Tool.HeatGun or Tool.Screwdriver;
		var shake = _isHolding && isWorking ? new Vector2(GD.Randf() * 2 - 1, GD.Randf() * 2 - 1) : Vector2.Zero;
		_heldTool.Position = _pointer - _heldTool.Size * tip + shake;
	}

	// --- The mouse ---

	// Moving and letting go is noticed everywhere, also when the mouse has left the mat.
	public override void _Input(InputEvent @event)
	{
		if (_hud is null)
			return;

		if (@event is InputEventMouseMotion motion)
		{
			var before = _pointer;
			_pointer = motion.Position - Position;
			if (_isHolding && UsesHands)
				OnPointerMoved(before);
		}
		else if (@event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left })
		{
			Release();
		}
	}

	private void OnHandsInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { Pressed: true } click || Session.IsClockPaused || Session.IsTransitioning || IsSliding)
			return;

		_pointer = click.Position + _hands.Position;
		if (click.ButtonIndex == MouseButton.Right)
		{
			PutDownTool();
			RefreshHands();
			RefreshDevice();
		}
		else if (click.ButtonIndex == MouseButton.Left)
		{
			Press();
		}
	}

	private void Press()
	{
		_isHolding = true;
		_pressedAt = _pointer;
		_measured = 0;
		_grabbed = null;

		var type = FindInDrawer(_pointer);
		if (type is not null)
		{
			if (Session.Workshop.Inventory.Has(PartKey.For(Device.Model, type.Value)))
				Grab(type.Value, GrabbedFrom.Drawer);
			else
				NoteFromDrawer(type.Value);
			return;
		}

		if (_selectedTool == Tool.Brush)
			return;

		var assembly = Device.Assembly;
		if (assembly.IsClosed)
		{
			if (BodyRect.HasPoint(_pointer))
				ExplainClosed();
			return;
		}

		if (assembly.IsCoverOn)
		{
			if (_selectedTool is null && BodyRect.HasPoint(_pointer))
				Finish(_repair.LiftCover(), "pick_up");
			else if (_selectedTool != Tool.Screwdriver)
				Say("The cover needs its screws. Take the screwdriver (3).");
			return;
		}

		if (_selectedTool == Tool.Adhesive)
		{
			if (assembly.IsShieldOn && _repair.HasEveryPart)
				GlueAlong(_pointer);
			else
				Finish(_repair.Glue(), "glue"); // says what has to come first
			return;
		}

		// Everything can be reached with the shield on too, and then the repair says no when the part is dropped.
		if (_selectedTool == Tool.Screwdriver && (assembly.IsShieldOn || IsFittingShield))
			return;

		if (FindPart(_pointer) is not { } part)
			return;

		_grabbedFrom = assembly.IsInstalled(part) ? GrabbedFrom.Phone : GrabbedFrom.Mat;
		_grabbed = part;
	}

	private void ExplainClosed()
	{
		if (IsLaptop)
		{
			if (_selectedTool != Tool.Screwdriver)
				Say("There's no glue here, only screws. Take the screwdriver (3).");
		}
		else if (_selectedTool is Tool.PryTool && !Device.Assembly.IsHeated)
			Say("The glue is too cold. Warm the edges first (1).");
		else if (_selectedTool is null)
			Say(Device.Assembly.IsHeated ? "The glue is soft. Take the pick (2)." : "It's glued shut. Take the heat gun (1).");
	}

	private void NoteFromDrawer(ComponentType type)
	{
		var part = PartKey.For(Device.Model, type);
		NotePart(part);
		RefreshAll();
		ShowResult(new RepairResult(RepairOutcome.NotPossible,
			$"No {type} in the drawer. It's in your notes now ({Session.Workshop.Notes.GetCount(part)})."));
	}

	private void OnPointerMoved(Vector2 before)
	{
		if (_draggedIcon is not null)
		{
			_draggedIcon.Position = _pointer - _grabOffset;
			return;
		}

		if (_grabbed is { } type && _pointer.DistanceTo(_pressedAt) > DragStart)
			Grab(type, _grabbedFrom);
		else if (_selectedTool == Tool.Brush)
			Scrub(before);
		else if (_selectedTool == Tool.PryTool)
			PryAlong(before);
		else if (_selectedTool == Tool.Adhesive)
			GlueAlong(before);
	}

	private void Release()
	{
		if (!_isHolding)
			return;

		_isHolding = false;
		_measured = 0;
		if (_grabbed is { } type && _draggedIcon is not null)
			Drop(type);
		LetGo();
	}

	/// <summary>Stops everything without doing anything with the part in the hand.</summary>
	private void LetGo()
	{
		_isHolding = false;
		var wasDragging = _draggedIcon is not null;
		_draggedIcon?.QueueFree();
		_draggedIcon = null;
		_grabbed = null;
		if (wasDragging)
			RefreshDevice();
	}

	// --- Using the tools ---

	private void ProcessHands(float delta)
	{
		MoveHeldTool();
		if (!UsesHands)
			return;

		MoveLint(delta);
		_hands.QueueRedraw();
		if (Session.IsClockPaused)
			LetGo();
		if (!_isHolding || _draggedIcon is not null)
			return;

		_nextSound -= delta;
		if (_selectedTool == Tool.HeatGun)
			HeatEdges(delta);
		else if (_selectedTool == Tool.Screwdriver)
			TurnScrews(delta);
		else if (_selectedTool == Tool.Multimeter)
			HoldProbe(delta);
	}

	private void HeatEdges(float delta)
	{
		if (IsLaptop || Device.Assembly is { IsOpen: true } or { IsHeated: true })
			return;

		var isNear = false;
		for (var i = 0; i < HeatSpotCount; i++)
		{
			if (HeatSpot(i).DistanceTo(_pointer) > HeatReach)
				continue;

			isNear = true;
			_warmth[i] = Mathf.Min(1, _warmth[i] + delta / HeatSeconds);
		}

		if (isNear)
			Session.Sounds.Hum("heat_loop");
		if (_warmth.All(w => w >= 1))
			FinishWithTool(_repair.Heat(), "click");
	}

	private void PryAlong(Vector2 before)
	{
		if (!Device.Assembly.IsHeated || Device.Assembly.IsOpen)
			return;

		for (var i = 0; i < PrySpotCount; i++)
		{
			// The mouse can jump far between two frames, so the whole way there counts.
			var closest = Geometry2D.GetClosestPointToSegment(PrySpot(i), before, _pointer);
			if (_isLoose[i] || closest.DistanceTo(PrySpot(i)) > PryReach)
				continue;

			_isLoose[i] = true;
			Session.Sounds.Play("click");
		}

		if (_isLoose.All(isLoose => isLoose))
			FinishWithTool(_repair.Open(), "pry");
	}

	private void GlueAlong(Vector2 before)
	{
		if (IsLaptop || Device.Assembly is not { IsOpen: true, IsShieldOn: true, IsGlued: false } || !_repair.HasEveryPart)
			return;

		for (var i = 0; i < HeatSpotCount; i++)
			_hasGlue[i] |= Geometry2D.GetClosestPointToSegment(HeatSpot(i), before, _pointer).DistanceTo(HeatSpot(i)) <= PryReach;

		if (_hasGlue.All(hasGlue => hasGlue))
			FinishWithTool(_repair.Glue(), "glue");
	}

	private void TurnScrews(float delta)
	{
		if (!HasScrewsLeft && !AreScrewsGoingIn)
			return;

		for (var i = 0; i < ScrewCount; i++)
		{
			if (_turned[i] >= 1 || ScrewSpot(i).DistanceTo(_pointer) > ScrewReach)
				continue;

			_turned[i] += delta / ScrewSeconds;
			PlayWhileWorking("screw");
			if (_turned[i] >= 1)
				Session.Sounds.Play("click");
		}

		if (!_turned.Take(ScrewCount).All(turned => turned >= 1))
			return;

		System.Array.Clear(_turned);
		System.Array.Clear(_hasGlue);
		if (Device.Assembly.IsCoverOn)
			CloseDevice();
		else if (IsFittingShield)
			FinishWithTool(_repair.AttachShield(), "click");
		else
			FinishWithTool(IsLaptop ? _repair.RemoveCover() : _repair.RemoveShield(), "pick_up");
	}

	private void CloseDevice()
	{
		var result = _repair.Close();
		if (result.Outcome == RepairOutcome.Done)
			StartGestures();
		FinishWithTool(result, Device.IsWorking ? "right" : "click");
	}

	private void HoldProbe(float delta)
	{
		if (_grabbed is not { } type || _measured >= 1)
			return;

		_measured += delta / MeasureSeconds;
		_meterDisplay.Text = $"{GD.Randf() * 9:0.0}".Replace(',', '.');
		if (_measured < 1)
			return;

		var result = _repair.Measure(type);
		Finish(result, "beep");
		_meterDisplay.Text = result.Outcome == RepairOutcome.Done ? Diagnosis.Measure(_bench.Job, type) : "--";
	}

	private void Scrub(Vector2 before)
	{
		var (type, place) = BrushSpot;
		if (!place.Grow(26).HasPoint(_pointer))
			return;

		var moved = before.DistanceTo(_pointer);
		_scrubbed += moved;
		if (IsDigging(out _))
			ThrowOutLint(moved, place);
		PlayWhileWorking("brush");
		if (_scrubbed < ScrubLength)
			return;

		_scrubbed = 0;
		_isHolding = false;
		_hasCleanedContacts |= Device.GetComponent(type).IsCorroded;
		Finish(_repair.Clean(type), "right");
	}

	/// <summary>A part that has been wet and is under the brush, or else the place that gets full of lint.</summary>
	private (ComponentType Type, Rect2 Place) BrushSpot
	{
		get
		{
			var assembly = Device.Assembly;
			if (!IsCovered && !assembly.IsShieldOn)
			{
				foreach (var part in Device.Components.Where(c => c.IsCorroded))
				{
					var place = assembly.IsInstalled(part.Type) ? PartRect(part.Type) : RestingRect(part.Type);
					if (place.Grow(26).HasPoint(_pointer))
						return (part.Type, place);
				}
			}

			return (DustyPart, DustyRect);
		}
	}

	/// <summary>A part that is known to be wet, and still needs the brush.</summary>
	private Component? FindGreenPart() => !IsCovered && !Device.Assembly.IsShieldOn
		? Device.Components.FirstOrDefault(c => c is { IsTested: true, IsCorroded: true })
		: null;

	private void PlayWhileWorking(string sound)
	{
		if (_nextSound > 0)
			return;

		Session.Sounds.Play(sound);
		_nextSound = 0.4f;
	}

	// --- Moving parts ---

	private void Grab(ComponentType type, GrabbedFrom from)
	{
		_grabbed = type;
		_grabbedFrom = from;

		var size = PartRect(type).Size;
		var place = from switch
		{
			GrabbedFrom.Drawer => new Rect2(_pointer - size / 2, size),
			GrabbedFrom.Mat => RestingRect(type),
			_ => PartRect(type)
		};
		_grabOffset = from == GrabbedFrom.Drawer ? size / 2 : _pressedAt - place.Position;

		_draggedIcon = CreatePartSprite(type, size);
		if (type == ComponentType.Screen && from != GrabbedFrom.Drawer)
			AddCracks(_draggedIcon);
		_draggedIcon.Position = _pointer - _grabOffset;
		_draggedIcon.ZIndex = 2;
		AddChild(_draggedIcon);
		Session.Sounds.Play("pick_up");
		RefreshDevice(); // without the part that is in the hand
	}

	private void Drop(ComponentType type)
	{
		// The hand holds a big screen far from its middle, so there it's the part itself that counts.
		var place = PartRect(type);
		var isBeside = IsBesideBody(type);
		var at = isBeside ? _draggedIcon!.Position + _draggedIcon.Size / 2 : _pointer;
		var isOverBody = BodyRect.Grow(12).HasPoint(at);
		var isInPlace = isBeside ? at.DistanceTo(place.GetCenter()) < 26 : isOverBody;
		LetGo();

		switch (_grabbedFrom)
		{
			case GrabbedFrom.Drawer when isOverBody || (isBeside && place.Grow(20).HasPoint(at)):
				var hadScrap = Session.Workshop.ScrapParts;
				Finish(_repair.Fit(type), "click");
				if (Session.Workshop.ScrapParts > hadScrap)
					ThrowAway(type);
				break;

			case GrabbedFrom.Mat when isInPlace || isOverBody:
				Finish(_repair.PutBack(type), "click");
				break;

			case GrabbedFrom.Phone when type == CoverPart && isOverBody:
				if (IsLaptop)
					Finish(_repair.PutCoverOn(), "click");
				else
					CloseDevice();
				break;

			case GrabbedFrom.Phone when !isInPlace:
				Finish(_repair.TakeOut(type), "pick_up");
				break;
		}
	}

	// The tool has done its job, so it goes back to its place on the desk.
	private void FinishWithTool(RepairResult result, string sound)
	{
		_isHolding = false;
		PutDownTool();
		Finish(result, sound);
	}

	private void Finish(RepairResult result, string sound)
	{
		ShowResult(result);
		Session.Sounds.Play(result.Outcome switch
		{
			RepairOutcome.Done => sound,
			RepairOutcome.Damaged => "crack",
			_ => "nope"
		});
		RefreshAll();
	}

	private void Say(string message)
	{
		ShowResult(new RepairResult(RepairOutcome.NotPossible, message));
		Session.Sounds.Play("nope");
	}

	// The old part goes from the mat into the box.
	private void ThrowAway(ComponentType type)
	{
		var icon = CreatePartIcon(Device.Model, type, new Rect2(RestingRect(type).GetCenter() - PartIconSize / 2, PartIconSize));
		_drawer.AddChild(icon);
		var tween = icon.CreateTween();
		tween.TweenProperty(icon, "position", OldBoxRect.GetCenter() - PartIconSize / 2, FlySeconds * 1.6f)
			.SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		tween.TweenCallback(Callable.From(icon.QueueFree));
	}

	// --- Where things are ---

	private ComponentType? FindInDrawer(Vector2 point)
	{
		for (var i = 0; i < Device.Model.Components.Count; i++)
		{
			if (DrawerSlot(i).HasPoint(point))
				return Device.Model.Components[i];
		}

		return null;
	}

	/// <summary>
	/// The part under the mouse. Boards are not square, so what is drawn there counts first.
	/// Beside every part, the smallest one nearby is taken, because it's the hardest to hit.
	/// </summary>
	private ComponentType? FindPart(Vector2 point) => Device.Model.Components
		.Select(type => (Type: type, Rect: Device.Assembly.IsInstalled(type) ? PartRect(type) : RestingRect(type)))
		.Where(p => p.Rect.Grow(4).HasPoint(point))
		.OrderByDescending(p => IsDrawnAt(p.Type, point - p.Rect.Position))
		.ThenBy(p => p.Rect.Area)
		.Select(p => (ComponentType?)p.Type)
		.FirstOrDefault();

	private bool IsDrawnAt(ComponentType type, Vector2 pointOnPart)
	{
		if (!IsPhone || type == ComponentType.Screen || FindPartPicture(Device.Model, type) is not { } path)
			return true;

		var texture = GD.Load<Texture2D>(path);
		var used = GetUsedRect(path, texture);
		var pixel = (Vector2I)(pointOnPart / PartRect(type).Size * used.Size + used.Position);
		var mask = GetHitMask(path);
		return new Rect2I(Vector2I.Zero, mask.GetSize()).HasPoint(pixel) && mask.GetBitv(pixel);
	}

	private Dictionary<ComponentType, BigPart> BigParts => IsLaptop ? LaptopParts : TabletParts;

	private static Rect2 FromMat(Rect2 rect) => new(MatPoint(rect.Position.X, rect.Position.Y), rect.Size * PixelScale);

	/// <summary>The device itself, without the screen or the keyboard that lies next to it.</summary>
	private Rect2 BodyRect => IsPhone ? PhoneRect : FromMat(IsLaptop ? LaptopBase : TabletBody);

	/// <summary>True for the parts that lie next to the open device, and not inside it.</summary>
	private bool IsBesideBody(ComponentType type) => type == ComponentType.Screen || type == CoverPart;

	/// <summary>Where the part sits in the open device.</summary>
	private Rect2 PartRect(ComponentType type) =>
		!IsPhone ? FromMat(BigParts[type].Slot)
		: type != ComponentType.Screen && TryGetSprite(type, out var path) && (IsOwnPicture(path) || FullCanvasSprites.Contains(type))
			? DrawnRect(path)
			: SlotRects[type];

	/// <summary>Where it lies on the mat when it has been taken out.</summary>
	private Rect2 RestingRect(ComponentType type)
	{
		// Big parts have nowhere else to go, so they lie a bit away from their place.
		var size = PartRect(type).Size;
		if (IsBesideBody(type))
			return new Rect2(PartRect(type).Position + (IsLaptop ? type == ComponentType.Screen ? Desk(24, -20) : Desk(20, -40) : Desk(30, 10)), size);

		if (!IsPhone)
		{
			var parking = BigParts[type].Parking!.Value;
			return new Rect2(MatPoint(parking.X, parking.Y), size);
		}

		var spot = ParkingSpots[type];
		if (type == ComponentType.Motherboard)
			spot.X = Mathf.Min(spot.X, BoardParkingEdge - size.X / PixelScale);
		return new Rect2(MatPoint(spot.X, spot.Y), size);
	}

	/// <summary>Where the brush is needed.</summary>
	private Rect2 DustyRect => !IsCovered ? PartRect(DustyPart)
		: IsPhone ? ClosedPortRect
		: FromMat(IsLaptop ? LaptopVents : TabletPort);

	/// <summary>The phone itself. Some models are smaller than the picture they are drawn on.</summary>
	private Rect2 ClosedBodyRect =>
		!IsPhone ? BodyRect
		: PhonePath(PhoneOutsidePath, "phone_outside") is var path && ResourceLoader.Exists(path) ? DrawnRect(path) : PhoneRect;

	/// <summary>Evenly spread along the whole edge of the phone, clockwise from the top left corner.</summary>
	private Vector2 HeatSpot(int index)
	{
		var edge = ClosedBodyRect.Grow(-3);
		var along = (edge.Size.X + edge.Size.Y) * 2 * index / HeatSpotCount;
		return along < edge.Size.X ? edge.Position + new Vector2(along, 0)
			: (along -= edge.Size.X) < edge.Size.Y ? new Vector2(edge.End.X, edge.Position.Y + along)
			: (along -= edge.Size.Y) < edge.Size.X ? new Vector2(edge.End.X - along, edge.End.Y)
			: new Vector2(edge.Position.X, edge.End.Y - (along - edge.Size.X));
	}

	/// <summary>Down the left side and along the bottom. The screen opens to the right, so that side isn't touched.</summary>
	private Vector2 PrySpot(int index)
	{
		const int OnTheSide = 9;
		var edge = ClosedBodyRect.Grow(-3);
		return index < OnTheSide
			? edge.Position + new Vector2(0, edge.Size.Y * (index + 0.5f) / OnTheSide)
			: new Vector2(edge.Position.X + edge.Size.X * (index - OnTheSide + 0.5f) / (PrySpotCount - OnTheSide), edge.End.Y);
	}

	private Vector2 ScrewSpot(int index)
	{
		if (!IsPhone)
		{
			var area = FromMat(IsLaptop ? LaptopBase : TabletShield).Grow(-12);
			return area.Position + area.Size * (IsLaptop ? new Vector2(index % 3 / 2f, index / 3) : new Vector2(index % 2, index / 2));
		}

		var path = PhonePath(ShieldPath, "shield");
		var shield = (IsOwnPicture(path) && ResourceLoader.Exists(path) ? DrawnRect(path) : ShieldRect).Grow(-12);
		return new Vector2(index % 2 == 0 ? shield.Position.X : shield.End.X, index < 2 ? shield.Position.Y : shield.End.Y);
	}

	/// <summary>The part in its real size, for the hand.</summary>
	private Control CreatePartSprite(ComponentType type, Vector2 size)
	{
		if (FindPartPicture(Device.Model, type) is not { } path)
		{
			var holder = new Control { Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
			var canvas = new PixelCanvas { Scale = Vector2.One * PixelScale / PixelCanvas.Pixel };
			PartArt(type)(canvas, size.X / canvas.Scale.X, size.Y / canvas.Scale.Y);
			holder.AddChild(canvas);
			return holder;
		}

		var texture = GD.Load<Texture2D>(path);
		return new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			Texture = !IsPhone || type == ComponentType.Screen ? texture : new AtlasTexture { Atlas = texture, Region = GetUsedRect(path, texture) },
			Size = size,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
	}

	/// <summary>True for a part that is in the hand right now, so it isn't drawn where it was.</summary>
	private bool IsInHand(ComponentType type) =>
		UsesHands && _draggedIcon is not null && _grabbed == type && _grabbedFrom != GrabbedFrom.Drawer;

	// --- Drawing what the hands are doing ---

	private void DrawHands()
	{
		_hands.DrawSetTransform(-_hands.Position);
		var assembly = Device.Assembly;
		var pulse = 0.55f + 0.45f * Mathf.Sin(Time.GetTicksMsec() / 180f);

		if (AreScrewsGoingIn)
		{
			for (var i = 0; i < ScrewCount; i++)
				DrawScrew(ScrewSpot(i), 1 - _turned[i], _selectedTool == Tool.Screwdriver ? pulse : 0.3f);
		}
		else if (HasScrewsLeft)
		{
			for (var i = 0; i < ScrewCount; i++)
				DrawScrew(ScrewSpot(i), _turned[i], _selectedTool == Tool.Screwdriver ? pulse : 0.3f);
		}
		else if (assembly.IsClosed)
		{
			if (_selectedTool == Tool.HeatGun && !assembly.IsHeated)
				DrawHeat();
			else if (assembly.IsHeated)
				DrawPrySpots(_selectedTool == Tool.PryTool ? 1 : pulse);
		}
		else
		{
			foreach (var type in Device.Model.Components.Where(type => !assembly.IsInstalled(type)))
				DrawFrame(PartRect(type), new Color("#9fc4ea", 0.6f));
		}

		if (assembly.IsOpen && (assembly.IsGlued || (_selectedTool == Tool.Adhesive && assembly.IsShieldOn)))
			DrawGlue(pulse);

		if (_draggedIcon is not null && _grabbed is { } inHand)
		{
			DrawFrame(PartRect(inHand), new Color("#7fd0ff", 0.4f + 0.6f * pulse));
			if (inHand == CoverPart && _grabbedFrom == GrabbedFrom.Phone)
				DrawFrame(BodyRect, new Color("#8fe08a", 0.4f + 0.6f * pulse));
		}

		DrawFlyingLint();
		if (IsDigging(out var hole))
			DrawTuft(hole);
		else if (_selectedTool == Tool.Brush && _isHolding && Device.GetComponent(BrushSpot.Type).IsCorroded)
			DrawGreen();
		if (_selectedTool == Tool.Multimeter && _draggedIcon is null)
			DrawProbe();
	}

	private void DrawHeat()
	{
		for (var i = 0; i < HeatSpotCount; i++)
		{
			var warmth = _warmth[i];
			var color = new Color("#4a5a78").Lerp(new Color("#ffa63d"), warmth);
			DrawSquare(HeatSpot(i), 8 + 4 * warmth, color);
		}
	}

	private void DrawGlue(float alpha)
	{
		for (var i = 0; i < HeatSpotCount; i++)
		{
			if (_hasGlue[i] || Device.Assembly.IsGlued)
				DrawSquare(HeatSpot(i), 10, new Color("#f0e6c8"));
			else
				DrawSquare(HeatSpot(i), 6, new Color("#ffa63d", alpha));
		}
	}

	private void DrawPrySpots(float alpha)
	{
		for (var i = 0; i < PrySpotCount; i++)
			DrawSquare(PrySpot(i), _isLoose[i] ? 6 : 10, new Color(_isLoose[i] ? "#58d0b0" : "#ffa63d", _isLoose[i] ? 1 : alpha));
	}

	private void DrawScrew(Vector2 at, float turned, float glow)
	{
		if (turned >= 1)
		{
			DrawSquare(at, 8, new Color("#1a1622"));
			return;
		}

		_hands.DrawCircle(at, 11, new Color("#ffc870", glow));
		_hands.DrawCircle(at, 8, new Color("#2a2430"));
		_hands.DrawCircle(at, 6 + turned * 3, new Color("#c8ccd4"));
		var direction = Vector2.FromAngle(0.6f - turned * Mathf.Tau * 2) * 5;
		_hands.DrawLine(at - direction, at + direction, new Color("#3a3440"), 2);
	}

	private void DrawGreen()
	{
		var left = 1 - _scrubbed / ScrubLength;
		var port = BrushSpot.Place;
		var color = new Color("#3fa58c");
		for (var i = 0; i < Mathf.CeilToInt(8 * left); i++)
			DrawSquare(port.Position + new Vector2(port.Size.X * (i + 0.5f) / 8, port.Size.Y * (0.3f + i * 5 % 7 * 0.1f)), 5, color);
	}

	private void DrawProbe()
	{
		if (!HandsRect.HasPoint(_pointer))
			return;

		var away = new Vector2(0.55f, 0.84f);
		_hands.DrawLine(_pointer, _pointer + away * 16, new Color("#d8dce4"), 3);
		_hands.DrawLine(_pointer + away * 14, _pointer + away * 74, new Color("#3a1418"), 12);
		_hands.DrawLine(_pointer + away * 16, _pointer + away * 72, new Color("#c8404a"), 8);

		if (_measured is <= 0 or >= 1)
			return;

		_hands.DrawRect(new Rect2(_pointer + new Vector2(-24, -24), new Vector2(48, 10)), new Color("#1a1622"));
		_hands.DrawRect(new Rect2(_pointer + new Vector2(-22, -22), new Vector2(44 * _measured, 6)), new Color("#9fd08a"));
	}

	private void DrawSquare(Vector2 center, float size, Color color)
	{
		var half = Vector2.One * size / 2;
		_hands.DrawRect(new Rect2(center - half - Vector2.One * 2, half * 2 + Vector2.One * 4), new Color(0.1f, 0.08f, 0.13f, color.A));
		_hands.DrawRect(new Rect2(center - half, half * 2), color);
	}

	private void DrawFrame(Rect2 rect, Color color)
	{
		_hands.DrawRect(rect, new Color(color, color.A * 0.15f));
		_hands.DrawRect(rect, color, filled: false, width: 3);
	}

	// --- Ticket and hints ---

	private string BuildHandsHint()
	{
		var assembly = Device.Assembly;
		if (Device.IsWorking)
			return DescribeNextStop(_bench.Job);

		if (assembly.IsClosed)
		{
			if (_bench.Job.IsQuickFix)
				return _selectedTool == Tool.Brush
					? $"Hold the button by the {(IsLaptop ? "vents" : "port")} and move back and forth to dig it out."
					: IsLaptop ? "Dust in the fan? Take the brush (8). No need to open it."
					: "Lint in the port? Take the brush (8). No need to open it.";

			if (IsLaptop)
				return _selectedTool == Tool.Screwdriver
					? "Hold it on each of the six screws."
					: "No glue here. Take the screwdriver (3) and open the cover.";

			if (!assembly.IsHeated)
				return _selectedTool == Tool.HeatGun
					? "Hold the button and follow the edge until it is all orange."
					: "Take the heat gun (1) to soften the glue.";

			return _selectedTool == Tool.PryTool
				? "Hold the button and run the pick along the orange edge."
				: "The glue is soft. Take the pick (2).";
		}

		if (assembly.IsCoverOn)
			return _selectedTool == Tool.Screwdriver
				? "Hold it on each of the six screws."
				: "Now the screws. Take the screwdriver (3).";

		if (assembly.IsGlued)
			return "Drag the screen onto it to close it, and see if it starts.";

		if (assembly.IsShieldOn && _repair.HasEveryPart && (assembly.IsShieldBack || _selectedTool == Tool.Adhesive))
			return _selectedTool == Tool.Adhesive
				? "Hold the button and draw glue along the whole edge."
				: "The shield is on. Now the glue (7), all around the edge.";

		if (IsFittingShield)
			return "Hold it on each of the four screws to fasten the shield.";

		if (assembly.IsShieldOn)
			return _selectedTool == Tool.Screwdriver
				? "Hold it on each of the four screws."
				: "Take the screwdriver (3). The shield has four screws.";

		if (FindGreenPart() is { } green)
			return $"The {green.Type} got wet. It isn't broken, only scrub off the green crust (8).";

		// The battery is often out only to be safe, so it's the last thing to talk about.
		var missing = Device.Components.Where(c => !assembly.IsInstalled(c.Type)).OrderBy(c => c.Type == ComponentType.Battery).FirstOrDefault();
		if (missing is { Type: ComponentType.Battery, IsReplaced: false })
			return Device.Components.Any(c => c.IsReplaced)
				? "Now put the battery back in."
				: "The battery is out, so it's safe. Swap it, or drag out the bad part.";

		if (missing is not null)
			return missing.IsReplaced ? $"Drag the new {missing.Type} back in."
				: _bench.GetStock(missing.Type) > 0 ? $"Drag in a new {missing.Type}, or put the old one back."
				: $"No new {missing.Type}. Note it in the drawer, and put the old one back.";

		if (Device.Components.Any(c => c.IsReplaced))
			return IsLaptop ? "Drag the keyboard onto the laptop. Then the screws."
				: "Every part is in. Screw the shield back on (3).";

		if (Device.Components.FirstOrDefault(c => c is { IsTested: true, IsBroken: true } or { IsCracked: true }) is { } broken)
			return broken.Type == ComponentType.Battery || !assembly.IsConnected(ComponentType.Battery)
				? $"Drag the {broken.Type} out."
				: $"The {broken.Type} is bad. Battery out first, then the {broken.Type}.";

		if (_hasCleanedContacts)
			return $"Shiny! Measure again, or {(IsLaptop ? "drag the keyboard on" : "screw the shield back on (3)")}.";

		return !Device.Components.Any(c => c.IsMeasured || c.IsTested)
			? _selectedTool == Tool.Multimeter
				? "Hold the probe still on a part until the meter beeps."
				: "What's wrong with it? Take the meter (6) and find out."
			: "Compare with Dad's journal (J). Too low? Drag it out, battery first.";
	}
}
