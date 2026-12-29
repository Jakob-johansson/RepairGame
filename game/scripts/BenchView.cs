using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

public partial class BenchView : Node2D
{
    // --- Desk layout ---
    // The bench is laid out on a 960x540 pixel "desk", scaled up to the 1152x648 window.
    // Every sprite (desk, mat, phone, tools) uses the same scale, so all pixels match.

    private const float PixelScale = 1152f / 960f; // 1.2

    /// <summary>Converts desk pixels (0-960, 0-540) to screen coordinates.</summary>
    private static Vector2 Desk(float x, float y) => new Vector2(x, y) * PixelScale;

    private static Rect2 DeskRect(float x, float y, float width, float height) =>
        new(Desk(x, y), new Vector2(width, height) * PixelScale);

    private const string DeskPath = "res://assets/sprites/desk.png";
    private const string ClipboardPath = "res://assets/sprites/clipboard.png";

    // The part of the mat where the work is done. The mat itself covers most of the desk, and is painted on it.
    private static Vector2 MatOrigin => Desk(250, 118);
    private static Vector2 MatSize => new Vector2(470, 320) * PixelScale;

    /// <summary>Converts a point in mat pixels (0-470, 0-320) to screen coordinates.</summary>
    private static Vector2 MatPoint(float x, float y) => MatOrigin + new Vector2(x, y) * PixelScale;

    // The clipboard on the left. The ticket text is written inside PaperRect.
    private static Rect2 ClipboardRect => DeskRect(18, 60, 222, 340);
    private static Rect2 PaperRect => DeskRect(28, 80, 202, 312);

    private static readonly Color Ink = new("#3a2c22");

    // Customer portraits: assets/sprites/portraits/<name>.png, e.g. grandma_inga.png.
    private static Vector2 PortraitSize => Portraits.CloseFaceSize + new Vector2(4, 4);

    // Where the multimeter's display sits on the multimeter sprite (sprite pixels).
    private static readonly Rect2 MeterDisplayArea = new(10, 12, 80, 34);

    // Decorations: drawn if the file exists, never clickable. Positions in desk pixels.
    private static readonly (string Path, Vector2 Position)[] DeskProps =
    {
        ("res://assets/sprites/props/sticky_notes.png", new Vector2(250, 40)),
        ("res://assets/sprites/props/magnifier.png", new Vector2(430, 0)),
        ("res://assets/sprites/props/solder_wire.png", new Vector2(370, 40))
    };

    // --- Tools on the desk ---
    // Each tool lies on the desk (position in desk pixels). Until a sprite exists,
    // a coloured placeholder with the tool's number is shown.

    private sealed record ToolSpot(Tool Tool, string Name, Rect2 Area, Color Color, string SpritePath);

    // Tools are drawn small and shown ToolZoom times bigger than the mat and phone.
    // Set to 1 if they're redrawn at full size later.
    private const float ToolZoom = 1.5f;
    private const float ToolScale = PixelScale * ToolZoom;

    /// <summary>The multimeter has more details than the others, and is shown smaller so all tools fit next to each other.</summary>
    private static float ScaleOf(Tool tool) => tool == Tool.Multimeter ? PixelScale : ToolScale;

    // Positions are in desk pixels. Placeholder sizes are the sprite sizes before zoom.
    private static readonly ToolSpot[] Tools =
    {
        new(Tool.HeatGun, "Heat", new Rect2(790, 280, 96, 40), new Color("#8d3b2f"), "res://assets/sprites/tools/heat_gun.png"),
        new(Tool.PryTool, "Pry", new Rect2(728, 290, 32, 40), new Color("#7891aa"), "res://assets/sprites/tools/pry_pick.png"),
        new(Tool.Screwdriver, "Screw", new Rect2(735, 45, 24, 110), new Color("#c0392b"), "res://assets/sprites/tools/screwdriver.png"),
        new(Tool.Multimeter, "Meter", new Rect2(836, 350, 100, 160), new Color("#e8962e"), "res://assets/sprites/tools/multimeter.png"),
        new(Tool.Adhesive, "Glue", new Rect2(812, 60, 36, 70), new Color("#d9d4c5"), "res://assets/sprites/tools/glue.png"),
        new(Tool.Brush, "Brush", new Rect2(735, 225, 76, 22), new Color("#a0703c"), "res://assets/sprites/tools/brush.png")
    };

    // The places of the tools: the roll to the right, with the multimeter below it.
    private static readonly Dictionary<Tool, Vector2> PlacesInRoll = new()
    {
        [Tool.HeatGun] = new Vector2(918, 315),
        [Tool.PryTool] = new Vector2(1066, 192),
        [Tool.Screwdriver] = new Vector2(888, 64),
        [Tool.Multimeter] = new Vector2(1020, 422),
        [Tool.Adhesive] = new Vector2(1064, 62),
        [Tool.Brush] = new Vector2(938, 270)
    };

    private static Vector2 PlaceOf(ToolSpot spot) =>
        PlacesInRoll[spot.Tool];

    // --- Phone on the mat ---
    // All phone sprites are drawn on a 100x200 px canvas.

    // Where the phone lies on the mat, in mat pixels.
    private static Vector2 PhoneOrigin => MatPoint(136, 96);

    /// <summary>Converts a rectangle in phone sprite pixels (0-100, 0-200) to screen coordinates.</summary>
    private static Rect2 FromPixels(int x, int y, int width, int height) =>
        new(PhoneOrigin + new Vector2(x, y) * PixelScale, new Vector2(width, height) * PixelScale);

    private static Rect2 PhoneRect => FromPixels(0, 0, 100, 200);

    private const string PhoneFolder = "res://assets/sprites/phones/";
    private const string PhoneFramePath = "res://assets/sprites/phone_frame.png";
    private const string PhoneOutsidePath = "res://assets/sprites/phone_outside.png";
    private const string PortOutsidePath = "res://assets/sprites/charging_port_outside.png";
    private const string ShieldPath = "res://assets/sprites/shield.png";

    private static Rect2 CaseRect => PhoneRect;
    private static Rect2 ClosedScreenRect => PhoneRect;
    // Larger than the drawn slot (y 198-200) so it's easy to click.
    private static Rect2 ClosedPortRect => FromPixels(36, 188, 28, 12);
    private static Rect2 ShieldRect => FromPixels(7, 4, 86, 179);

    // The screen swings out to the right of the phone when it's opened.
    private static Rect2 OpenScreenRect => new(MatPoint(246, 96), new Vector2(100, 200) * PixelScale);

    private static readonly Dictionary<ComponentType, Rect2> SlotRects = new()
    {
        [ComponentType.Battery] = FromPixels(10, 59, 54, 110),
        [ComponentType.Motherboard] = FromPixels(51, 20, 42, 105),
        [ComponentType.Camera] = FromPixels(9, 12, 29, 31),
        [ComponentType.ChargingPort] = FromPixels(37, 180, 26, 20),
        [ComponentType.Screen] = OpenScreenRect
    };

    // Where a removed part is put down on the mat (top-left corner, in mat pixels).
    private static readonly Dictionary<ComponentType, Vector2> ParkingSpots = new()
    {
        [ComponentType.Battery] = new Vector2(61, 109),
        [ComponentType.Camera] = new Vector2(56, 227),
        [ComponentType.ChargingPort] = new Vector2(100, 234),
        [ComponentType.Motherboard] = new Vector2(393, 100)
    };

    private const float BoardParkingEdge = 436f;

    private static readonly Dictionary<ComponentType, Color> SlotColors = new()
    {
        [ComponentType.Battery] = new Color("#556270"),
        [ComponentType.Motherboard] = new Color("#2e7d32"),
        [ComponentType.Camera] = new Color("#37474f"),
        [ComponentType.ChargingPort] = new Color("#795548"),
        [ComponentType.Screen] = new Color("#1e293b")
    };

    private static readonly Dictionary<ComponentType, string> SlotSprites = new()
    {
        [ComponentType.Battery] = "res://assets/sprites/batteryv3.png",
        [ComponentType.Screen] = "res://assets/sprites/screen.png",
        [ComponentType.ChargingPort] = "res://assets/sprites/charging_port.png",
        [ComponentType.Motherboard] = "res://assets/sprites/motherboard.png",
        [ComponentType.Camera] = "res://assets/sprites/camera.png"
    };

    // Sprites drawn on the full 100x200 phone canvas. They are placed over the
    // whole phone, while the clickable area stays the part's own SlotRect.
    private static readonly HashSet<ComponentType> FullCanvasSprites = new()
    {
        ComponentType.ChargingPort,
        ComponentType.Motherboard,
        ComponentType.Camera
    };

    // Built once per sprite and reused.
    private static readonly Dictionary<string, Bitmap> HitMasks = new();
    private static readonly Dictionary<string, Rect2> UsedRects = new();

    private bool HasPhoneFrame => ResourceLoader.Exists(PhonePath(PhoneFramePath, "phone_frame"));

    private bool TryGetSprite(ComponentType type, [NotNullWhen(true)] out string? path)
    {
        if (!SlotSprites.TryGetValue(type, out path))
            return false;

        path = PhonePath(path, SpriteName(type));
        return ResourceLoader.Exists(path);
    }

    private static string SpriteName(ComponentType type) =>
        type == ComponentType.ChargingPort ? "charging_port" : type.ToString().ToLowerInvariant();

    /// <summary>The model's own picture, phones/&lt;model id&gt;/&lt;name&gt;.png, or the shared one if it has none.</summary>
    private string PhonePath(string sharedPath, string name) => PhonePath(Device.Model, sharedPath, name);

    private static string PhonePath(DeviceModel model, string sharedPath, string name)
    {
        var own = $"{PhoneFolder}{model.Id}/{name}.png";
        return ResourceLoader.Exists(own) ? own : sharedPath;
    }

    /// <summary>A model's own pictures all cover the whole phone, so each part can be in a different place on every model.</summary>
    private static bool IsOwnPicture(string path) => path.Contains("/phones/");

    /// <summary>Where the picture has something drawn, in screen coordinates.</summary>
    private static Rect2 DrawnRect(string path)
    {
        var used = GetUsedRect(path, Files.Load<Texture2D>(path));
        return new Rect2(PhoneOrigin + used.Position * PixelScale, used.Size * PixelScale);
    }

    private readonly List<PixelHitArea> _toolAreas = new();
    private readonly List<Control> _toolShadows = new();
    private Tool? _selectedTool;
    private GameHud? _hud;
    private JournalPanel _journalPanel = null!;
    private Node2D _deviceLayer = null!;
    private Label _ticketTitle = null!;
    private Label _ticketHeadLabel = null!;
    private RichTextLabel _ticketBody = null!;
    private TextureRect _portrait = null!;
    private ColorRect _portraitPlaceholder = null!;
    private Label _portraitInitial = null!;
    private Label _meterDisplay = null!;
    private Button _prevJobButton = null!;
    private Button _nextJobButton = null!;
    private Label _resultLabel = null!;
    private Label _hintLabel = null!;

    private static GameSession Session => GameSession.Instance;
    private Device Device => _repair.Job.Device;

    public override void _Ready()
    {
        var jobs = Session.Day.BenchJobs;
        _isBenchEmpty = jobs.Count == 0;
        if (_isBenchEmpty && !CanSolderOldBoards)
        {
            GoBack();
            return;
        }

        BuildDesk();
        BuildClipboard();

        _deviceLayer = new Node2D();
        AddChild(_deviceLayer);

        BuildTools();
        BuildLabels();
        BuildShelf();
        BuildStation();
        BuildHands();

        // They would lie on top of the tools. Whoever wants to read them again has the phone.
        Session.DismissNotices();

        _hud = new GameHud { IsAtBench = true };
        AddChild(_hud);

        BuildJournal();

        if (_isBenchEmpty)
        {
            OpenOnlyStation();
            return;
        }

        var selected = Session.SelectedBenchJob is { } previous && jobs.Contains(previous)
            ? previous
            : jobs.FirstOrDefault(j => j == Session.Day.QuickFixJob)
              ?? jobs.FirstOrDefault(j => !j.Device.IsWorking)
              ?? jobs[0];

        SelectJob(selected);

        if (Session.Dialogues.FindById("tutorial_hands", Session.SeenDialogues) is { } introduction)
        {
            var dialogueBox = new DialogueBox();
            _hud.AddChild(dialogueBox);
            dialogueBox.Open(introduction);
        }
    }

    public override void _Process(double delta)
    {
        // The hint is shown under the mat here, so the HUD's hint line stays empty.
        _hud?.Refresh("");
        if (_hud is null)
            return;

        _hintLabel.Text = Keys.Fill(BuildHint());
        ProcessHands((float)delta);
        ProcessStation((float)delta);
    }

    // The notes can be opened on top of the bench, and are shown on the ticket and the shelf.
    public override void _EnterTree() => Session.Notes.Closed += OnNotesClosed;
    public override void _ExitTree() => Session.Notes.Closed -= OnNotesClosed;

    private void OnNotesClosed()
    {
        if (_hud is not null)
            RefreshAll();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_hud is null || Session.IsTransitioning)
            return;

        if (@event.IsActionPressed("cancel"))
        {
            if (_place != Place.Bench)
                SlideTo(Place.Bench);
            else
                GoBack();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event.IsActionPressed("move_left") || @event.IsActionPressed("move_right"))
        {
            Walk(toTheLeft: @event.IsActionPressed("move_left"));
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event.IsActionPressed("journal"))
        {
            ToggleJournal();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_place != Place.Shelf && Keys.FindTool(@event) is { } number)
        {
            var tool = Tools[number].Tool;
            if (_place == Place.Station)
                SelectStationTool(tool);
            else
                SelectTool(tool);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>For the gamepad: the next tool on the desk that this device needs, and after the last one an empty hand.</summary>
    public void StepTool(int step)
    {
        if (_place == Place.Shelf || IsSliding || Session.IsTransitioning)
            return;

        var held = _place == Place.Station ? _stationTool : _selectedTool;
        var tools = _place == Place.Station ? [Tool.HeatGun, Tool.Multimeter] : Tools.Select(t => t.Tool).Where(IsUseful).ToList();
        var next = held is not null ? tools.IndexOf(held.Value) + step : step > 0 ? 0 : tools.Count - 1;
        if (next >= 0 && next < tools.Count)
        {
            if (_place == Place.Station)
                SelectStationTool(tools[next]);
            else
                SelectTool(tools[next]);
        }
        else
        {
            TryPutDownTool();
        }
    }

    /// <returns>False if there was nothing in the hand.</returns>
    public bool TryPutDownTool()
    {
        if (_place == Place.Station && _stationTool is { } station)
            SelectStationTool(station); // the same tool again puts it back
        else if (_place == Place.Bench && _selectedTool is { } tool)
            SelectTool(tool);
        else
            return false;
        return true;
    }

    /// <summary>The shelf and the TV are to the left of the bench, and the soldering station to the right.</summary>
    private void Walk(bool toTheLeft)
    {
        if (_place == Place.Shelf ? !toTheLeft : _place == Place.Station && toTheLeft)
            SlideTo(Place.Bench);
        else if (_place == Place.Bench && toTheLeft)
            SlideTo(Place.Shelf);
        else if (_place == Place.Bench && HasStation)
            SlideTo(Place.Station);
    }

    // --- Building the scene ---

    private void BuildDesk()
    {
        if (ResourceLoader.Exists(DeskPath))
        {
            // Fills the window at any size. It has the same big pixels as the rooms.
            var desk = CreatePixelSprite(DeskPath, Vector2.Zero);
            desk.Size = new Vector2(1152, 648);
            AddChild(desk);
        }
        else
            AddChild(UiFactory.CreateRect(Vector2.Zero, new Vector2(1152, 648), new Color("#7a5a3c")));

        foreach (var (path, position) in DeskProps)
        {
            if (ResourceLoader.Exists(path))
                AddChild(CreatePixelSprite(path, Desk(position.X, position.Y)));
        }

        _deskThings = new Node2D();
        AddChild(_deskThings);
        foreach (var (name, place) in new[]
                 {
                     ("bench/mug", new Vector2(872, 426)), ("bench/screw_tin", new Vector2(946, 460))
                 })
            ArtStyle.AddPicture(_deskThings, name, new Rect2(place, new Vector2(48, 48)));

        ArtStyle.AddPicture(this, "bench/tool_roll", new Rect2(870, 54, 276, 360));
    }

    /// <summary>A non-clickable sprite at its own pixel size, scaled like everything else.</summary>
    private static TextureRect CreatePixelSprite(string path, Vector2 position)
    {
        var texture = Files.Load<Texture2D>(path);
        return new TextureRect
        {
            Texture = texture,
            Position = position,
            Size = texture.GetSize() * PixelScale,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    private void BuildClipboard()
    {
        if (ResourceLoader.Exists(ClipboardPath))
        {
            AddChild(CreatePixelSprite(ClipboardPath, ClipboardRect.Position));
        }
        else
        {
            AddChild(UiFactory.CreateRect(ClipboardRect.Position, ClipboardRect.Size, new Color("#96693e")));
            AddChild(UiFactory.CreateRect(PaperRect.Position, PaperRect.Size, new Color("#f0e8d6")));
            AddChild(UiFactory.CreateRect(Desk(94, 52), Desk(70, 18), new Color("#aaaaaf")));
        }

        var content = new VBoxContainer
        {
            Position = PaperRect.Position + Desk(8, 8),
            CustomMinimumSize = new Vector2(PaperRect.Size.X - Desk(16, 0).X, 0)
        };
        content.AddThemeConstantOverride("separation", 8);
        AddChild(content);

        // Header: "TICKET 1/3" with buttons to flip between the devices in the shop.
        var header = UiFactory.CreateRow(4);
        content.AddChild(header);

        _ticketTitle = CreateInkLabel(14);
        _ticketTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(_ticketTitle);

        _prevJobButton = CreateSmallButton("<", () => CycleJob(-1));
        _nextJobButton = CreateSmallButton(">", () => CycleJob(1));
        header.AddChild(_prevJobButton);
        header.AddChild(_nextJobButton);

        // Portrait next to name, model and pickup time.
        var customerRow = UiFactory.CreateRow(8);
        content.AddChild(customerRow);

        var portraitFrame = new ColorRect
        {
            CustomMinimumSize = PortraitSize,
            Color = new Color("#7a6e5d"),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin
        };
        customerRow.AddChild(portraitFrame);

        _portraitPlaceholder = new ColorRect
        {
            Position = new Vector2(2, 2),
            Size = PortraitSize - new Vector2(4, 4),
            Color = new Color("#d8cbb5"),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        portraitFrame.AddChild(_portraitPlaceholder);

        _portraitInitial = CreateInkLabel(20);
        _portraitInitial.Size = _portraitPlaceholder.Size;
        _portraitInitial.HorizontalAlignment = HorizontalAlignment.Center;
        _portraitInitial.VerticalAlignment = VerticalAlignment.Center;
        _portraitPlaceholder.AddChild(_portraitInitial);

        _portrait = new TextureRect
        {
            Position = new Vector2(2, 2),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = Portraits.CloseFaceSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        portraitFrame.AddChild(_portrait);

        _ticketHeadLabel = CreateInkLabel(13);
        _ticketHeadLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _ticketHeadLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        customerRow.AddChild(_ticketHeadLabel);

        // Complaint, price and coloured part status.
        _ticketBody = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            CustomMinimumSize = new Vector2(content.CustomMinimumSize.X, 0),
            MetaUnderlined = true
        };
        _ticketBody.MetaClicked += OnNoteClicked;
        _ticketBody.AddThemeColorOverride("default_color", Ink);
        _ticketBody.AddThemeFontSizeOverride("normal_font_size", UiFactory.ToPixelFontSize(13));
        content.AddChild(_ticketBody);

        var backButton = new Button
        {
            FocusMode = Control.FocusModeEnum.None,
            Position = Desk(18, 410),
            CustomMinimumSize = new Vector2(128, 0)
        };
        Keys.Write(backButton, "Shop ({cancel})");
        backButton.Pressed += GoBack;
        AddChild(backButton);

        var shelfButton = new Button
        {
            FocusMode = Control.FocusModeEnum.None,
            Position = Desk(18, 410) + new Vector2(136, 0),
            CustomMinimumSize = new Vector2(ClipboardRect.Size.X - 136, 0)
        };
        Keys.Write(shelfButton, "< TV, shelf ({move_left})");
        shelfButton.Pressed += () => SlideTo(Place.Shelf);
        AddChild(shelfButton);
    }

    private static Label CreateInkLabel(int fontSize)
    {
        var label = UiFactory.CreateLabel(fontSize: fontSize);
        label.AddThemeColorOverride("font_color", Ink);
        return label;
    }

    private static Button CreateSmallButton(string text, System.Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(26, 0)
        };
        button.Pressed += onPressed;
        return button;
    }

    private void BuildTools()
    {
        for (var i = 0; i < Tools.Length; i++)
        {
            var spot = Tools[i];
            var tool = spot.Tool;
            var spritePath = spot.SpritePath;
            var hasSprite = ResourceLoader.Exists(spritePath);

            var position = PlaceOf(spot);
            var size = hasSprite
                ? Files.Load<Texture2D>(spritePath).GetSize() * ScaleOf(tool)
                : spot.Area.Size * ScaleOf(tool);

            // The shadow has the tool's own shape. Small while it lies on the desk, bigger when lifted.
            Control shadow = hasSprite
                ? new TextureRect
                {
                    Texture = Files.Load<Texture2D>(spritePath),
                    Position = position + Desk(1, 1),
                    Size = size,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.Scale,
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Modulate = new Color(0, 0, 0, 0.35f)
                }
                : UiFactory.CreateRect(position + Desk(1, 1), size, new Color(0, 0, 0, 0.35f));
            AddChild(shadow);

            var area = new PixelHitArea
            {
                Position = position,
                Size = size,
                Color = hasSprite ? Colors.Transparent : spot.Color,
                MouseFilter = Control.MouseFilterEnum.Stop,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand
            };
            Keys.Write(area, $"{{tool_{i + 1}}} {spot.Name}", "tooltip_text");
            area.GuiInput += @event =>
            {
                if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                    SelectTool(tool);
            };

            if (hasSprite)
            {
                area.AddChild(new TextureRect
                {
                    Texture = Files.Load<Texture2D>(spritePath),
                    Size = size,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.Scale,
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
                ApplyHitMask(area, spritePath, Vector2.Zero, ScaleOf(tool));
            }
            else
            {
                var label = UiFactory.CreateLabel($"{i + 1}", 13);
                label.Position = new Vector2(3, 1);
                label.MouseFilter = Control.MouseFilterEnum.Ignore;
                area.AddChild(label);
            }

            if (tool == Tool.Multimeter)
            {
                _meterDisplay = UiFactory.CreateLabel("--", 15);
                _meterDisplay.AddThemeColorOverride("font_color", new Color("#1d2b1f"));
                _meterDisplay.Position = MeterDisplayArea.Position * ScaleOf(tool);
                _meterDisplay.Size = MeterDisplayArea.Size * ScaleOf(tool);
                _meterDisplay.HorizontalAlignment = HorizontalAlignment.Center;
                _meterDisplay.VerticalAlignment = VerticalAlignment.Center;
                _meterDisplay.MouseFilter = Control.MouseFilterEnum.Ignore;

                // Placeholder screen until the multimeter is drawn.
                if (!hasSprite)
                {
                    var screen = UiFactory.CreateRect(_meterDisplay.Position, _meterDisplay.Size, new Color("#9fb38a"));
                    screen.MouseFilter = Control.MouseFilterEnum.Ignore;
                    area.AddChild(screen);
                }

                area.AddChild(_meterDisplay);
            }

            AddChild(area);
            _toolAreas.Add(area);
            _toolShadows.Add(shadow);
        }
    }

    private void BuildJournal()
    {
        var button = new Button
        {
            FocusMode = Control.FocusModeEnum.None,
            Position = new Vector2(1144, 8),
            GrowHorizontal = Control.GrowDirection.Begin
        };
        Keys.Write(button, "Journal ({journal})");
        button.Pressed += ToggleJournal;
        _hud!.AddChild(button);

        _journalPanel = new JournalPanel { IsAtBench = true };
        _hud.AddChild(_journalPanel);
    }

    private void ToggleJournal()
    {
        if (_journalPanel.Visible)
            _journalPanel.Close();
        else if (Session.IsClockPaused) // someone is talking
            return;
        else if (_selectedTool == Tool.Multimeter || HoldsProbe) // the numbers are what the player wants to compare with
            _journalPanel.OpenAt("Meter");
        else
            _journalPanel.Open();
    }

    private void BuildLabels()
    {
        // Long messages stop before the multimeter.
        var labelX = 30f;
        var below = MatOrigin.Y + MatSize.Y + 6;
        AddTextBox(this, new Vector2(labelX - 10, below + 1));
        below += 4;

        _resultLabel = UiFactory.CreateLabel(fontSize: 15);
        _resultLabel.Position = new Vector2(labelX, below);
        AddChild(_resultLabel);

        _hintLabel = UiFactory.CreateLabel(fontSize: 14);
        _hintLabel.Position = new Vector2(labelX, below + 24);
        _hintLabel.Modulate = new Color("#f0dcc0");
        AddChild(_hintLabel);
    }

    /// <summary>The dark box behind what happened and what to do next.</summary>
    private static void AddTextBox(Node parent, Vector2 position)
    {
        var note = new Panel { Position = position, Size = new Vector2(934, 58), MouseFilter = Control.MouseFilterEnum.Ignore };
        var box = new StyleBoxFlat { BgColor = new Color("#23283fe6"), BorderColor = new Color("#a8743f") };
        box.SetBorderWidthAll(2);
        box.SetCornerRadiusAll(4);
        note.AddThemeStyleboxOverride("panel", box);
        parent.AddChild(note);
    }

    // --- Choosing a device and tools ---

    private bool _isBenchEmpty;

    /// <summary>Old boards can be mended when there's nothing else to do.</summary>
    public static bool CanSolderOldBoards => HasStation && Session.Workshop.OldBoards.Count > 0;

    /// <summary>
    /// With nothing on the bench only the station is open, and the way back goes to the shop.
    /// The rest of the view needs a device, so it gets one that nobody can see.
    /// </summary>
    private void OpenOnlyStation()
    {
        var job = new RepairJob("", "", Device.CreateWorking(DeviceCatalog.PomeloX), 0);
        _repair = new HandsOnRepair(job, Session.Workshop, new System.Random());
        RefreshAll();
        TryOpenStation();
        _place = Place.Station;
        SetSlide(-ScreenWidth);
    }

    private void SelectJob(RepairJob job)
    {
        Session.SelectedBenchJob = job;
        _repair = Session.Day.OpenBench(job);
        LetGo();
        StartGestures();

        ShowResult(new RepairResult(RepairOutcome.Done,
            IsOwnPhone(job)
                ? $"Your own {job.Device.Model.Name}. Find out what's wrong with the meter ({{tool_4}})."
                : IsOrder(job) ? $"A {job.Device.Model.Name} from the big order. Take them one at a time."
                : TownJobOf(job) is not null ? $"{job.CustomerName}'s {job.Device.Model.Name}, from out in town. Pick up a tool and use it."
                : $"{job.CustomerName}'s {job.Device.Model.Name}. Pick up a tool and use it."));

        if (_meterDisplay is not null)
            _meterDisplay.Text = "--";
        RefreshAll();
    }

    private void CycleJob(int step)
    {
        var jobs = Session.Day.BenchJobs.ToList();
        if (jobs.Count < 2)
            return;

        var index = jobs.IndexOf(_repair.Job);
        SelectJob(jobs[(index + step + jobs.Count) % jobs.Count]);
    }

    private void ShowResult(RepairResult result)
    {
        _resultLabel.Text = _stationResult.Text = Keys.Fill(result.Message);
        _resultLabel.Modulate = _stationResult.Modulate = result.Outcome switch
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
        RefreshShelf();
        RefreshHands();
        RefreshStation();
    }

    private void RefreshDevice()
    {
        foreach (var child in _deviceLayer.GetChildren())
            child.QueueFree();

        // Above all the parts, no matter in which order they are drawn.
        _badges = new Node2D { ZIndex = 1 };
        _deviceLayer.AddChild(_badges);
        _tagsOnParts.Clear();

        if (Device.Model.Category == DeviceCategory.Phone)
            DrawPhone();
        else
            DrawBigDevice();
        DrawTrace();
    }

    private void DrawPhone()
    {
        var assembly = Device.Assembly;

        var caseArea = AddPiece(CaseRect, new Color("#2b2f3a"), "");

        var caseSprite = assembly.IsOpen
            ? PhonePath(PhoneFramePath, "phone_frame")
            : PhonePath(PhoneOutsidePath, "phone_outside");
        if (ResourceLoader.Exists(caseSprite))
            AddSprite(caseArea, caseSprite);

        DrawParkedParts();

        if (assembly.IsClosed)
        {
            DrawClosedPhone();
            return;
        }

        foreach (var type in Device.Model.Components)
        {
            if (!IsInHand(type) && SlotRects.TryGetValue(type, out var rect))
                AddComponentSlot(type, rect);
        }

        if (assembly.IsShieldOn || IsFittingShield)
        {
            var shieldPath = PhonePath(ShieldPath, "shield");
            var hasShieldSprite = ResourceLoader.Exists(shieldPath);
            var shield = AddPiece(IsOwnPicture(shieldPath) ? DrawnRect(shieldPath) : ShieldRect, new Color("#9aa4ad"),
                hasShieldSprite ? "" : "Shield\n(screwed on)");

            if (hasShieldSprite)
                AddSprite(shield, shieldPath, fullCanvas: true);
        }
    }

    /// <summary>Removed parts lie on their own spot on the mat until a part is put back.</summary>
    private void DrawParkedParts()
    {
        foreach (var type in Device.Model.Components)
        {
            if (Device.Assembly.IsInstalled(type)
                || IsInHand(type)
                || !ParkingSpots.TryGetValue(type, out var spot)
                || !TryGetSprite(type, out var path))
                continue;

            var isBroken = MarkOf(Device.GetComponent(type)) == PartMark.Broken;

            var texture = Files.Load<Texture2D>(path);
            var used = GetUsedRect(path, texture);

            // Boards are wider on some models. Their right edge is what has to fit on the mat.
            if (type == ComponentType.Motherboard)
                spot.X = Mathf.Min(spot.X, BoardParkingEdge - used.Size.X);

            _deviceLayer.AddChild(new TextureRect
            {
                // Only the drawn part of the 100x200 canvas, not the empty space around it.
                Texture = new AtlasTexture { Atlas = texture, Region = used },
                Position = MatPoint(spot.X, spot.Y),
                Size = used.Size * PixelScale,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Modulate = isBroken ? BrokenTint : Colors.White
            });
            AddMark(Device.GetComponent(type), MatPoint(spot.X, spot.Y) + MarkOffset, isOut: true);
        }
    }

    // Broken parts look a little burnt, also from a distance.
    private static readonly Color BrokenTint = new(1f, 0.62f, 0.58f);
    private static readonly Vector2 MarkOffset = new(-4, -8);

    private static Rect2 GetUsedRect(string path, Texture2D texture)
    {
        if (!UsedRects.TryGetValue(path, out var used))
        {
            var rect = texture.GetImage().GetUsedRect();
            used = new Rect2(rect.Position, rect.Size);
            UsedRects[path] = used;
        }

        return used;
    }

    private void DrawClosedPhone()
    {
        var assembly = Device.Assembly;
        var hasScreenSprite = TryGetSprite(ComponentType.Screen, out var screenPath);

        var screenText = hasScreenSprite ? ""
            : assembly.IsHeated ? "Screen (adhesive warm)" : "Screen";

        var screenArea = AddPiece(ClosedScreenRect, new Color("#111827"), screenText);
        if (hasScreenSprite)
            AddSprite(screenArea, screenPath!);

        AddCracks(screenArea);

        if (assembly.IsHeated)
        {
            screenArea.Modulate = new Color(1f, 0.8f, 0.65f); // warm orange glow
        }

        if (!Device.Model.Components.Contains(ComponentType.ChargingPort))
            return;

        // The inside sprite (charging_port.png) must never show through the case.
        // Until an outside sprite exists, show a placeholder.
        var portPath = PhonePath(PortOutsidePath, "charging_port_outside");
        var hasOutsideSprite = ResourceLoader.Exists(portPath);
        var port = AddPiece(ClosedPortRect, SlotColors[ComponentType.ChargingPort],
            hasOutsideSprite ? "" : "Port");

        if (hasOutsideSprite)
            AddSprite(port, portPath, fullCanvas: true);

    }

    private void AddComponentSlot(ComponentType type, Rect2 rect)
    {
        var assembly = Device.Assembly;
        var component = Device.GetComponent(type);
        var installed = assembly.IsInstalled(type);
        var connected = assembly.IsConnected(type);

        var status = !installed ? "(empty)"
            : !connected ? "(unplugged)"
            : "";

        if (installed && component.IsReplaced)
            status = $"{status} NEW".Trim();

        // Drawn parts explain themselves; their status is shown on hover instead.
        var label = SlotSprites.ContainsKey(type) ? "" : $"{type}\n{status}".Trim();

        var color = installed ? SlotColors[type]
            : HasPhoneFrame ? Colors.Transparent
            : new Color("#1f2937");

        var hasSprite = TryGetSprite(type, out var spritePath);
        var isOwnPicture = hasSprite && type != ComponentType.Screen && IsOwnPicture(spritePath!);
        if (isOwnPicture)
            rect = DrawnRect(spritePath!);

        // The old screen lies beside its place so it can be dragged back.
        var isResting = type == ComponentType.Screen && !installed;
        if (isResting)
            rect = RestingRect(type);

        var slot = AddPiece(rect, color, label);

        if (hasSprite)
        {
            var fullCanvas = isOwnPicture || FullCanvasSprites.Contains(type);

            if (installed || isResting)
                AddSprite(slot, spritePath!, fullCanvas);
        }

        if (type == ComponentType.Screen && (installed || isResting))
            AddCracks(slot);

        if (installed && !connected)
            slot.Modulate = new Color(1, 1, 1, 0.6f);

        if (!assembly.IsShieldOn)
        {
            if (installed || type == ComponentType.Screen)
            {
                // A small phone has a small screen, in the middle of the place for it.
                var corner = type == ComponentType.Screen && hasSprite
                    ? GetUsedRect(spritePath!, Files.Load<Texture2D>(spritePath!)).Position * PixelScale : Vector2.Zero;
                AddMark(component, rect.Position + corner + MarkOffset, isOut: !installed);
            }
        }
    }

    /// <summary>Cracks in the glass of a screen that has been dropped. The glass is smaller than the picture of the screen.</summary>
    private void AddCracks(Control screen)
    {
        if (!Device.Model.Components.Contains(ComponentType.Screen) || !Device.GetComponent(ComponentType.Screen).IsCracked)
            return;

        screen.AddChild(ScreenCracks.On(screen, Device.Model.Category switch
        {
            DeviceCategory.Phone => new Rect2(0.1f, 0.11f, 0.8f, 0.76f),
            DeviceCategory.Console => new Rect2(0.27f, 0.143f, 0.46f, 0.66f),
            DeviceCategory.Watch => new Rect2(0.2f, 0.2f, 0.6f, 0.6f),
            _ => new Rect2(0.06f, 0.07f, 0.88f, 0.86f)
        }));
    }

    /// <summary>Puts a sprite behind the slot's label. A full-canvas sprite covers the whole phone, otherwise it is scaled to fit the slot.</summary>
    private static void AddSprite(ColorRect slot, string path, bool fullCanvas = false)
    {
        slot.Color = Colors.Transparent;

        var area = fullCanvas
            ? new Rect2(PhoneRect.Position - slot.Position, PhoneRect.Size)
            : new Rect2(Vector2.Zero, slot.Size);

        var sprite = new TextureRect
        {
            Texture = Files.Load<Texture2D>(path),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = area.Position,
            Size = area.Size
        };

        slot.AddChild(sprite);
        slot.MoveChild(sprite, 0);
    }

    /// <summary>Makes an area react only to clicks on visible pixels. maskOffset is where the sprite's top-left sits.</summary>
    private static void ApplyHitMask(PixelHitArea area, string path, Vector2 maskOffset, float scale = PixelScale)
    {
        area.HitMask = GetHitMask(path);
        area.MaskOffset = maskOffset;
        area.MaskScale = scale;
    }

    private static Bitmap GetHitMask(string path)
    {
        if (!HitMasks.TryGetValue(path, out var mask))
        {
            mask = new Bitmap();
            mask.CreateFromImageAlpha(Files.Load<Texture2D>(path).GetImage());
            HitMasks[path] = mask;
        }

        return mask;
    }

    private ColorRect AddPiece(Rect2 rect, Color color, string text)
    {
        var area = UiFactory.CreateRect(rect.Position, rect.Size, color);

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
        if (_isBenchEmpty)
            return;

        var job = _repair.Job;
        var jobs = Session.Day.BenchJobs.ToList();

        _ticketTitle.Text = $"TICKET {jobs.IndexOf(job) + 1}/{jobs.Count}";
        _prevJobButton.Disabled = jobs.Count < 2;
        _nextJobButton.Disabled = jobs.Count < 2;

        _ticketHeadLabel.Text = $"{job.CustomerName}\n{Device.Model.Name}\n{DescribeTiming(job)}";
        RefreshPortrait(job.CustomerName);

        var statusLines = Device.Components.Select(c =>
        {
            var (text, color) = c is { IsMeasured: true, IsTested: false }
                ? (Diagnosis.Measure(job, c.Type), "#3a2c22")
                : GetStatus(c);
            return $"{UiFactory.ShortName(c.Type)}: [color={color}]{text}[/color] {DescribeStock(c)}";
        });

        // What the customer said gets the lines that the parts leave over. The whole text is shown when the mouse is held over the ticket.
        var price = IsOwnPhone(job) ? $"Sells for {job.Price} kr" : IsForgotten(job) ? "On the house" : $"Pays {job.Price} kr";
        var more = job.HasSecondComplaint ? " +1 more" : "";
        var otherLines = Device.Components.Count + 1 + CountTicketLines(price);
        // Translated before it's cut, because half a sentence can't be looked up.
        var words = Language.Of(job.ShortComplaint);
        var complaint = $"\"{words}\"{more}";
        for (var letters = words.Length; letters > 20 && CountTicketLines(complaint) + otherLines > MostTicketLines; letters -= 4)
            complaint = $"\"{Shorten(words, letters)}\"{more}";

        // Many lines are closer together.
        _ticketBody.TooltipText = job.Complaint;
        _ticketBody.AddThemeConstantOverride("line_separation", CountTicketLines(complaint) + otherLines > UsualTicketLines ? -4 : 0);
        _ticketBody.Text = $"{complaint}\n{price}\n"
            + (Device.IsWorking ? "[color=#4a7c44]DONE[/color]\n" : "[color=#6e6559]Part: status (stock)[/color]\n")
            + string.Join("\n", statusLines);
    }

    private const int UsualTicketLines = 9;
    private const int MostTicketLines = 11;

    /// <summary>How many lines a text needs on the ticket, in the language that is shown.</summary>
    private int CountTicketLines(string text)
    {
        var font = _ticketBody.GetThemeFont("normal_font");
        var size = _ticketBody.GetThemeFontSize("normal_font_size");
        var height = font.GetMultilineStringSize(Language.Of(text), HorizontalAlignment.Left, _ticketBody.CustomMinimumSize.X, size).Y;
        return Mathf.Max(1, Mathf.RoundToInt(height / font.GetHeight(size)));
    }

    /// <summary>Stops after a whole word. The rest is shown when the mouse is held over the ticket.</summary>
    private static string Shorten(string text, int length) =>
        text.Length <= length ? text : text[..text.LastIndexOf(' ', length)].TrimEnd('.', ',') + "...";

    /// <summary>How many there are on the shelf, and how many more are ordered. When a broken part is missing, one click writes it down.</summary>
    private string DescribeStock(Component component)
    {
        var part = PartKey.For(Device.Model, component.Type);

        var stock = _repair.GetStock(component.Type);
        var ordered = Session.Workshop.GetOrdered(part);
        var onItsWay = ordered > 0 ? "ordered" : Session.Workshop.GetInBoxes(part) > 0 ? "in a box" : "";

        // The player decides if a measured part is bad, so any of them can be written down.
        var canNote = component is { IsMeasured: true, IsTested: false } && stock == 0 && onItsWay == "" && Session.Workshop.Notes.GetCount(part) == 0;

        return canNote || Session.Day.PartsToNote.ContainsKey(part) && stock == 0 ? $"[color=#2f6f9f][url={component.Type}]+note[/url][/color]"
            : stock > 0 ? $"[color=#6e6559]({stock}{(ordered > 0 ? $"+{ordered}" : "")})[/color]"
            : onItsWay != "" ? $"[color=#2f6f9f]{onItsWay}[/color]"
            : Session.Workshop.Notes.GetCount(part) > 0 ? "[color=#6e6559]noted[/color]"
            : "[color=#6e6559](0)[/color]";
    }

    private void OnNoteClicked(Variant type)
    {
        var part = PartKey.For(Device.Model, System.Enum.Parse<ComponentType>(type.AsString()));
        NotePart(part);
        ShowResult(new RepairResult(RepairOutcome.Done, $"{part.DisplayName} is in your notes. Order it at any computer."));
        RefreshAll();
    }

    private void RefreshPortrait(string customerName)
    {
        _portrait.Texture = Portraits.FindFace(customerName, isClose: true);
        _portraitPlaceholder.Visible = _portrait.Texture is null;
        _portraitInitial.Text = customerName.Length > 0 ? customerName[..1] : "?";
    }

    private static string DescribeTiming(RepairJob job)
    {
        if (job == Session.Day.QuickFixJob)
            return "Waiting now";

        if (IsOwnPhone(job))
            return "No hurry";

        if (IsForgotten(job))
            return "Has waited for years";

        if (IsOrder(job))
            return $"By {Calendar.Describe(Session.Workshop.ActiveOrder!.DueDay, Session.DayNumber)}";

        if (TownJobOf(job) is { } townJob)
            return $"By {Calendar.Describe(townJob.DueDay, Session.DayNumber)}";

        var droppedOff = Session.Workshop.RepairShelf.First(d => d.Job == job);
        var time = GameTime.Format(droppedOff.PickupMinute);

        return $"{Calendar.Describe(droppedOff.PickupDay, Session.DayNumber)} {time}";
    }

    private static (string Text, string Color) GetStatus(Component component) =>
        component.IsReplaced && !component.IsBroken ? ("New", "#2f6f9f") :
        component.IsMended ? ("Fixed", "#4a7c44") :
        !component.IsTested ? (component.IsUsed ? "Used?" : "?", "#6e6559") :
        component.IsBroken ? ("Bad", "#b8453a") :
        component.IsCorroded ? ("Brush", "#2f7f70") : ("OK", "#4a7c44");

    private static bool IsOwnPhone(RepairJob job) => Session.Workshop.OwnPhones.Any(p => p.Job == job);

    /// <summary>The one from the box in the storage room.</summary>
    private static bool IsForgotten(RepairJob job) => Session.Workshop.ForgottenJob == job;

    /// <summary>One of the devices in the big order from the notice board.</summary>
    private static bool IsOrder(RepairJob job) => Session.Workshop.ActiveOrder is { } active && active.Jobs.Contains(job);

    /// <summary>Something the player has brought home from town, or null.</summary>
    private static TownJob? TownJobOf(RepairJob job) => Session.Workshop.TownJobs.FirstOrDefault(j => j.Job == job);

    private static string DescribeNextStop(RepairJob job) =>
        job.IsQuickFix && !IsOwnPhone(job) ? "Done! The customer is waiting at the counter."
        : IsOrder(job) ? Session.Workshop.ActiveOrder!.IsDone ? "That was the last one! Hand them over at the notice board in town."
            : $"Done! {Session.Workshop.ActiveOrder.DoneCount} of {Session.Workshop.ActiveOrder.Jobs.Count} in the order work now."
        : Session.Workshop.OwnPhones.Any(p => p.Job == job && p.MemoryId is not null) ? "It starts! And somebody has left something on it. Look at it at the shelf in the shop."
        : IsOwnPhone(job) ? "Done! Put it up for sale at the shelf in the shop."
        : TownJobOf(job) is { } townJob ? $"Done! Give it back to {job.CustomerName} in town. {townJob.WhereIs(Session.DayNumber).Describe()}."
        : IsForgotten(job) ? $"Done! {ForgottenBox.DescribeOwner(job.CustomerName, Session.Day)}"
        : "Done! It's ready for pickup.";
}
