using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

/// <summary>
/// The soldering station to the right of the bench, for motherboards that have been taken out by hand.
/// Like the shelves it's the same scene, built just outside the screen. The rules are in <see cref="BoardRepair"/>.
/// The pictures of the boards are painted by tools/modern_art/soldering.py, which has the same places for the chips.
/// Boards that were swapped out wait here too, and one that is mended becomes a spare part.
/// </summary>
public partial class BenchView
{
	private const float ChipReach = 14f;
	private const float LegReach = 20f;

	/// <summary>How far an old chip has to be moved before it counts as taken off.</summary>
	private const float LiftDistance = 44f;

	private static readonly Rect2 StationPlace = new(872, 424, 140, 100);
	private static readonly Vector2 ChipSize = new(120, 64);
	private static readonly Vector2 LegSize = new(12, 18);
	private static readonly Rect2 IronPlace = new(884, 292, 200, 42);
	private static readonly Vector2 StationMeterPlace = new(1020, 422);
	private static readonly Rect2 OldChipTin = new(884, 420, 108, 88);

	/// <summary>The middle of the mat, a bit down because the choice of boards is above it.</summary>
	private static readonly Vector2 BoardMiddle = new(580, 314);

	private static readonly BoardChip[] AllChips = System.Enum.GetValues<BoardChip>();

	// Where the chips sit in each model, in the order of the enum: power, charging, memory, sound.
	private static readonly Vector2[] UsualPlaces = [new(70, 56), new(180, 56), new(70, 148), new(180, 148)];

	private static readonly Dictionary<string, Vector2[]> PlacesInModel = new()
	{
		["qelvo-3"] = [new(56, 58), new(190, 58), new(142, 150), new(214, 150)],
		["pomelo-x"] = [new(46, 58), new(124, 58), new(206, 58), new(206, 148)],
		["qelvo-4-pro"] = [new(34, 62), new(99, 62), new(164, 62), new(229, 62)],
		["pomelo-slate"] = [new(40, 56), new(112, 56), new(40, 148), new(112, 148)],
		["lumo-book"] = [new(64, 58), new(190, 58), new(64, 134), new(190, 134)]
	};

	private static readonly string[] SolderBlob = ["  ooooo  ", " ohhssso ", "ohhssssso", "ohssssddo", "osssssddo", " osssddo ", "  ooooo  "];
	private static readonly string[] Sparkle = ["   s   ", "   s   ", "  sss  ", "sssssss", "  sss  ", "   s   ", "   s   "];

	private static readonly string[] Puff = [" ll ", "lmmd", "lmmd", " dd "];

	private readonly Dictionary<BoardChip, Texture2D?> _chipPictures = new();
	private readonly Dictionary<BoardChip, Label> _chipCounts = new();
	private readonly Dictionary<BoardChip, Label> _chipPrints = new();
	private readonly List<(Vector2 At, float Age)> _smoke = new();

	private Node2D _deskThings = null!;
	private Control _stationOnBench = null!;
	private Node2D _station = null!;
	private Control _stationBoard = null!;
	private Control _stationHand = null!;
	private Label _stationResult = null!;
	private Label _stationHint = null!;
	private Label _stationMeter = null!;

	// Textures that are used in _Draw have to be kept, or they turn into white rectangles.
	private Texture2D? _boardPicture, _soot, _iron, _tweezers;

	private BoardRepair? _board;

	/// <summary>The board that was swapped out earlier, or null when it's the one from the device on the bench.</summary>
	private OldBoard? _oldBoard;
	private Vector2[] _chipPlaces = UsualPlaces;
	private Vector2 _boardCorner = BoardMiddle - new Vector2(250, 196);
	private Control _boardChoice = null!;
	private Label _boardName = null!;
	private Button _nextBoardButton = null!;
	private Button _scrapButton = null!;
	private Tool? _stationTool;
	private (BoardChip Chip, int Leg)? _heatedLeg;
	private float _heatedFor;
	private BoardChip? _probed;
	private float _probedFor;
	private BoardChip? _badChip;
	private BoardChip? _movedChip;
	private bool _isFromDrawer;
	private Vector2 _chipPressedAt;
	private int _oldChips;

	private static bool HasStation => Session.Workshop.Upgrades.Has(UpgradeType.MicroSolderingStation);
	private Vector2 StationPointer => _pointer - new Vector2(ScreenWidth, 0);

	private Rect2 ChipRect(BoardChip chip) =>
		new(_boardCorner + _chipPlaces[(int)chip] * PixelCanvas.Pixel - ChipSize / 2, ChipSize);

	/// <summary>Three legs above the chip and three below it.</summary>
	private Rect2 LegRect(BoardChip chip, int leg)
	{
		var body = ChipRect(chip);
		var x = body.GetCenter().X + (leg % 3 - 1) * 38 - LegSize.X / 2;
		return new Rect2(x, leg < 3 ? body.Position.Y - LegSize.Y : body.End.Y, LegSize.X, LegSize.Y);
	}

	private static Rect2 ChipDrawerRect(BoardChip chip) => new(36, 96 + (int)chip * 96, 236, 86);

	// --- Building ---

	private void BuildStation()
	{
		_stationOnBench = new Control { Position = StationPlace.Position, Size = StationPlace.Size };
		AddChild(_stationOnBench);
		ArtStyle.AddPicture(_stationOnBench, "bench/solder_station", new Rect2(Vector2.Zero, StationPlace.Size));
		AddArea(_stationOnBench, new Rect2(Vector2.Zero, StationPlace.Size), "Soldering station (D)", () => SlideTo(Place.Station));
		AddTag(_stationOnBench, "Solder (D)", new Vector2(4, 76), "#4a4476");

		_station = new Node2D { Position = new Vector2(ScreenWidth, 0) };
		AddChild(_station);

		// Without the picture there's still a desk to work on.
		_station.AddChild(UiFactory.CreateRect(Vector2.Zero, new Vector2(ScreenWidth, 648), new Color("#6a463c")));
		ArtStyle.AddPicture(_station, "bench/solder_desk", new Rect2(0, 0, ScreenWidth, 648));

		_soot = ArtStyle.Find("bench/soot");
		_iron = ArtStyle.Find("tools/soldering_iron");
		_tweezers = ArtStyle.Find("tools/tweezers");
		foreach (var chip in AllChips)
			_chipPictures[chip] = ArtStyle.Find($"bench/chip_{chip.ToString().ToLowerInvariant()}");

		_stationBoard = new Control { Size = new Vector2(ScreenWidth, 648), TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
		_stationBoard.GuiInput += OnStationInput;
		_stationBoard.Draw += DrawStation;
		_station.AddChild(_stationBoard);

		AddText(_station, "CHIPS", new Vector2(36, 66));
		AddText(_station, "OLD", OldChipTin.Position + new Vector2(32, -26));
		foreach (var chip in AllChips)
		{
			var drawer = ChipDrawerRect(chip).Position;
			AddText(_station, chip.ToString(), drawer + new Vector2(136, 14));
			_chipCounts[chip] = AddText(_station, "", drawer + new Vector2(136, 42));

			// What the chip should show is printed on the board, like on real ones.
			var print = AddText(_station, "", Vector2.Zero, "#eaf4ee");
			print.Size = new Vector2(200, 24);
			print.HorizontalAlignment = HorizontalAlignment.Center;
			_chipPrints[chip] = print;
		}

		BuildStationMeter();
		BuildBoardChoice();

		var note = new Panel { Position = new Vector2(20, 533), Size = new Vector2(934, 58), MouseFilter = Control.MouseFilterEnum.Ignore };
		var box = new StyleBoxFlat { BgColor = new Color("#23283fe6"), BorderColor = new Color("#a8743f") };
		box.SetBorderWidthAll(2);
		box.SetCornerRadiusAll(4);
		note.AddThemeStyleboxOverride("panel", box);
		_station.AddChild(note);
		_stationResult = AddText(_station, "", new Vector2(30, 536));
		_stationHint = AddText(_station, "", new Vector2(30, 560), "#f0dcc0");

		var back = new Button { Text = "< Bench (A)", Position = new Vector2(24, 494), FocusMode = Control.FocusModeEnum.None };
		back.Pressed += () => SlideTo(Place.Bench);
		_station.AddChild(back);

		_stationHand = new Control { Size = new Vector2(ScreenWidth, 648), MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.Nearest, ZIndex = 3 };
		_stationHand.Draw += DrawStationHand;
		_station.AddChild(_stationHand);
	}

	private void BuildStationMeter()
	{
		var path = Tools.First(t => t.Tool == Tool.Multimeter).SpritePath;
		if (ResourceLoader.Exists(path))
			_station.AddChild(CreatePixelSprite(path, StationMeterPlace));

		_stationMeter = UiFactory.CreateLabel("--", 15);
		_stationMeter.AddThemeColorOverride("font_color", new Color("#1d2b1f"));
		_stationMeter.Position = StationMeterPlace + MeterDisplayArea.Position * PixelScale;
		_stationMeter.Size = MeterDisplayArea.Size * PixelScale;
		_stationMeter.HorizontalAlignment = HorizontalAlignment.Center;
		_stationMeter.VerticalAlignment = VerticalAlignment.Center;
		_stationMeter.MouseFilter = Control.MouseFilterEnum.Ignore;
		_station.AddChild(_stationMeter);
	}

	/// <summary>Above the board: which one it is, and the way to the other ones.</summary>
	private void BuildBoardChoice()
	{
		_boardChoice = new Control { Position = new Vector2(320, 70), Size = new Vector2(520, 32), MouseFilter = Control.MouseFilterEnum.Ignore };
		_station.AddChild(_boardChoice);

		_boardName = AddText(_boardChoice, "", new Vector2(6, 4));
		_nextBoardButton = new Button { Text = "Next board >", Position = new Vector2(382, 0), FocusMode = Control.FocusModeEnum.None };
		_nextBoardButton.Pressed += OpenNextBoard;
		_boardChoice.AddChild(_nextBoardButton);

		_scrapButton = new Button { Text = "Scrap it", Position = new Vector2(272, 0), FocusMode = Control.FocusModeEnum.None };
		_scrapButton.Pressed += ScrapBoard;
		_boardChoice.AddChild(_scrapButton);
	}

	private void RefreshStation()
	{
		_nextBoardButton.Visible = BoardsToChoose().Count(b => b != _oldBoard || _board is { IsInDrawer: true }) > 0;
		_scrapButton.Visible = _oldBoard is not null && _board is { IsInDrawer: false };
		_stationOnBench.Visible = HasStation;
		_deskThings.Visible = !HasStation; // the mug has to move
		foreach (var (chip, label) in _chipCounts)
		{
			var count = Session.Workshop.Chips.GetCount(chip);
			var ordered = Session.Workshop.Chips.GetOrdered(chip);
			label.Text = count > 0 ? $"x{count}{(ordered > 0 ? $" +{ordered}" : "")}" : ordered > 0 ? "tomorrow" : "none";
			label.AddThemeColorOverride("font_color", new Color(count > 0 ? "#f0e6d8" : ordered > 0 ? "#9fd08a" : "#ff9c84"));
		}
	}

	// --- Going there and back ---

	private bool HasBoardFromBench => !_isBenchEmpty && !Device.Assembly.IsInstalled(ComponentType.Motherboard);

	/// <summary>The board from the device on the bench first (null here), and then the old ones that were swapped out.</summary>
	private List<OldBoard?> BoardsToChoose()
	{
		var boards = new List<OldBoard?>();
		if (HasBoardFromBench)
			boards.Add(null);
		boards.AddRange(Session.Workshop.OldBoards);
		return boards;
	}

	/// <summary>The board comes along to the station, so it has to be out. Otherwise there may be old ones waiting.</summary>
	private bool TryOpenStation()
	{
		var boards = BoardsToChoose();
		if (boards.Count == 0)
		{
			Say("Take the motherboard out first. The station is only for boards.");
			return false;
		}

		OpenBoard(boards[0]);
		return true;
	}

	private void OpenBoard(OldBoard? oldBoard)
	{
		_oldBoard = oldBoard;
		_board = oldBoard is null ? Session.Day.OpenBoard(_repair.Job) : Session.Day.OpenBoard(oldBoard);
		LetGoAtStation();
		_badChip = null;
		_stationTool = null;
		_stationMeter.Text = "--";
		_smoke.Clear();
		LayDownBoard(oldBoard?.Model ?? Device.Model);

		var name = oldBoard is not null ? $"Old {oldBoard.Model.Name} board"
			: $"{(IsOwnPhone(_repair.Job) ? "Your" : $"{_repair.Job.CustomerName}'s")} {Device.Model.Name}";
		_boardName.Text = name;
		ShowResult(new RepairResult(RepairOutcome.Done, oldBoard is null
			? $"The board from {(IsOwnPhone(_repair.Job) ? "your" : $"{_repair.Job.CustomerName}'s")} {Device.Model.Name}, up close."
			: $"An {name.ToLowerInvariant().Replace(oldBoard.Model.Name.ToLowerInvariant(), oldBoard.Model.Name)} you swapped out. Mend it, and it's a spare part."));
		RefreshStation();
	}

	/// <summary>Every model has a board of its own, with the chips in other places.</summary>
	private void LayDownBoard(DeviceModel model)
	{
		var own = ArtStyle.Find($"phones/{model.Id}/board_closeup");
		_boardPicture = own ?? ArtStyle.Find("bench/board_closeup");
		_chipPlaces = own is not null && PlacesInModel.TryGetValue(model.Id, out var places) ? places : UsualPlaces;

		var size = _boardPicture is null ? new Vector2(500, 392) : _boardPicture.GetSize() * PixelCanvas.Pixel;
		_boardCorner = ((BoardMiddle - size / 2) / PixelCanvas.Pixel).Round() * PixelCanvas.Pixel;

		// On a narrow board the chips are so close that the volts need a line of their own.
		var isTight = _chipPlaces[1].X - _chipPlaces[0].X < 70;
		foreach (var (chip, print) in _chipPrints)
		{
			print.Text = $"{chip.ToString().ToUpperInvariant()}{(isTight ? "\n" : " ")}{BoardRepair.PrintedVolts(chip)}";
			print.Position = new Vector2(ChipRect(chip).GetCenter().X - 100, ChipRect(chip).Position.Y - (isTight ? 66 : 48));
		}
	}

	private void OpenNextBoard()
	{
		var boards = BoardsToChoose();
		if (boards.Count == 0 || Session.IsClockPaused || IsSliding)
			return;

		// A mended board isn't in the list anymore, and then it starts from the beginning.
		OpenBoard(boards[(boards.IndexOf(_oldBoard) + 1) % boards.Count]);
		Session.Sounds.Play("pick_up");
	}

	private void ScrapBoard()
	{
		if (_oldBoard is not { } board || Session.IsClockPaused || IsSliding)
			return;

		Session.Workshop.Scrap(board);
		Session.Sounds.Play("click");
		if (BoardsToChoose() is { Count: > 0 } left)
			OpenBoard(left[0]);
		else
			SlideTo(Place.Bench);
		ShowResult(new RepairResult(RepairOutcome.Done, "Into the box with old parts. Nilla buys them."));
	}

	/// <summary>Dropping the board on the station is the same as going there with it.</summary>
	private bool TryDropOnStation(ComponentType type)
	{
		if (type != ComponentType.Motherboard || _grabbedFrom == GrabbedFrom.Drawer || !HasStation || !StationPlace.Grow(20).HasPoint(_pointer))
			return false;

		if (_grabbedFrom == GrabbedFrom.Phone)
		{
			var result = _repair.TakeOut(type);
			if (result.Outcome != RepairOutcome.Done)
			{
				Finish(result, "pick_up");
				return true;
			}
		}

		RefreshAll();
		SlideTo(Place.Station);
		return true;
	}

	// --- The mouse ---

	private void SelectStationTool(Tool tool)
	{
		if (tool is not (Tool.HeatGun or Tool.Multimeter))
		{
			Say("Here you only need the iron (1) and the meter (4).");
			return;
		}

		LetGoAtStation();
		Session.Sounds.Play("pick_up");
		_stationTool = _stationTool == tool ? null : tool;
	}

	// The iron has the key of the heat gun, because both of them are what gets hot.
	private bool HoldsIron => _stationTool == Tool.HeatGun;
	private bool HoldsProbe => _stationTool == Tool.Multimeter;

	private void OnStationInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { Pressed: true } click || _board is null || Session.IsClockPaused || Session.IsTransitioning || IsSliding)
			return;

		_pointer = click.Position + new Vector2(ScreenWidth, 0);
		if (click.ButtonIndex == MouseButton.Right)
		{
			LetGoAtStation();
			_stationTool = null;
		}
		else if (click.ButtonIndex == MouseButton.Left)
		{
			PressAtStation(click.Position);
		}
	}

	private void PressAtStation(Vector2 at)
	{
		if (IronPlace.HasPoint(at))
		{
			SelectStationTool(Tool.HeatGun);
			return;
		}

		if (new Rect2(StationMeterPlace, new Vector2(120, 192)).HasPoint(at))
		{
			SelectStationTool(Tool.Multimeter);
			return;
		}

		foreach (var chip in AllChips)
		{
			if (!ChipDrawerRect(chip).HasPoint(at))
				continue;

			if (Session.Workshop.Chips.Has(chip))
				GrabChip(chip, fromDrawer: true);
			else
				Say($"No {chip} chip left. Order one at a computer, under Chips.");
			return;
		}

		if (HoldsIron && FindLeg(at) is { } leg)
		{
			_heatedLeg = leg;
			_heatedFor = 0;
			return;
		}

		if (FindChip(at) is not { } found)
			return;

		var spot = _board!.Board.Get(found);
		if (spot is { IsLoose: true, IsNew: false })
			GrabChip(found, fromDrawer: false);
		else if (HoldsProbe)
			(_probed, _probedFor) = (found, 0);
		else if (HoldsIron && !spot.IsEmpty)
			Say("Not on the chip itself. Hold the iron on its legs.");
		else
			FinishAtStation(_board.LiftOff(found), "pick_up"); // says why it can't be moved
	}

	private void GrabChip(BoardChip chip, bool fromDrawer)
	{
		_movedChip = chip;
		_isFromDrawer = fromDrawer;
		_chipPressedAt = StationPointer;
		Session.Sounds.Play("pick_up");
	}

	private void ReleaseAtStation()
	{
		if (_heatedLeg is not null)
			LiftIron();

		if (_movedChip is { } chip)
		{
			var at = StationPointer;
			_movedChip = null;
			if (!_isFromDrawer)
			{
				if (at.DistanceTo(_chipPressedAt) > LiftDistance)
				{
					FinishAtStation(_board!.LiftOff(chip), "click");
					_oldChips++;
				}
			}
			else if (FindChip(at) is { } place)
			{
				FinishAtStation(_board!.Place(chip, place), "snap");
				RefreshStation();
			}
		}

		LetGoAtStation();
	}

	private void LetGoAtStation()
	{
		if (_probed is not null && _probedFor < 1)
			_stationMeter.Text = "--"; // lifted before the meter was done
		_heatedLeg = null;
		_heatedFor = 0;
		_probed = null;
		_probedFor = 0;
		_movedChip = null;
	}

	private BoardChip? FindChip(Vector2 at) => AllChips
		.Where(chip => ChipRect(chip).Grow(ChipReach).HasPoint(at))
		.Select(chip => (BoardChip?)chip)
		.FirstOrDefault();

	private (BoardChip Chip, int Leg)? FindLeg(Vector2 at) => AllChips
		.SelectMany(chip => Enumerable.Range(0, Board.LegsPerChip).Select(leg => (Chip: chip, Leg: leg)))
		.Select(l => (Spot: l, Distance: LegRect(l.Chip, l.Leg).GetCenter().DistanceTo(at)))
		.Where(l => l.Distance <= LegReach)
		.OrderBy(l => l.Distance)
		.Select(l => ((BoardChip, int)?)l.Spot)
		.FirstOrDefault();

	// --- Working ---

	private void ProcessStation(float delta)
	{
		if (_place != Place.Station)
			return;

		if (Session.IsClockPaused)
			LetGoAtStation();

		_stationHint.Text = BuildStationHint();
		HeatLeg(delta);
		HoldProbeOnChip(delta);

		for (var i = _smoke.Count - 1; i >= 0; i--)
		{
			_smoke[i] = (_smoke[i].At + new Vector2(Mathf.Sin(_smoke[i].Age * 5 + i) * 14, -46) * delta, _smoke[i].Age + delta);
			if (_smoke[i].Age > 1.1f)
				_smoke.RemoveAt(i);
		}

		_stationBoard.QueueRedraw();
		_stationHand.QueueRedraw();
	}

	private void HeatLeg(float delta)
	{
		if (_heatedLeg is not { } leg)
			return;

		if (LegRect(leg.Chip, leg.Leg).GetCenter().DistanceTo(StationPointer) > LegReach * 1.4f)
		{
			LiftIron();
			return;
		}

		var spot = _board!.Board.Get(leg.Chip);
		if (spot.IsEmpty || (spot.IsNew && spot.IsSoldered(leg.Leg)))
		{
			LiftIron(); // nothing to melt, and the answer says why
			return;
		}

		Session.Sounds.Hum("solder_loop");
		var wasMelted = BoardRepair.IsMelted(_heatedFor);
		_heatedFor += delta;
		if (!wasMelted && BoardRepair.IsMelted(_heatedFor))
			Session.Sounds.Play("melt");

		if (GD.Randf() < delta * (BoardRepair.IsMelted(_heatedFor) ? 7 : 2))
			_smoke.Add((LegRect(leg.Chip, leg.Leg).GetCenter(), 0.4f));

		if (BoardRepair.IsSmoking(_heatedFor))
			LiftIron();
	}

	private void LiftIron()
	{
		var (chip, leg) = _heatedLeg!.Value;
		var smokes = BoardRepair.IsSmoking(_heatedFor);
		var result = _board!.Solder(chip, leg, _heatedFor);
		_heatedLeg = null;
		_heatedFor = 0;

		if (smokes && result.Outcome != RepairOutcome.Done)
		{
			for (var i = 0; i < 6; i++)
				_smoke.Add((LegRect(chip, leg).GetCenter() + new Vector2(GD.Randf() * 24 - 12, GD.Randf() * 12 - 6), GD.Randf() * 0.3f));
			ShowResult(result);
			Session.Sounds.Play("fizz");
			return;
		}

		FinishAtStation(result, _board.Board.IsWorking ? "right" : "click");
	}

	private void HoldProbeOnChip(float delta)
	{
		if (_probed is not { } chip || _probedFor >= 1)
			return;

		if (!ChipRect(chip).Grow(ChipReach).HasPoint(StationPointer))
		{
			LetGoAtStation();
			return;
		}

		_probedFor += delta / MeasureSeconds;
		_stationMeter.Text = $"{GD.Randf() * 6:0.0}".Replace(',', '.');
		if (_probedFor < 1)
			return;

		FinishAtStation(_board!.Measure(chip), "beep");
		_stationMeter.Text = _board.Read(chip);
		if (_board.Board.Get(chip).IsFastened && _board.Read(chip) != BoardRepair.PrintedVolts(chip))
			_badChip = chip;
	}

	private void FinishAtStation(RepairResult result, string sound)
	{
		ShowResult(result);
		RefreshStation(); // a mended old board is in the drawer now
		Session.Sounds.Play(result.Outcome == RepairOutcome.Done ? sound : "nope");
	}

	private string BuildStationHint()
	{
		if (_board is null)
			return "";

		var board = _board.Board;
		if (_board.IsInDrawer)
			return _nextBoardButton.Visible ? "It's in the drawer at the bench now. There are more boards to mend." : "It's in the drawer at the bench now, for the next one who needs it.";

		var part = Device.GetComponent(ComponentType.Motherboard);
		if (board.IsWorking)
			return part.IsMended ? "Take it back to the bench (A), and drag it into its place."
				: part.IsCorroded ? "The chips are fine. It only got wet, so brush it at the bench (A, then 6)."
				: "Every chip on it works. It's something else in the device.";

		foreach (var chip in AllChips)
		{
			var spot = board.Get(chip);
			if (spot.IsEmpty)
				return Session.Workshop.Chips.Has(chip) ? $"Drag a new {chip} chip from the drawer to its place."
					: Session.Workshop.Chips.GetOrdered(chip) > 0 ? $"A new {chip} chip comes with the mail tomorrow. The board can wait here."
					: $"No {chip} chip left. Order one at a computer, under Chips.";
			if (spot is { IsNew: true, IsFastened: false })
				return HoldsIron ? "Hold it on each leg, and let go when the solder shines."
					: $"Take the iron (1), and solder all the legs of the {chip} chip.";
			if (spot.IsLoose)
				return $"Drag the old {chip} chip off the board.";
			if (!spot.IsFastened)
				return $"Do all six legs of the {chip} chip. Let go when the solder shines.";
		}

		if (_badChip is { } bad)
			return HoldsIron ? $"Hold it on a leg of the {bad} chip, and let go when the solder shines."
				: $"The {bad} chip shows too little. Take the iron (1) and melt its legs loose.";

		return HoldsProbe ? "Hold the probe on a chip, and compare with the number on the board."
			: board.LooksBurnt ? "Something has burnt here. Measure it to be sure (4)."
			: "Which chip is bad? Take the meter (4) and measure them.";
	}

	// --- Drawing ---

	private void DrawStation()
	{
		if (_board is null)
			return;

		_drawOn = _stationBoard;
		var boardRect = new Rect2(_boardCorner, _boardPicture is null ? new Vector2(500, 392) : _boardPicture.GetSize() * PixelCanvas.Pixel);
		if (_boardPicture is null)
			_stationBoard.DrawRect(boardRect, new Color("#2f6a58"));
		else
			_stationBoard.DrawTextureRect(_boardPicture, boardRect, false);

		foreach (var chip in AllChips)
		{
			var spot = _board.Board.Get(chip);
			var isInHand = _movedChip == chip && !_isFromDrawer;
			for (var leg = 0; leg < Board.LegsPerChip; leg++)
				DrawLeg(chip, leg, spot, hasLeg: !spot.IsEmpty && !isInHand);

			if (!spot.IsEmpty && !isInHand)
				DrawChip(_stationBoard, chip, ChipRect(chip).Position);
			if (_board.Board.LooksBurnt && _board.Board.Faulty == chip && !spot.IsEmpty && !isInHand && _soot is not null)
				_stationBoard.DrawTextureRect(_soot, new Rect2(ChipRect(chip).Position - new Vector2(16, 24), _soot.GetSize() * PixelCanvas.Pixel), false);
			if (_movedChip == chip && _isFromDrawer && spot.IsEmpty)
				DrawFrame(ChipRect(chip).Grow(4), new Color("#7fd0ff"));

			var count = Session.Workshop.Chips.GetCount(chip) - (_movedChip == chip && _isFromDrawer ? 1 : 0);
			if (count > 0)
				DrawChip(_stationBoard, chip, ChipDrawerRect(chip).Position + new Vector2(8, 11));
		}

		for (var i = 0; i < Mathf.Min(_oldChips, 4); i++)
			_stationBoard.DrawRect(new Rect2(OldChipTin.Position + new Vector2(16 + i * 18, 22 + i % 2 * 24), new Vector2(26, 16)), new Color("#2a2740"));

		if (!HoldsIron && _iron is not null)
			_stationBoard.DrawTextureRect(_iron, new Rect2(IronPlace.Position + new Vector2(6, 5), _iron.GetSize() * ToolScale), false);
	}

	private void DrawChip(CanvasItem on, BoardChip chip, Vector2 at)
	{
		if (_chipPictures[chip] is { } picture)
			on.DrawTextureRect(picture, new Rect2(at, ChipSize), false);
		else
			on.DrawRect(new Rect2(at, ChipSize), new Color("#2a2740"));
	}

	/// <summary>The pad on the board, the leg of the chip, and the solder that holds them together. Hot solder shines, and then it burns.</summary>
	private void DrawLeg(BoardChip chip, int leg, ChipSpot spot, bool hasLeg)
	{
		var rect = LegRect(chip, leg);
		var isTop = leg < 3;
		var center = rect.GetCenter() + new Vector2(0, isTop ? -4 : 4);
		var isHeated = _heatedLeg is { } heated && heated == (chip, leg);

		_stationBoard.DrawRect(new Rect2(center - new Vector2(10, 9), new Vector2(20, 18)), new Color("#1d2f3c"));
		_stationBoard.DrawRect(new Rect2(center - new Vector2(8, 7), new Vector2(16, 14)), new Color("#c89848"));
		if (hasLeg)
		{
			_stationBoard.DrawRect(rect, new Color("#1a1426"));
			_stationBoard.DrawRect(new Rect2(rect.Position + new Vector2(2, 0), rect.Size - new Vector2(4, 0)), new Color("#a9a6c0"));
			_stationBoard.DrawRect(new Rect2(rect.Position + new Vector2(2, 0), new Vector2(2, rect.Size.Y)), new Color("#dcdaea"));
		}

		if (!spot.IsEmpty && spot.IsSoldered(leg) || isHeated)
		{
			var melted = isHeated ? Mathf.Clamp(_heatedFor / BoardRepair.MeltSeconds, 0, 1) : 0;
			var burnt = isHeated ? Mathf.Clamp((_heatedFor - BoardRepair.MeltSeconds) / (BoardRepair.SmokeSeconds - BoardRepair.MeltSeconds), 0, 1) : 0;
			var solder = new Color("#8d8aa6").Lerp(new Color("#f4f2ff"), melted).Lerp(new Color("#ff7a3c"), burnt * burnt);
			DrawPixels(center, SolderBlob, pixel => pixel switch { 'o' => new Color("#3a3650").Lerp(solder, 0.25f), 'h' => solder.Lightened(0.6f), 'd' => solder.Darkened(0.22f), _ => solder });
			if (melted >= 1 && burnt < 0.6f)
				DrawPixels(center + new Vector2(-10, -10), Sparkle, _ => Colors.White, 0.7f + 0.3f * Mathf.Sin(Seconds * 16));
		}
		else if (HoldsIron && hasLeg && spot.IsNew)
		{
			// These are still left to do.
			DrawFrame(new Rect2(center - new Vector2(13, 12), new Vector2(26, 24)), HintColor with { A = 0.5f + 0.4f * Mathf.Sin(Seconds * 6) });
		}
	}

	/// <summary>How hot the leg is. The green part is the right time to let go.</summary>
	private void DrawHeatBar(Vector2 center)
	{
		const float Width = 60;
		var melt = Width * BoardRepair.MeltSeconds / BoardRepair.SmokeSeconds;
		var corner = (center - new Vector2(Width / 2, 5)).Round();
		_stationHand.DrawRect(new Rect2(corner - new Vector2(4, 2), new Vector2(Width + 8, 12)), new Color("#1a1426"));
		_stationHand.DrawRect(new Rect2(corner - new Vector2(2, 4), new Vector2(Width + 4, 16)), new Color("#1a1426"));
		_stationHand.DrawRect(new Rect2(corner, new Vector2(melt, 8)), new Color("#4a4476"));
		_stationHand.DrawRect(new Rect2(corner + new Vector2(melt, 0), new Vector2(Width - melt, 8)), new Color("#4f9a5c"));
		_stationHand.DrawRect(new Rect2(corner + new Vector2(Width - 8, 0), new Vector2(8, 8)), new Color("#d8643c"));

		var at = corner + new Vector2(Mathf.Snapped(Width * Mathf.Min(1, _heatedFor / BoardRepair.SmokeSeconds), 2) - 2, -4);
		_stationHand.DrawRect(new Rect2(at, new Vector2(4, 16)), Colors.White);
	}

	private void DrawStationHand()
	{
		if (_place != Place.Station)
			return;

		_drawOn = _stationHand;
		foreach (var (at, age) in _smoke)
			DrawPixels(at, Puff, pixel => pixel switch { 'l' => new Color("#e4e0ee"), 'd' => new Color("#8f8aa4"), _ => new Color("#bdb8cc") }, Mathf.Max(0, 1 - age / 1.1f) * 0.8f);

		var pointer = StationPointer;
		if (_movedChip is { } chip)
		{
			DrawChip(_stationHand, chip, pointer - ChipSize / 2);
			if (_tweezers is not null)
			{
				var size = _tweezers.GetSize() * ToolScale;
				_stationHand.DrawTextureRect(_tweezers, new Rect2(pointer - new Vector2(size.X / 2, size.Y - 10), size), false);
			}
		}
		else if (HoldsIron && _iron is not null)
		{
			var size = _iron.GetSize() * ToolScale;
			_stationHand.DrawTextureRect(_iron, new Rect2(pointer - new Vector2(-2, size.Y / 2 - 4), size), false);
			if (_heatedLeg is { } leg)
				DrawHeatBar(LegRect(leg.Chip, leg.Leg).GetCenter() + new Vector2(0, leg.Leg < 3 ? -34 : 30));
		}
		else if (HoldsProbe)
		{
			DrawProbeAt(_stationHand, pointer, _probed is null ? 0 : _probedFor);
		}
	}
}
