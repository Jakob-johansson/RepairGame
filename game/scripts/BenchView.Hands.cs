using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;
using RepairGame.Core.Stock;

/// <summary>
/// The repair itself. A tool is held in the hand and used with the mouse button down, and parts are dragged out of the device,
/// back in, or straight from the drawer. One see-through layer on top of the mat takes the mouse, and draws what the hands are doing.
/// </summary>
public partial class BenchView
{
    private const int HeatSpotCount = 24;
    private const int PrySpotCount = 24;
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

    // The drawer with new parts, above the device.
    private static readonly Rect2 DrawerRect = new(396, 54, 386, 82);
    /// <summary>Changes between the new and the used parts. Only there when there are used ones.</summary>
    private static readonly Rect2 UsedTabRect = new(676, 54, 104, 24);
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

    private Vector2 _pointer;
    private Vector2 _pressedAt;
    private bool _isHolding;
    private ComponentType? _grabbed;
    private GrabbedFrom _grabbedFrom;
    private bool _showsUsed;
    private Control? _draggedIcon;
    private Vector2 _grabOffset;

    private bool IsPhone => Device.Model.Category == DeviceCategory.Phone;
    private bool IsScrewed => Device.Model.IsScrewed;

    private ComponentType CoverPart => HandsOnRepair.CoverOf(Device.Model);
    private ComponentType DustyPart => HandsOnRepair.DustyPartOf(Device.Model);

    /// <summary>Four in the shield, a watch or a small console, and six in the cover of the big ones.</summary>
    private int ScrewCount => IsScrewed && !Device.Model.IsHandheld && !IsWatch ? 6 : 4;
    private string ScrewsInWords => ScrewCount == 6 ? "six" : "four";

    /// <summary>What the player would call the part that closes it.</summary>
    private string CoverName => IsPhone ? "screen" : IsWatch ? "back" : Device.Model.IsHandheld ? "front" : Device.Model.HasPaste ? "lid" : CoverPart.Name();
    private bool HasScrewsLeft => IsScrewed ? Device.Assembly.IsClosed : Device.Assembly is { IsOpen: true, IsShieldOn: true };

    /// <summary>The inside can't be reached, also when the cover of a laptop only lies there without its screws.</summary>
    private bool IsCovered => Device.Assembly.IsClosed || Device.Assembly.IsCoverOn;

    /// <summary>The shield is held in its place, ready for its screws.</summary>
    private bool IsFittingShield => !IsScrewed && _selectedTool == Tool.Screwdriver
        && Device.Assembly is { IsOpen: true, IsShieldOn: false } && _repair.HasEveryPart;

    private bool AreScrewsGoingIn => IsFittingShield || Device.Assembly.IsCoverOn;

    /// <summary>A laptop has six kinds of parts, so there the places are narrower.</summary>
    private Rect2 DrawerSlot(int index)
    {
        var width = Device.Model.Components.Count > 5 ? 62 : 75;
        return new Rect2(404 + index * width, 80, width - 5, 50);
    }

    /// <summary>The small yellow note on a place in the drawer. A click on it writes down one more of that part.</summary>
    private Rect2 NoteRect(int index) => new(DrawerSlot(index).Position + new Vector2(2, 2), new Vector2(22, 20));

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
        StopPlaying();
    }

    private void RefreshHands()
    {
        for (var i = 0; i < Tools.Length; i++)
        {
            var isHeld = Tools[i].Tool == _selectedTool && Tools[i].Tool != Tool.Multimeter;
            var isUsed = IsUseful(Tools[i].Tool);
            _toolAreas[i].Visible = isUsed;
            _toolAreas[i].Modulate = new Color(1, 1, 1, isHeld ? 0.15f : 1);
            _toolShadows[i].Visible = isUsed && !isHeld;

            // In a console with a fan the tube is a syringe with paste, and a watch needs a tiny screwdriver.
            if (Tools[i].Tool is Tool.Adhesive or Tool.Screwdriver && ToolPicture(Tools[i]) is { } picture)
                foreach (var shown in new[] { _toolAreas[i].GetChild(0), _toolShadows[i] }.OfType<TextureRect>())
                    shown.Texture = picture;
        }

        RefreshDrawer();
    }

    private void RefreshDrawer()
    {
        UiFactory.Clear(_drawerContent);
        var workshop = Session.Workshop;
        var model = Device.Model;
        var usedCount = model.Components.Sum(_repair.GetUsedStock);
        _showsUsed &= usedCount > 0;
        AddText(_drawerContent, $"{(_showsUsed ? "USED" : "NEW")} PARTS: {model.Name}", new Vector2(406, 52));
        if (usedCount > 0)
            AddTag(_drawerContent, _showsUsed ? "To new" : $"Used ({usedCount})", UsedTabRect.Position + new Vector2(0, 2), "#7a5a34");

        var canvas = new PixelCanvas();
        _drawerContent.AddChild(canvas);
        for (var i = 0; i < model.Components.Count; i++)
        {
            var part = PartKey.For(model, model.Components[i]);
            var slot = DrawerSlot(i);
            var count = _showsUsed ? _repair.GetUsedStock(part.Component) : workshop.Inventory.GetCount(part);
            canvas.Inset(slot.Position.X, slot.Position.Y, slot.Size.X, slot.Size.Y, "#2c2a3a");

            var icon = CreatePartIcon(model, part.Component, new Rect2(slot.End - PartIconSize - new Vector2(1, 2), PartIconSize));
            icon.Modulate = new Color(1, 1, 1, count > 0 ? 1 : 0.22f);
            _drawerContent.AddChild(icon);

            if (count > 0)
                AddText(_drawerContent, $"{count}", slot.Position + new Vector2(4, 24));
            else if (_showsUsed)
                AddText(_drawerContent, "-", slot.Position + new Vector2(slot.Size.X / 2 - 4, 24));
            else if (workshop.GetOrdered(part) > 0)
                AddTag(_drawerContent, "soon", slot.Position + new Vector2(slot.Size.X / 2 - 24, 28), "#2f6f9f");
            else if (workshop.GetInBoxes(part) > 0)
                AddTag(_drawerContent, "box", slot.Position + new Vector2(slot.Size.X / 2 - 20, 28), "#2f6f9f");
            else if (workshop.Notes.GetCount(part) > 0)
                AddTag(_drawerContent, "noted", slot.Position + new Vector2(slot.Size.X / 2 - 28, 28), "#a8842c");
            else
                AddText(_drawerContent, "none", slot.Position + new Vector2(slot.Size.X / 2 - 22, 24), "#ff9c84");

            if (!_showsUsed) // used parts can't be ordered
                AddNote(NoteRect(i), workshop.Notes.GetCount(part));
        }

        // In the middle, so a big pile has room too. From a thousand there is no room for the x.
        var pile = AddText(_drawerContent, workshop.ScrapParts < 1000 ? $"x{workshop.ScrapParts}" : $"{workshop.ScrapParts}", new Vector2(OldBoxRect.Position.X, 90));
        pile.Size = new Vector2(OldBoxRect.Size.X, 0);
        pile.HorizontalAlignment = HorizontalAlignment.Center;
    }

    /// <summary>A plus, or how many are written down already.</summary>
    private void AddNote(Rect2 place, int count)
    {
        var (x, y) = (place.Position.X, place.Position.Y);
        var note = new PixelCanvas();
        _drawerContent.AddChild(note);
        note.Rect(x + 2, y + 2, place.Size.X, place.Size.Y, new Color(0, 0, 0, 0.35f))
            .Rect(x, y, place.Size.X, place.Size.Y, "#e8cf6a")
            .Rect(x, y, place.Size.X, 4, "#cfae48")
            .Rect(place.End.X - 4, place.End.Y - 4, 4, 4, "#b8963a");
        if (count == 0)
            note.Rect(x + 10, y + 6, 2, 10, "#5a4420").Rect(x + 6, y + 10, 10, 2, "#5a4420");
        else
            AddText(_drawerContent, $"{count}", place.Position + new Vector2(count < 10 ? 7 : 3, 0), "#3a2a18");
    }

    // --- Tools in the hand ---

    /// <summary>There is no glue in a laptop, so there the tube isn't on the desk. For a console with a fan it's thermal paste.</summary>
    private bool IsUseful(Tool tool) => !(IsScrewed && tool == Tool.Adhesive) || Device.Model.HasPaste;

    private void SelectTool(Tool tool)
    {
        if (!IsUseful(tool))
        {
            ShowResult(new RepairResult(RepairOutcome.WrongTool, "No glue in this one. It only has screws."));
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
        _heldToolPicture = tool != Tool.Multimeter ? ToolPicture(spot) : null;
        RefreshHands();
        RefreshDevice(); // the shield is held in place with the screwdriver
    }

    private const string PastePath = "res://assets/sprites/tools/paste.png";
    private const string TinyScrewdriverPath = "res://assets/sprites/tools/tiny_screwdriver.png";

    private Texture2D? ToolPicture(ToolSpot spot)
    {
        var path = spot.Tool == Tool.Adhesive && Device.Model.HasPaste ? PastePath
            : spot.Tool == Tool.Screwdriver && IsWatch ? TinyScrewdriverPath : spot.SpritePath;
        if (!ResourceLoader.Exists(path))
            path = spot.SpritePath;
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private void PutDownTool()
    {
        _selectedTool = null;
        _heldToolPicture = null;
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
        _heldTool.Visible = _heldToolPicture is not null && _grabbed is null && _place == Place.Bench && !Session.IsClockPaused;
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

        var isWorking = _isHolding && _selectedTool is Tool.HeatGun or Tool.Screwdriver && !IsWatch;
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
            if (_isHolding)
                OnPointerMoved(before);
        }
        else if (@event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left })
        {
            Release();
            if (_place == Place.Station)
                ReleaseAtStation();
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

        if (UsedTabRect.HasPoint(_pointer) && Device.Model.Components.Any(c => _repair.GetUsedStock(c) > 0))
        {
            _showsUsed = !_showsUsed;
            Session.Sounds.Play("click");
            RefreshDrawer();
            return;
        }

        if (FindNote(_pointer) is { } noted)
        {
            WriteDown(noted);
            return;
        }

        var type = FindInDrawer(_pointer);
        if (type is not null)
        {
            if ((_showsUsed ? _repair.GetUsedStock(type.Value) : _repair.GetStock(type.Value)) > 0)
                Grab(type.Value, GrabbedFrom.Drawer);
            else if (!_showsUsed)
                NoteFromDrawer(type.Value);
            return;
        }

        if (_selectedTool == Tool.Brush || TryPressConsole() || TryPressWatch())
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
                Finish(_repair.LiftCover(), "lift");
            else if (_selectedTool != Tool.Screwdriver)
                Say("The cover needs its screws. Take the screwdriver ({tool_3}).");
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
        if (IsScrewed)
        {
            if (_selectedTool != Tool.Screwdriver)
                Say("There's no glue here, only screws. Take the screwdriver ({tool_3}).");
        }
        else if (_selectedTool is Tool.PryTool && !Device.Assembly.IsHeated)
            Say("The glue is too cold. Warm the edges first ({tool_1}).");
        else if (_selectedTool is null)
            Say(Device.Assembly.IsHeated ? "The glue is soft. Take the pick ({tool_2})." : "It's glued shut. Take the heat gun ({tool_1}).");
    }

    private void WriteDown(ComponentType type)
    {
        var part = PartKey.For(Device.Model, type);
        NotePart(part);
        RefreshAll();
        ShowResult(new RepairResult(RepairOutcome.Done, $"{part.DisplayName} is in your notes now ({Session.Workshop.Notes.GetCount(part)})."));
    }

    private void NoteFromDrawer(ComponentType type)
    {
        var part = PartKey.For(Device.Model, type);
        NotePart(part);
        RefreshAll();
        ShowResult(new RepairResult(RepairOutcome.NotPossible,
            $"No {type.Name()} in the drawer. It's in your notes now ({Session.Workshop.Notes.GetCount(part)})."));
    }

    private void OnPointerMoved(Vector2 before)
    {
        if (_draggedIcon is not null)
        {
            _draggedIcon.Position = _pointer - _grabOffset;
            WarnAboutCable();
            return;
        }

        if (_grabbed is null && MoveOnWatch(before))
            return;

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
        ReleaseConsole();
        ReleaseWatch();
        if (_grabbed is { } type && _draggedIcon is not null)
            Drop(type);
        LetGo();
    }

    /// <summary>Stops everything without doing anything with the part in the hand.</summary>
    private void LetGo()
    {
        _isHolding = false;
        StopConsoleGestures();
        StopWatchGestures();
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
        MoveLint(delta);
        _sparksLeft = Mathf.Max(0, _sparksLeft - delta);
        ProcessConsole(delta);
        _tv.QueueRedraw();
        ProcessWatch(delta);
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
        if (IsScrewed || Device.Assembly is { IsOpen: true } or { IsHeated: true })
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
            FinishWithTool(_repair.Heat(), "loosen");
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
            Session.Sounds.Play("loosen");
        }

        if (_isLoose.All(isLoose => isLoose))
            FinishWithTool(_repair.Open(), "pry");
    }

    private void GlueAlong(Vector2 before)
    {
        if (IsScrewed || Device.Assembly is not { IsOpen: true, IsShieldOn: true, IsGlued: false } || !_repair.HasEveryPart)
            return;

        for (var i = 0; i < HeatSpotCount; i++)
            _hasGlue[i] |= Geometry2D.GetClosestPointToSegment(HeatSpot(i), before, _pointer).DistanceTo(HeatSpot(i)) <= PryReach;

        PlayWhileWorking("squeeze", 0.36f);
        if (_hasGlue.All(hasGlue => hasGlue))
            FinishWithTool(_repair.Glue(), "glue");
    }

    private void TurnScrews(float delta)
    {
        if (IsWatch || (!HasScrewsLeft && !AreScrewsGoingIn)) // the ones in a watch are turned by going around them
            return;

        for (var i = 0; i < ScrewCount; i++)
        {
            if (_turned[i] >= 1 || ScrewSpot(i).DistanceTo(_pointer) > ScrewReach)
                continue;

            _turned[i] += delta / ScrewSeconds;
            PlayWhileWorking("screw", 0.4f);
            if (_turned[i] >= 1)
                Session.Sounds.Play("screw_done");
        }

        FinishScrews();
    }

    /// <summary>When all of them are turned, the cover or the shield is loose, or fastened.</summary>
    private void FinishScrews()
    {
        if (!_turned.Take(ScrewCount).All(turned => turned >= 1))
            return;

        System.Array.Clear(_turned);
        System.Array.Clear(_hasGlue);
        if (Device.Assembly.IsCoverOn)
            CloseDevice();
        else if (IsFittingShield)
            FinishWithTool(_repair.AttachShield(), "click");
        else
            FinishWithTool(IsScrewed ? _repair.RemoveCover() : _repair.RemoveShield(), "pick_up");
    }

    private void CloseDevice()
    {
        var result = _repair.Close();
        if (result.Outcome == RepairOutcome.Done)
            StartGestures();
        FinishWithTool(result, Device.IsWorking ? "right" : "snap");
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
        _meterDisplay.Text = result.Outcome == RepairOutcome.Done ? Diagnosis.Measure(_repair.Job, type) : "--";
    }

    private void Scrub(Vector2 before)
    {
        var (type, place) = BrushSpot;
        if (!place.Grow(26).HasPoint(_pointer))
            return;

        var isWiping = IsWipingPaste;
        var moved = before.DistanceTo(_pointer);
        _scrubbed += moved;
        if (IsDigging(out _))
            ThrowOutLint(moved, place);
        PlayWhileWorking("brush", 0.25f);
        if (_scrubbed < ScrubLength)
            return;

        _scrubbed = 0;
        _isHolding = false;
        if (isWiping)
        {
            Finish(_repair.WipePaste(), "right");
            return;
        }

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

            return IsWipingPaste ? (ComponentType.Fan, ChipRectOnBoard) : (DustyPart, DustyRect);
        }
    }

    /// <summary>A part that is known to be wet, and still needs the brush.</summary>
    private Component? FindGreenPart() => !IsCovered && !Device.Assembly.IsShieldOn
        ? Device.Components.FirstOrDefault(c => c is { IsTested: true, IsCorroded: true })
        : null;

    /// <param name="every">Seconds between the sounds, about as long as one of them.</param>
    private void PlayWhileWorking(string sound, float every)
    {
        if (_nextSound > 0)
            return;

        Session.Sounds.Play(sound);
        _nextSound = every;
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
        Session.Sounds.Play(type == ComponentType.Screen ? "lift" : "pick_up");
        RefreshDevice(); // without the part that is in the hand
    }

    private void Drop(ComponentType type)
    {
        // The hand holds a big screen far from its middle, so there it's the part itself that counts.
        var place = PartRect(type);
        var isBeside = IsBesideBody(type);
        var at = isBeside ? _draggedIcon!.Position + _draggedIcon.Size / 2 : _pointer;
        var isOverBody = BodyRect.Grow(12).HasPoint(at);
        var isInPlace = isBeside ? IsWithinCable(type, at) : isOverBody;
        LetGo();

        if (TryDropOnStation(type))
            return;

        switch (_grabbedFrom)
        {
            case GrabbedFrom.Drawer when isOverBody || (isBeside && place.Grow(20).HasPoint(at)):
                var hadScrap = Session.Workshop.ScrapParts;
                Finish(_repair.Fit(type, _showsUsed), "snap");
                if (Session.Workshop.ScrapParts > hadScrap)
                    ThrowAway(type);
                break;

            case GrabbedFrom.Mat when isInPlace || isOverBody:
                Finish(_repair.PutBack(type), "snap");
                break;

            case GrabbedFrom.Phone when type == CoverPart && isOverBody:
                if (IsScrewed)
                    Finish(_repair.PutCoverOn(), "snap");
                else
                    CloseDevice();
                break;

            case GrabbedFrom.Phone when !isInPlace:
                var result = _repair.TakeOut(type);
                Finish(result, type == ComponentType.Screen ? "lift" : "pick_up");
                if (result.Outcome == RepairOutcome.Damaged)
                    ThrowSparks();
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

    private ComponentType? FindInDrawer(Vector2 point) => FindPlace(point, DrawerSlot);

    private ComponentType? FindNote(Vector2 point) => _showsUsed ? null : FindPlace(point, NoteRect);

    private ComponentType? FindPlace(Vector2 point, System.Func<int, Rect2> placeOf)
    {
        for (var i = 0; i < Device.Model.Components.Count; i++)
        {
            if (placeOf(i).HasPoint(point))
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
        .OrderByDescending(p => p.Rect.HasPoint(point) && IsDrawnAt(p.Type, point - p.Rect.Position))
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

    private static Rect2 FromMat(Rect2 rect) => new(MatPoint(rect.Position.X, rect.Position.Y), rect.Size * PixelScale);

    /// <summary>The device itself, without the screen or the keyboard that lies next to it.</summary>
    private Rect2 BodyRect => IsPhone ? PhoneRect : FromMat(LayoutOf(Device.Model).Body);

    /// <summary>True for the parts that lie next to the open device, and not inside it.</summary>
    private bool IsBesideBody(ComponentType type) => (type == ComponentType.Screen && !IsWatch) || type == CoverPart;

    /// <summary>Where the part sits in the open device.</summary>
    private Rect2 PartRect(ComponentType type) =>
        !IsPhone ? FromMat(LayoutOf(Device.Model).Parts[type].Slot)
        : type != ComponentType.Screen && TryGetSprite(type, out var path) && (IsOwnPicture(path) || FullCanvasSprites.Contains(type))
            ? DrawnRect(path)
            : SlotRects[type];

    /// <summary>Where it lies on the mat when it has been taken out.</summary>
    private Rect2 RestingRect(ComponentType type)
    {
        // Big parts have nowhere else to go, so they lie a bit away from their place.
        var size = PartRect(type).Size;
        if (IsBesideBody(type))
            return new Rect2(PartRect(type).Position + LayoutOf(Device.Model).BesideOffset(type), size);

        if (!IsPhone)
        {
            var parking = LayoutOf(Device.Model).Parts[type].Parking!.Value;
            return new Rect2(MatPoint(parking.X, parking.Y), size);
        }

        var spot = ParkingSpots[type];
        if (type == ComponentType.Motherboard)
            spot.X = Mathf.Min(spot.X, BoardParkingEdge - size.X / PixelScale);
        return new Rect2(MatPoint(spot.X, spot.Y), size);
    }

    /// <summary>Where the brush is needed.</summary>
    private Rect2 DustyRect => !IsCovered ? Device.Assembly.IsInstalled(DustyPart) ? PartRect(DustyPart) : RestingRect(DustyPart)
        : IsPhone ? ClosedPortRect
        : FromMat(LayoutOf(Device.Model).Opening);

    /// <summary>The phone itself. Some models are smaller than the picture they are drawn on.</summary>
    private Rect2 ClosedBodyRect =>
        !IsPhone ? BodyRect
        : PhonePath(PhoneOutsidePath, "phone_outside") is var path && ResourceLoader.Exists(path) ? DrawnRect(path) : PhoneRect;

    private Vector2 HeatSpot(int index) => SpotOnEdge(index, HeatSpotCount);

    /// <summary>The glue is along every side, so the pick has to go all the way around too.</summary>
    private Vector2 PrySpot(int index) => SpotOnEdge(index, PrySpotCount);

    /// <summary>Evenly spread along the whole edge of the device, clockwise from the top left corner.</summary>
    private Vector2 SpotOnEdge(int index, int count)
    {
        var edge = ClosedBodyRect.Grow(-3);
        return PointOnEdge(edge, (edge.Size.X + edge.Size.Y) * 2 * index / count);
    }

    private Vector2 ScrewSpot(int index)
    {
        if (!IsPhone)
        {
            var area = FromMat(LayoutOf(Device.Model).Screwed).Grow(IsScrewed ? -11 : -12);
            return area.Position + area.Size * (ScrewCount == 6 ? new Vector2(index % 3 / 2f, index / 3) : new Vector2(index % 2, index / 2));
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
        _draggedIcon is not null && _grabbed == type && _grabbedFrom != GrabbedFrom.Drawer;

    // --- Drawing what the hands are doing ---

    private void DrawHands()
    {
        _drawOn = _hands;
        _hands.DrawSetTransform(-_hands.Position);
        var assembly = Device.Assembly;
        var pulse = 0.55f + 0.45f * Mathf.Sin(Time.GetTicksMsec() / 180f);

        if (_isWatchLifted)
        {
            // Its screws are with it, by the glass of water.
        }
        else if (AreScrewsGoingIn)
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

        if (_draggedIcon is null && FindNote(_pointer) is { } note)
            _hands.DrawRect(NoteRect(Device.Model.Components.ToList().IndexOf(note)).Grow(1), new Color("#fff6c8"), false, 2);

        DrawCables(pulse);
        DrawSparks();

        if (_draggedIcon is not null && _grabbed is { } inHand)
        {
            DrawFrame(PartRect(inHand), new Color("#7fd0ff", 0.4f + 0.6f * pulse));
            if (inHand == CoverPart && _grabbedFrom == GrabbedFrom.Phone)
                DrawFrame(BodyRect, new Color("#8fe08a", 0.4f + 0.6f * pulse));
        }

        DrawConsole(pulse);
        DrawWatchWork(pulse);
        DrawFlyingLint();
        if (IsDigging(out var hole))
            DrawTuft(hole);
        else if (_selectedTool == Tool.Brush && _isHolding && Device.GetComponent(BrushSpot.Type).IsCorroded)
            DrawGreen();
        if (_selectedTool == Tool.Multimeter && _draggedIcon is null)
            DrawProbe();
    }

    private void DrawGreen()
    {
        var left = 1 - _scrubbed / ScrubLength;
        var port = BrushSpot.Place;
        for (var i = 0; i < Mathf.CeilToInt(8 * left); i++)
            DrawPixels(port.Position + new Vector2(port.Size.X * (i + 0.5f) / 8, port.Size.Y * (0.3f + i * 5 % 7 * 0.1f)),
                CrustShapes[i % CrustShapes.Length], CrustColorOf);
    }

    private void DrawProbe()
    {
        if (HandsRect.HasPoint(_pointer))
            DrawProbeAt(_hands, _pointer, _measured);
    }

    private static void DrawProbeAt(CanvasItem on, Vector2 tip, float measured)
    {
        var away = new Vector2(0.55f, 0.84f);
        on.DrawLine(tip, tip + away * 16, new Color("#d8dce4"), 3);
        on.DrawLine(tip + away * 14, tip + away * 74, new Color("#3a1418"), 12);
        on.DrawLine(tip + away * 16, tip + away * 72, new Color("#c8404a"), 8);

        if (measured is <= 0 or >= 1)
            return;

        on.DrawRect(new Rect2(tip + new Vector2(-24, -24), new Vector2(48, 10)), new Color("#1a1622"));
        on.DrawRect(new Rect2(tip + new Vector2(-22, -22), new Vector2(44 * measured, 6)), new Color("#9fd08a"));
    }

    // --- Ticket and hints ---

    private string BuildHint()
    {
        var assembly = Device.Assembly;
        if (Device.IsWorking)
            return DescribeNextStop(_repair.Job) + (!CanPlay ? "" : IsTvConsole ? " Try it on the TV ({move_left})." : " Click its screen to try it.");

        if ((BuildConsoleHint() ?? BuildWatchHint()) is { } hint)
            return hint;

        return assembly.IsClosed ? HintWhenClosed() : HintAboutShieldAndGlue() ?? HintAboutParts();
    }

    /// <summary>How to get into it, or how to clean it from the outside.</summary>
    private string HintWhenClosed()
    {
        var assembly = Device.Assembly;
        if (_repair.Job.IsQuickFix)
            return _selectedTool == Tool.Brush
                ? $"Hold the button by the {(IsWatch ? "wheel" : Device.Model.IsHandheld ? "slot" : IsScrewed ? "vents" : "port")} and move back and forth to dig it out."
                : IsWatch ? "Crumbs below the wheel? Take the brush ({tool_6}). No need to open it."
                : Device.Model.IsHandheld ? "Crumbs in the slot? Take the brush ({tool_6}). No need to open it."
                : IsScrewed ? "Dust in the fan? Take the brush ({tool_6}). No need to open it."
                : "Lint in the port? Take the brush ({tool_6}). No need to open it.";

        if (IsScrewed)
            return _selectedTool == Tool.Screwdriver
                ? $"Hold it on each of the {ScrewsInWords} screws."
                : "No glue here. Take the screwdriver ({tool_3}) and open the cover.";

        if (!assembly.IsHeated)
            return _selectedTool == Tool.HeatGun
                ? "Hold the button and follow the edge until it is all orange."
                : "Take the heat gun ({tool_1}) to soften the glue.";

        return _selectedTool == Tool.PryTool
            ? "Hold the button and run the pick all the way around the edge."
            : "The glue is soft. Take the pick ({tool_2}).";
    }

    /// <summary>What to do with the shield, the glue and the screws, or null when they are out of the way.</summary>
    private string? HintAboutShieldAndGlue()
    {
        var assembly = Device.Assembly;
        if (assembly.IsCoverOn)
            return _selectedTool == Tool.Screwdriver
                ? $"Hold it on each of the {ScrewsInWords} screws."
                : "Now the screws. Take the screwdriver ({tool_3}).";

        if (assembly.IsGlued)
            return "Drag the screen onto it to close it, and see if it starts.";

        if (assembly.IsShieldOn && _repair.HasEveryPart && (assembly.IsShieldBack || _selectedTool == Tool.Adhesive))
            return _selectedTool == Tool.Adhesive
                ? "Hold the button and draw glue along the whole edge."
                : "The shield is on. Now the glue ({tool_5}), all around the edge.";

        if (IsFittingShield)
            return "Hold it on each of the four screws to fasten the shield.";

        if (assembly.IsShieldOn)
            return _selectedTool == Tool.Screwdriver
                ? "Hold it on each of the four screws."
                : "Take the screwdriver ({tool_3}). The shield has four screws.";

        return null;
    }

    private string HintAboutParts()
    {
        var assembly = Device.Assembly;
        if (FindGreenPart() is { } green)
            return $"The {green.Type.Name()} got wet. It isn't broken, only scrub off the green crust ({{tool_6}}).";

        var power = Device.Model.PowerPart;

        // The battery is often out only to be safe, so it's the last thing to talk about.
        var missing = Device.Components.Where(c => !assembly.IsInstalled(c.Type)).OrderBy(c => c.Type == power).FirstOrDefault();
        if (missing is not null)
            return HintAboutMissing(missing, power);

        if (Device.Components.FirstOrDefault(c => c is { IsUsed: true, IsMeasured: false }) is { } used)
            return $"The used {used.Type.Name()} could be dead. Ask the meter before you close it ({{tool_4}}).";

        if (Device.Components.Any(c => c.IsChanged))
            return IsScrewed ? $"Drag the {CoverName} back onto it. Then the screws."
                : "Every part is in. Screw the shield back on ({tool_3}).";

        if (Device.Components.FirstOrDefault(c => c is { IsTested: true, IsBroken: true } or { IsCracked: true }) is { } broken)
            return broken.Type == power || !assembly.IsConnected(power)
                ? broken.Type == ComponentType.Motherboard && HasStation && Device.Board is not { IsRuined: true } ? "Drag the board to the soldering station."
                : $"Drag the {broken.Type.Name()} out."
                : $"The {broken.Type.Name()} is bad. First the {power.Name()} out, then the {broken.Type.Name()}.";

        if (_hasCleanedContacts)
            return $"Shiny! Measure again, or {(IsScrewed ? $"drag the {CoverName} on" : "screw the shield back on ({tool_3})")}.";

        return !Device.Components.Any(c => c.IsMeasured || c.IsTested)
            ? _selectedTool == Tool.Multimeter
                ? "Hold the probe still on a part until the meter beeps."
                : "What's wrong with it? Take the meter ({tool_4}) and find out."
            : $"Compare with Dad's journal ({{journal}}). Too low? Drag it out, {power.Name()} first.";
    }

    private string HintAboutMissing(Component missing, ComponentType power)
    {
        if (!missing.IsReplaced && !missing.IsUsed && missing.Type == power)
            return Device.Components.Any(c => c.IsChanged)
                ? $"Now put the {power.Name()} back in."
                : $"The {power.Name()} is out, so it's safe. Swap it, or drag out the bad part.";

        if (missing.IsMended)
            return $"The {missing.Type.Name()} works again. Drag it back into its place.";

        if (missing is { Type: ComponentType.Motherboard, IsReplaced: false } && HasStation && Device.Board is not { IsRuined: true })
            return "Drag the board to the soldering station ({move_right}), or drag in a new one.";

        return missing.IsUsed ? $"Drag the used {missing.Type.Name()} back in."
            : missing.IsReplaced ? $"Drag the new {missing.Type.Name()} back in."
            : _repair.GetStock(missing.Type) > 0 ? $"Drag in a new {missing.Type.Name()}, or put the old one back."
            : $"No new {missing.Type.Name()}. Note it in the drawer, and put the old one back.";
    }
}
