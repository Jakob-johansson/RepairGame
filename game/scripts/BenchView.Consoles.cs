using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

/// <summary>
/// Repair by hand, only for consoles: thermal paste below the fan, a stick that has to find its middle, a disc that got stuck,
/// and a small game on the screen for whoever gets it to work. All positions are in mat pixels.
/// </summary>
public partial class BenchView
{
    private static readonly Rect2 HandheldBody = new(20, 84, 200, 112);
    private static readonly Rect2 HandheldFront = new(236, 84, 200, 112);
    private static readonly Rect2 HandheldSlot = new(92, 188, 56, 8);

    /// <summary>The part of the front that is glass.</summary>
    private static readonly Rect2 HandheldGlass = new(74, 100, 92, 74);

    private static readonly Rect2 TvConsoleBody = new(24, 56, 212, 140);
    private static readonly Rect2 DiscSlot = new(64, 174, 92, 10);
    private static readonly Rect2 TestTv = new(262, 46, 192, 160);
    private static readonly Rect2 TestTvGlass = new(282, 84, 116, 92);
    private static readonly Rect2 TestPad = new(300, 236, 88, 52);

    private static readonly Dictionary<ComponentType, BigPart> HandheldParts = new()
    {
        [ComponentType.Stick] = new(new Rect2(28, 106, 36, 36), new Vector2(190, 224)),
        [ComponentType.Motherboard] = new(new Rect2(72, 94, 86, 62), new Vector2(90, 214)),
        [ComponentType.Battery] = new(new Rect2(166, 96, 44, 72), new Vector2(30, 214)),
        [ComponentType.CartridgeSlot] = new(new Rect2(92, 166, 56, 28), new Vector2(246, 228)),
        [ComponentType.Screen] = new(HandheldFront)
    };

    // The fan comes after the board, because it sits on top of it.
    private static readonly Dictionary<ComponentType, BigPart> TvConsoleParts = new()
    {
        [ComponentType.PowerSupply] = new(new Rect2(34, 70, 60, 92), new Vector2(24, 214)),
        [ComponentType.Motherboard] = new(new Rect2(102, 70, 122, 92), new Vector2(96, 214)),
        [ComponentType.Fan] = new(new Rect2(132, 86, 62, 62), new Vector2(234, 228)),
        [ComponentType.DiscDrive] = new(new Rect2(250, 56, 212, 140))
    };

    private static readonly BigLayout HandheldLayout = new("handheld", HandheldBody, HandheldSlot, HandheldBody, HandheldParts, new Vector2(14, 8));
    private static readonly BigLayout TvConsoleLayout = new("console", TvConsoleBody, new Rect2(220, 80, 16, 56),
        new Rect2(24, 56, 212, 112), TvConsoleParts, new Vector2(4, 10));

    // --- How it feels ---

    /// <summary>How long it takes to squeeze out a blob that covers everything.</summary>
    private const float SqueezeSeconds = 1.7f;

    private const float StickReach = 24f;
    private const float CentreSeconds = 1.3f;

    /// <summary>How fast the disc can come out, in pixels a second. Whoever pulls faster loses the grip.</summary>
    private const float DiscSpeed = 62f;
    private const float DiscGrip = 46f;
    private const float DiscPeek = 8f;
    private const float DiscSize = 76 * PixelScale;

    private readonly Texture2D? _discPicture = ArtStyle.Find("devices/disc");

    private bool _isSqueezing;
    private float _squeezed;
    private bool _isHoldingStick;
    private Vector2 _stickPull;
    private float _centredFor;
    private float _triedFor;
    private bool _isPullingDisc;
    private float _discOut;
    private bool _isDiscOnMat;
    private TextureRect? _stickCap;

    private bool IsTvConsole => Device.Model.HasPaste;

    /// <summary>The chip that the fan sits on, on the board in its place.</summary>
    private Rect2 ChipRectOnBoard => FromMat(new Rect2(TvConsoleParts[ComponentType.Motherboard].Slot.Position + new Vector2(48, 34), new Vector2(26, 26)));

    private bool IsChipBare => IsTvConsole && !IsCovered && !Device.Assembly.IsInstalled(ComponentType.Fan)
        && Device.Assembly.IsInstalled(ComponentType.Motherboard) && !IsInHand(ComponentType.Motherboard);

    private bool IsWipingPaste => IsChipBare && Device.Assembly.Paste == PasteState.Old && ChipRectOnBoard.Grow(26).HasPoint(_pointer);

    /// <summary>Screwed together, and with everything in it that is needed to start at all.</summary>
    private bool IsOn => Device.Model.Category == DeviceCategory.Console && Device.Assembly.IsClosed
        && !Device.GetComponent(Device.Model.PowerPart).IsFaulty && !Device.GetComponent(ComponentType.Motherboard).IsFaulty;

    private bool HasStuckDisc => Device.Components.Any(c => c.Need == FaultType.StuckDisc);

    // --- Closed ---

    private void DrawClosedHandheld()
    {
        AddCracks(AddArt(HandheldBody, "handheld_screen", DrawScreen));
        AddArt(HandheldSlot, "handheld_slot_outside", (c, w, h) => c.Inset(0, 0, w, h, "#1c1f26"));

        // A small shadow stays in the hole when the stick is pushed to one side.
        var cap = AddArt(HandheldParts[ComponentType.Stick].Slot, "handheld_cap", PartArt(ComponentType.Stick));
        _stickCap = cap.GetChildOrNull<TextureRect>(0);
    }

    private void DrawClosedTvConsole()
    {
        AddArt(TestTv, "test_tv", DrawScreen);
        AddArt(TestPad, "test_pad", (c, w, h) => c.Box(0, 0, w, h, "#a85a50"));
        AddArt(TvConsoleBody, "console_closed", (c, w, h) => c.Box(0, 0, w, h, "#8c4a44").Inset(40, h - 22, 92, 10, "#1c1f26"));
        AddArt(TvConsoleLayout.Opening, "console_vents", (c, w, h) =>
        {
            for (var y = 0; y < h - 4; y += 8)
                c.Rect(4, y, w - 8, 4, "#1e1a32");
        });
    }

    /// <summary>In an open console the disc can be seen in the drive, below the lid.</summary>
    private void AddDiscTo(Control lid)
    {
        if (_discPicture is null)
            return;

        var disc = ArtStyle.CreatePicture(_discPicture, new Vector2(68, 30) * PixelScale);
        disc.Scale = Vector2.One * DiscSize / (_discPicture.GetWidth() * PixelCanvas.Pixel);
        lid.AddChild(disc);
    }

    private void ShowStuckDisc(ComponentType type, Control area)
    {
        if (type == ComponentType.DiscDrive && HasStuckDisc)
            AddDiscTo(area);
    }

    // --- The mouse ---

    /// <summary>True when the click belonged to something that only consoles have.</summary>
    private bool TryPressConsole()
    {
        if (Device.Model.Category != DeviceCategory.Console)
            return false;

        if (CanPlay && _selectedTool is null && ScreenRect.HasPoint(_pointer))
        {
            StartPlaying();
            return true;
        }

        if (Device.Assembly.IsClosed)
            return Device.Model.IsHandheld ? TryPressStick() : TryPressDisc();

        return IsTvConsole && _selectedTool == Tool.Adhesive && PressPaste();
    }

    private bool TryPressStick()
    {
        if (!FromMat(HandheldParts[ComponentType.Stick].Slot).HasPoint(_pointer) || _selectedTool is Tool.Screwdriver or Tool.Multimeter)
            return false;

        if (!IsOn)
        {
            Say("The stick moves, but the console is dead. Nothing happens on the screen.");
            return true;
        }

        _isHoldingStick = true;
        _centredFor = _triedFor = 0;
        return true;
    }

    private bool TryPressDisc()
    {
        if (_selectedTool == Tool.Adhesive)
        {
            Say("That's paste for the chip below the fan. Open it first.");
            return true;
        }

        var slot = FromMat(DiscSlot);
        if (!HasStuckDisc || !new Rect2(slot.Position, slot.Size + new Vector2(0, 14 + _discOut)).Grow(8).HasPoint(_pointer))
            return false;

        if (_selectedTool != Tool.PryTool)
        {
            Say("Fingers are too thick for the slot. Take the pick (2).");
            return true;
        }

        _isPullingDisc = true;
        Session.Sounds.Play("pry");
        return true;
    }

    private bool PressPaste()
    {
        if (Device.Assembly.IsCoverOn)
            return false;

        if (IsChipBare && !ChipRectOnBoard.Grow(10).HasPoint(_pointer))
            Say("Not there! The paste goes on the shiny chip in the middle of the board.");
        else if (IsChipBare && Device.Assembly.Paste == PasteState.Wiped)
            (_isSqueezing, _squeezed) = (true, 0);
        else
            Finish(_repair.SpreadPaste(0), "nope"); // says what has to come first
        return true;
    }

    private void ReleaseConsole()
    {
        if (_isSqueezing)
            LetGoOfTube();
        StopConsoleGestures();
    }

    private void StopConsoleGestures()
    {
        _isSqueezing = _isHoldingStick = _isPullingDisc = false;
        _centredFor = _triedFor = 0;
    }

    private void LetGoOfTube()
    {
        _isSqueezing = false;
        var result = _repair.SpreadPaste(_squeezed);
        if (result.Outcome == RepairOutcome.Done)
            FinishWithTool(result, "glue");
        else
            Finish(result, "nope");
    }

    // --- Every frame ---

    private void ProcessConsole(float delta)
    {
        if (Device.Model.Category != DeviceCategory.Console)
            return;

        if (_isSqueezing)
            SqueezeTube(delta);
        else if (_isPullingDisc)
            PullDisc(delta);
        else if (HasStuckDisc)
            _discOut = Mathf.MoveToward(_discOut, DiscPeek, delta * 160); // it's pulled back in

        MoveStick(delta);
        PlayGame(delta);
    }

    private void SqueezeTube(float delta)
    {
        if (!ChipRectOnBoard.Grow(18).HasPoint(_pointer))
        {
            LetGoOfTube();
            return;
        }

        _squeezed += delta / SqueezeSeconds;
        PlayWhileWorking("squeeze", 0.36f);
        if (_squeezed >= 1)
            LetGoOfTube();
    }

    private void PullDisc(float delta)
    {
        var wanted = _pointer.Y - _pressedAt.Y + DiscPeek;
        if (wanted - _discOut > DiscGrip)
        {
            _isPullingDisc = false;
            Say("It slips! Pull slowly, so the pick keeps its grip.");
            return;
        }

        var before = _discOut;
        _discOut = Mathf.Clamp(Mathf.MoveToward(_discOut, wanted, DiscSpeed * delta), DiscPeek, DiscSize);
        if (_discOut > before)
            PlayWhileWorking("loosen", 0.5f);
        if (_discOut < DiscSize * 0.9f)
            return;

        StopConsoleGestures();
        _isDiscOnMat = true;
        _discOut = 0;
        FinishWithTool(_repair.PullOutDisc(), Device.IsWorking ? "right" : "snap");
    }

    private void MoveStick(float delta)
    {
        var pull = _isHoldingStick ? ((_pointer - _pressedAt) / StickReach).LimitLength(1) : Vector2.Zero;
        _stickPull = _stickPull.Lerp(pull, 1 - Mathf.Exp(-22 * delta));
        if (IsInstanceValid(_stickCap))
            _stickCap!.Position = (_stickPull * 8 / Dot).Round() * Dot;

        if (!_isHoldingStick)
            return;

        var stick = Device.GetComponent(ComponentType.Stick);
        _triedFor += delta;
        if (stick.IsFaulty && _triedFor > 1.6f)
        {
            ReleaseStick();
            Finish(_repair.CentreStick(), "nope");
            return;
        }

        if (stick.Need != FaultType.OffCentre)
            return;

        // A shaky hand only loses a little of what it had.
        var isInRing = StickDot.Length() < RingRadius;
        _centredFor = Mathf.Max(0, _centredFor + (isInRing ? delta : -delta * 1.5f));
        if (isInRing)
            PlayWhileWorking("tap", 0.26f);
        if (_centredFor < CentreSeconds)
            return;

        ReleaseStick();
        Finish(_repair.CentreStick(), Device.IsWorking ? "right" : "snap");
    }

    private void ReleaseStick()
    {
        _isHolding = false;
        StopConsoleGestures();
    }

    private const float RingRadius = 5.5f;

    /// <summary>Where the dot is on the screen of the console, in its own pixels from the middle.</summary>
    private Vector2 StickDot
    {
        get
        {
            var stick = Device.GetComponent(ComponentType.Stick);
            var pulled = _stickPull * 24;
            if (stick.IsFaulty) // worn out: it jumps around, whatever the player does
            {
                var step = (int)(Seconds * 7);
                return pulled * 0.4f + new Vector2(step * 37 % 29 - 14, step * 53 % 23 - 11);
            }

            return stick.Need == FaultType.OffCentre
                ? pulled + new Vector2(15 + 4 * Mathf.Sin(Seconds * 1.1f), -8 + 5 * Mathf.Sin(Seconds * 1.7f))
                : pulled;
        }
    }

    // --- Drawing ---

    private void DrawConsole(float pulse)
    {
        if (Device.Model.Category != DeviceCategory.Console)
            return;

        if (Device.Assembly.IsClosed)
        {
            if (IsTvConsole)
            {
                DrawCable();
                DrawDisc(pulse);
            }
            DrawConsoleScreen(pulse);
        }
        else if (IsChipBare)
        {
            DrawPaste(pulse);
        }
    }

    /// <summary>From the console to the test TV.</summary>
    private void DrawCable()
    {
        var from = FromMat(TvConsoleBody);
        var start = new Vector2(from.End.X - 4, from.End.Y - 40);
        var end = FromMat(TestTv).Position + new Vector2(6, FromMat(TestTv).Size.Y - 24);
        for (var i = 0; i <= 30; i++)
        {
            var share = i / 30f;
            var at = start.Lerp(end, share) + new Vector2(0, Mathf.Sin(share * Mathf.Pi) * 14);
            DrawDot(at + new Vector2(0, 2), GuideShadow with { A = 0.35f }, Dot * 2);
            DrawDot(at, new Color("#2a2438"), Dot * 2);
        }
    }

    private void DrawDisc(float pulse)
    {
        if (_discPicture is null)
            return;

        if (_isDiscOnMat)
            _hands.DrawTextureRect(_discPicture, new Rect2(FromMat(new Rect2(70, 222, 76, 76)).Position, Vector2.One * DiscSize), false);
        if (!HasStuckDisc)
            return;

        // Only the part that is outside. The rest is still in the drive.
        var slot = FromMat(DiscSlot);
        var visible = Mathf.Max(_discOut, DiscPeek);
        var share = visible / DiscSize;
        var size = _discPicture.GetSize();
        var place = new Rect2(slot.GetCenter().X - DiscSize / 2, slot.GetCenter().Y, DiscSize, visible);
        _hands.DrawTextureRectRegion(_discPicture, place, new Rect2(0, size.Y * (1 - share), size.X, size.Y * share));

        if (_selectedTool != Tool.PryTool)
            return;
        for (var i = 0; i < 3; i++) // the way out
            DrawPixels(new Vector2(place.GetCenter().X, place.End.Y + 10 + i * 9 + pulse * 3), ["#   #", " # # ", "  #  "], _ => HintColor, 0.9f - i * 0.25f);
    }

    private void DrawPaste(float pulse)
    {
        var chip = ChipRectOnBoard;
        var center = chip.GetCenter();
        var paste = Device.Assembly.Paste;

        if (paste == PasteState.Old)
        {
            // Dry crumbs from the start, or a smear when it was squeezed out a moment ago.
            var isDry = Device.GetComponent(ComponentType.Fan).Need == FaultType.DryPaste;
            var left = IsWipingPaste ? 1 - _scrubbed / ScrubLength : 1;
            for (var y = chip.Position.Y - 4; y < chip.End.Y + 4; y += Dot)
                for (var x = chip.Position.X - 4; x < chip.End.X + 4; x += Dot)
                {
                    var (column, row) = ((int)(x / Dot), (int)(y / Dot));
                    var noise = (column * 73 + row * 151 + column * row * 7) % 100 / 100f;
                    var isCrack = isDry && (column * 3 + row * 5) % 13 < 2;
                    if (noise < 0.88f * left && !isCrack)
                        DrawDot(new Vector2(x, y), new Color(isDry ? noise < 0.3f ? "#8a7f70" : "#b5a994" : noise < 0.3f ? "#9a98ac" : "#c6c4d6"));
                }
            return;
        }

        var amount = _isSqueezing ? _squeezed : paste == PasteState.Fresh ? 0.6f : 0;
        var full = chip.Size.X * 0.62f;
        if (_selectedTool == Tool.Adhesive && paste == PasteState.Wiped)
        {
            // Between these two is right.
            DrawRing(center, full * (float)HandsOnRepair.LeastPaste, HintColor with { A = 0.35f + 0.3f * pulse });
            DrawRing(center, full * (float)HandsOnRepair.MostPaste, new Color("#8fe08a", 0.6f + 0.4f * pulse));
        }

        if (amount <= 0)
            return;

        var radius = full * amount;
        for (var y = -radius; y <= radius; y += Dot)
            for (var x = -radius; x <= radius; x += Dot)
            {
                var far = new Vector2(x, y).Length() / radius;
                if (far > 1)
                    continue;
                var light = new Vector2(x, y).DistanceTo(new Vector2(-radius, -radius) * 0.4f) / radius;
                DrawDot(center + new Vector2(x, y), new Color(far > 0.86f ? "#7d7b92" : light < 0.3f ? "#ffffff" : light < 0.8f ? "#dddcea" : "#b9b7ca"));
            }
    }

    private void DrawRing(Vector2 center, float radius, Color color)
    {
        var steps = Mathf.CeilToInt(radius * Mathf.Tau / Dot);
        for (var i = 0; i < steps; i++)
            if (i % 4 < 3)
                DrawDot(center + Vector2.FromAngle(Mathf.Tau * i / steps) * radius, color);
    }

    // --- Hints ---

    /// <summary>What to do next, when it's something that only consoles have. Null means that the usual hints will do.</summary>
    private string? BuildConsoleHint()
    {
        if (Device.Model.Category != DeviceCategory.Console || Device.Assembly.IsCoverOn)
            return null;

        if (Device.Assembly.IsClosed)
        {
            if (IsOn && Device.Components.Any(c => c.Need == FaultType.OffCentre))
                return _selectedTool is null ? "Drag the stick, and hold the dot in the middle of the ring."
                    : "The dot should stand in the ring. Put the tool down, and drag the stick.";
            return !HasStuckDisc ? null
                : _selectedTool == Tool.PryTool ? "Hold the button on the disc and pull it down, slowly."
                : "Something sticks out of the slot. Take the pick (2).";
        }

        if (IsChipBare && Device.GetComponent(ComponentType.Motherboard) is not { IsTested: true, IsFaulty: true })
            return Device.Assembly.Paste switch
            {
                PasteState.Old => "Old paste on the chip. Wipe it off with the brush (6).",
                PasteState.Wiped => _selectedTool == Tool.Adhesive
                    ? "Hold the button on the chip, and let go when the drop is between the rings."
                    : "Now a drop of new paste on the chip (5).",
                _ => "Drag the fan onto the paste, the old one or a new one."
            };

        if (IsTvConsole && Device.Assembly.Paste == PasteState.Fresh && _repair.HasEveryPart)
            return "Drag the lid back onto it. Then the screws.";

        var isPasteLeft = Device.GetComponent(DustyPart).Need == FaultType.DryPaste;
        return isPasteLeft && IsTvConsole && Device.Components.All(c => c is { IsFaulty: false, IsBroken: false } && (c.IsMeasured || c.IsTested))
            ? "Every number is fine, but it gets hot? Look at the paste below the fan."
            : null;
    }
}
