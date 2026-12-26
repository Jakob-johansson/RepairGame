using System;
using System.Linq;
using Godot;

/// <summary>A place where the left stick walks, as long as nothing is open.</summary>
public interface IWalkable
{
    bool CanWalk { get; }
}

/// <summary>
/// Lets the whole game be played with a gamepad. The menus and the bench are made for a mouse, so there the sticks move a pointer of our own
/// and the buttons click with it. The rest of the game only hears the usual mouse and key events, and doesn't know the difference.
/// </summary>
public partial class Gamepad : CanvasLayer
{
    /// <summary>What the mouse events from here are marked with, so they aren't mistaken for the real mouse.</summary>
    private const int OwnDevice = 77;

    private const float DeadZone = 0.22f;
    private const float PointerSpeed = 950;

    /// <summary>The right stick on the bench, for small screws.</summary>
    private const float Precise = 0.3f;

    private const float ScrollSteps = 9;
    private const double PointerStays = 2.5;

    /// <summary>A trigger counts as pressed from here.</summary>
    private const float TriggerPoint = 0.5f;

    private static readonly string[] WalkActions = ["move_left", "move_right", "move_up", "move_down"];

    private readonly PixelCanvas _hand = new();
    private readonly LetterBoard _letters = new();
    private Vector2 _pointer = new(576, 360);
    private Vector2 _left;
    private Vector2 _right;
    private Vector2 _walkPad;
    private bool _isLeftTrigger;
    private bool _isRightTrigger;
    private bool _isClicking;
    private double _pointerLeft;
    private float _scrolled;
    private bool _couldWalk = true;
    private int _framesToAim;
    private Vector2 _jump;
    private bool _isTyping;

    /// <summary>The player used a gamepad last, and not the keyboard or the mouse.</summary>
    public static bool IsUsed { get; private set; }

    private static bool _isPlayStation;

    public Gamepad()
    {
        Layer = 125;
        ProcessMode = ProcessModeEnum.Always;
        _hand.Visible = false;
        AddChild(_letters);
        AddChild(_hand);
        _letters.Written += letter =>
        {
            Type(new InputEventKey { Unicode = letter });
            _letters.UseSmallLetters();
        };
        _letters.Erased += () => Type(new InputEventKey { Keycode = Key.Backspace });
        _letters.Finished += () => Type(new InputEventKey { Keycode = Key.Enter });

        // An arrow of the same pixels as everything else.
        string[] rows = ["#", "##", "#.#", "#..#", "#...#", "#....#", "#.....#", "#......#", "#.......#", "#....#####", "#..#..#", "#.# #..#", "##  #..#", "#    ##"];
        for (var y = 0; y < rows.Length; y++)
            for (var x = 0; x < rows[y].Length; x++)
                if (rows[y][x] != ' ')
                    _hand.Rect(x * 2, y * 2, 2, 2, rows[y][x] == '#' ? "#241a2c" : "#fff4dc");
    }

    // --- What is written on the buttons ---

    /// <summary>The button that does the same as a key. The bench has its own places to the left and right.</summary>
    public static string NameOf(string action) => action switch
    {
        "interact" => _isPlayStation ? "Cross" : "A",
        "cancel" => _isPlayStation ? "Circle" : "B",
        "phone" => _isPlayStation ? "Square" : "X",
        "notes" => _isPlayStation ? "Triangle" : "Y",
        "journal" => _isPlayStation ? "Share" : "View",
        "menu" => _isPlayStation ? "Options" : "Menu",
        "move_left" => _isPlayStation ? "L2" : "LT",
        "move_right" => _isPlayStation ? "R2" : "RT",
        "mute" or "fullscreen" => "-",
        _ => _isPlayStation ? "R1" : "RB" // the tools
    };

    // --- Reading ---

    private Node? Scene => GetTree().CurrentScene;
    private bool CanWalk => !GetTree().Paused && Scene is IWalkable { CanWalk: true };
    private BenchView? Bench => GetTree().Paused || GameSession.Instance.IsClockPaused ? null : Scene as BenchView;

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventJoypadMotion motion:
                ReadAxis(motion);
                break;
            case InputEventJoypadButton button:
                SetUsed(true, button.Device);
                ReadButton(button.ButtonIndex, button.Pressed);
                break;
            case InputEventMouseMotion { Device: not OwnDevice } moved when moved.Relative.Length() > 1.5f:
            case InputEventMouseButton { Device: not OwnDevice }:
            case InputEventKey when !_isTyping:
                SetUsed(false, 0);
                break;
        }
    }

    private void ReadAxis(InputEventJoypadMotion motion)
    {
        var value = motion.AxisValue;
        if (Mathf.Abs(value) > 0.4f)
            SetUsed(true, motion.Device);

        switch (motion.Axis)
        {
            case JoyAxis.LeftX: _left.X = value; break;
            case JoyAxis.LeftY: _left.Y = value; break;
            case JoyAxis.RightX: _right.X = value; break;
            case JoyAxis.RightY: _right.Y = value; break;
            case JoyAxis.TriggerLeft: ReadTrigger(ref _isLeftTrigger, value, "move_left"); break;
            case JoyAxis.TriggerRight: ReadTrigger(ref _isRightTrigger, value, "move_right"); break;
        }
    }

    // The bench, the shelves to the left and the soldering station to the right.
    private void ReadTrigger(ref bool isDown, float value, string action)
    {
        var wasDown = isDown;
        isDown = value > (wasDown ? TriggerPoint - 0.15f : TriggerPoint);
        if (isDown && !wasDown && Bench is not null)
            Tap(action);
    }

    private void ReadButton(JoyButton button, bool isPressed)
    {
        var way = button switch
        {
            JoyButton.DpadLeft => Vector2.Left,
            JoyButton.DpadRight => Vector2.Right,
            JoyButton.DpadUp => Vector2.Up,
            JoyButton.DpadDown => Vector2.Down,
            _ => Vector2.Zero
        };
        if (way != Vector2.Zero)
        {
            _walkPad += isPressed ? way : -way;
            _walkPad = _walkPad.Clamp(-Vector2.One, Vector2.One);
            if (isPressed && !CanWalk)
                _jump = way; // in the next frame, because the pointer can't be tried out in the middle of an event
            return;
        }

        if (button == JoyButton.A)
        {
            PressA(isPressed);
            return;
        }

        if (!isPressed)
            return;

        switch (button)
        {
            case JoyButton.B when _letters.Visible: GetViewport().GuiReleaseFocus(); break;
            case JoyButton.B when Bench?.TryPutDownTool() == true: break;
            case JoyButton.B when !CanWalk: Tap("cancel"); break;
            case JoyButton.Start: Tap("cancel"); break;
            case JoyButton.X: Tap("phone"); break;
            case JoyButton.Y: Tap("notes"); break;
            case JoyButton.Back: Tap("journal"); break;
            case JoyButton.LeftShoulder: ChangeTool(-1); break;
            case JoyButton.RightShoulder: ChangeTool(1); break;
        }
    }

    private void ChangeTool(int step)
    {
        Bench?.StepTool(step);

        // The bench hasn't seen the pointer yet, if it hasn't moved since the player came here.
        MoveTo(_pointer);
    }

    // Talks and uses things in the rooms, and clicks everywhere else.
    private void PressA(bool isPressed)
    {
        if (!isPressed)
        {
            if (_isClicking)
                Click(false);
            return;
        }

        var isTalking = GetTree().GetNodesInGroup(DialogueBox.Group).OfType<DialogueBox>().Any(b => b is { Visible: true, IsWaitingForAnswer: false });
        if (isTalking && !GetTree().Paused || CanWalk && !_hand.Visible)
            Tap("interact");
        else
            Click(true);
    }

    private static void Tap(string action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
    }

    // The text field has the focus, so it hears this like any other key.
    private void Type(InputEventKey key)
    {
        key.Pressed = true;
        _isTyping = true;
        GetViewport().PushInput(key);
        _isTyping = false;
    }

    private void SetUsed(bool isUsed, int device)
    {
        if (IsUsed == isUsed)
            return;

        IsUsed = isUsed;
        if (isUsed)
        {
            var name = Input.GetJoyName(device);
            _isPlayStation = new[] { "PS", "Sony", "DualS", "PlayStation" }.Any(n => name.Contains(n, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            if (_isClicking)
                Click(false);
            StopWalking();
        }

        Input.MouseMode = isUsed ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        Keys.Refresh();
    }

    // --- Every frame ---

    public override void _Process(double delta)
    {
        var field = IsUsed ? GetViewport().GuiGetFocusOwner() as LineEdit : null;
        if (field is null || !field.IsVisibleInTree())
            _letters.Visible = false;
        else if (!_letters.Visible)
            _letters.ShowFor(field);

        if (!IsUsed)
        {
            _hand.Visible = false;
            return;
        }

        var canWalk = CanWalk;
        var (left, right) = (Curve(_left), Curve(_right));
        if (canWalk)
            Walk();
        else
            StopWalking();

        // Something has just opened, so the pointer goes to a button in it. The panel needs a moment to find its size.
        if (_couldWalk && !canWalk)
            _framesToAim = 4;
        _couldWalk = canWalk;
        if (_framesToAim > 0 && --_framesToAim == 0 && !canWalk && Bench is null)
            Jump(Vector2.Zero);

        if (_jump != Vector2.Zero)
            Jump(_jump);
        _jump = Vector2.Zero;

        var isBench = Bench is not null;
        var move = canWalk ? right : isBench ? left + right * Precise : left;
        if (move != Vector2.Zero)
        {
            var speed = PointerSpeed * GameSettings.PointerSpeeds[GameSettings.PointerSpeed];
            MoveTo(_pointer + move * speed * (float)Mathf.Min(delta, 0.05));
        }

        if (!canWalk && !isBench)
            Scroll(right.Y * ScrollSteps * (float)delta);

        _pointerLeft = move != Vector2.Zero || _isClicking ? PointerStays : _pointerLeft - delta;
        _hand.Visible = !canWalk || _pointerLeft > 0;
        _hand.Position = _pointer;
    }

    /// <summary>Nothing near the middle, and slow in the beginning, so it's possible to aim.</summary>
    private static Vector2 Curve(Vector2 stick)
    {
        var length = Mathf.Min(1, stick.Length());
        return length < DeadZone ? Vector2.Zero : stick.Normalized() * Mathf.Pow((length - DeadZone) / (1 - DeadZone), 1.7f);
    }

    private void Walk()
    {
        var way = _walkPad != Vector2.Zero ? _walkPad : _left.Length() > DeadZone ? _left.LimitLength() : Vector2.Zero;
        foreach (var (action, strength) in WalkActions.Zip(new[] { -way.X, way.X, -way.Y, way.Y }))
        {
            if (strength > DeadZone)
                Input.ActionPress(action, strength);
            else if (Input.IsActionPressed(action))
                Input.ActionRelease(action);
        }
    }

    private static void StopWalking()
    {
        foreach (var action in WalkActions)
            if (Input.IsActionPressed(action))
                Input.ActionRelease(action);
    }

    // --- The pointer ---

    private void MoveTo(Vector2 place)
    {
        var before = _pointer;
        _pointer = place.Clamp(Vector2.Zero, GetViewport().GetVisibleRect().Size - Vector2.One);
        Send(new InputEventMouseMotion { Relative = _pointer - before });
    }

    private void Click(bool isPressed)
    {
        _isClicking = isPressed;
        Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = isPressed });
    }

    private void Scroll(float steps)
    {
        _scrolled += steps;
        while (Mathf.Abs(_scrolled) >= 1)
        {
            var button = _scrolled > 0 ? MouseButton.WheelDown : MouseButton.WheelUp;
            _scrolled -= Mathf.Sign(_scrolled);
            Send(new InputEventMouseButton { ButtonIndex = button, Pressed = true });
            Send(new InputEventMouseButton { ButtonIndex = button, Pressed = false });
        }
    }

    // Mouse events count in the pixels of the window, which can be bigger than the game.
    private void Send(InputEventMouse mouse)
    {
        mouse.Device = OwnDevice;
        mouse.Position = mouse.GlobalPosition = GetTree().Root.GetFinalTransform() * _pointer;
        mouse.ButtonMask = _isClicking ? MouseButtonMask.Left : 0;
        Input.ParseInputEvent(mouse);
    }

    /// <summary>
    /// Moves the pointer to the next button in a direction, or to the one nearest the middle for no direction at all.
    /// A button behind an open panel can't be reached: every candidate is tried, and the first one that notices the pointer gets it.
    /// </summary>
    private void Jump(Vector2 way)
    {
        var from = way == Vector2.Zero ? GetViewport().GetVisibleRect().Size / 2 : _pointer;
        var start = _pointer;
        var candidates = GetTree().Root.FindChildren("*", "Control", true, false).OfType<Control>()
            .Where(c => c is BaseButton { Disabled: false } or LineEdit or PixelHitArea && c.IsVisibleInTree())
            .Select(c => (Control: c, Center: c.GetGlobalTransformWithCanvas() * (c.Size / 2)))
            .Where(c => way == Vector2.Zero || way.Dot(c.Center - from) > 6)
            .OrderBy(c => way == Vector2.Zero ? c.Center.DistanceTo(from) : Distance(c.Center - from, way));

        foreach (var (control, center) in candidates.Take(40))
        {
            MoveTo(center);
            Input.FlushBufferedEvents();
            if (GetViewport().GuiGetHoveredControl() is { } hovered && (hovered == control || control.IsAncestorOf(hovered)))
                return;
        }

        MoveTo(start);
    }

    // What is straight ahead comes before what is near but off to the side.
    private static float Distance(Vector2 offset, Vector2 way)
    {
        var ahead = offset.Dot(way);
        return ahead + 2.5f * (offset - way * ahead).Length();
    }
}
