using Godot;

/// <summary>
/// A person with a simple walk animation. Position is where the feet are.
/// Nobody is ever completely still: they breathe, look around, or drink something if they sit down.
/// </summary>
public partial class CharacterSprite : Node2D
{
    /// <summary>How far a person gets in two steps. The feet follow the ground, however fast somebody walks.</summary>
    private const float CycleLength = 84f;

    // The legs start side by side, which looks better than a big step from standing still.
    private const float FirstStep = 0.25f;

    // Longer than this in one frame is a move to another place, not walking.
    private const float LongestStep = 40f;

    private const float NoticeDistance = 100f;

    // The upper part of the picture moves one pixel down and up again. The legs stay where they are.
    private const int ChestRows = 44;
    private const float SecondsPerBreath = 2.6f;

    private readonly string _name;
    private readonly bool _turns;

    /// <summary>Called every time a foot is put down.</summary>
    public event System.Action? Stepped;

    /// <summary>Sits on a chair with a cup, instead of standing.</summary>
    public bool IsSitting { get; init; }

    /// <summary>Turns now and then. Only for people who stay in one place.</summary>
    public bool LooksAround { get; init; }

    /// <summary>Whoever stands next to somebody turns to them. Null for people who don't care.</summary>
    public System.Func<Vector2>? Notices { get; init; }

    private Sprite2D _legs = null!;
    private Sprite2D _chest = null!;
    private double _time = GD.Randf() * 10;
    private double _nextChange = GD.RandRange(2.0, 6.0);
    private bool _isBusy;
    private bool _isWalking;
    private bool _isFlipped;
    private Facing _facing = Facing.Down;
    private float _cycle = FirstStep;
    private Vector2 _lastPosition;

    // Godot needs a constructor without parameters.
    public CharacterSprite() : this(CharacterArt.Player, false) { }

    /// <param name="turns">Can be seen from the front and the back too. Otherwise it is always from the side.</param>
    public CharacterSprite(string name, bool turns)
    {
        _name = name;
        _turns = turns;
    }

    public override void _Ready()
    {
        // A soft shadow, so people stand on the ground instead of floating above it.
        AddChild(new PixelCanvas().Ellipse(0, -1, 24, 5, new Color(0, 0, 0, 0.28f)));

        _legs = AddPart();
        _chest = AddPart();
        StandStill();
        _lastPosition = GlobalPosition;
    }

    private Sprite2D AddPart()
    {
        var part = new Sprite2D
        {
            Centered = false,
            RegionEnabled = true,
            Scale = Vector2.One * PixelCanvas.Pixel,
            TextureFilter = TextureFilterEnum.Nearest,
            FlipH = _isFlipped
        };
        AddChild(part);
        return part;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var breathesOut = !_isWalking && _time % SecondsPerBreath > SecondsPerBreath * 0.6;
        _chest.Position = new Vector2(0, breathesOut ? PixelCanvas.Pixel : 0);

        if (Notices?.Invoke() is { } somebody && GlobalPosition.DistanceTo(somebody) < NoticeDistance)
        {
            LookTowards(somebody - GlobalPosition);
            _nextChange = _time + 1.5;
        }
        else if ((IsSitting || LooksAround) && _time > _nextChange)
        {
            ChangeIdle();
        }
    }

    // A sip or a look to the side is short, and there is a longer pause until the next one.
    private void ChangeIdle()
    {
        _isBusy = !_isBusy;
        _nextChange = _time + (_isBusy ? GD.RandRange(1.2, 2.4) : GD.RandRange(3.0, 8.0));

        if (IsSitting)
            StandStill();
        else if (_turns)
            LookTowards(_isBusy ? new Vector2(GD.Randf() < 0.5f ? -1 : 1, 0) : Vector2.Down);
        else
            LookTowards(_isBusy ? Vector2.Left : Vector2.Right);
    }

    /// <summary>Turns without walking.</summary>
    public void LookTowards(Vector2 direction)
    {
        Turn(direction);
        StandStill();
    }

    public void Face(Facing facing) => LookTowards(facing switch
    {
        Facing.Up => Vector2.Up,
        Facing.Down => Vector2.Down,
        _ => Vector2.Right
    });

    private void StandStill()
    {
        if (IsSitting)
            Show(CharacterArt.Sitting(_name, drinks: _isBusy));
        else
            ShowFrame(0);
    }

    private void Turn(Vector2 direction)
    {
        if (Mathf.Abs(direction.X) >= Mathf.Abs(direction.Y))
        {
            _facing = Facing.Side;
            _isFlipped = direction.X < 0;
        }
        else
        {
            _facing = direction.Y < 0 ? Facing.Up : Facing.Down;
            _isFlipped = false;
        }

        // It can be called before the person has been added to the scene.
        if (_legs is not null)
            _legs.FlipH = _chest.FlipH = _isFlipped;
    }

    /// <summary>Call every frame. A direction of zero means standing still.</summary>
    public void Animate(Vector2 direction)
    {
        // The rooms are scaled up, and the steps with them.
        var distance = GlobalPosition.DistanceTo(_lastPosition) / GlobalScale.X;
        _lastPosition = GlobalPosition;

        _isWalking = direction != Vector2.Zero;
        if (!_isWalking)
        {
            _cycle = FirstStep;
            ShowFrame(0);
            return;
        }

        Turn(direction);

        if (distance < LongestStep)
        {
            // One foot is put down at the start of the cycle, and the other one in the middle.
            var before = _cycle;
            _cycle = (_cycle + distance / CycleLength) % 1;
            if ((int)(before * 2) != (int)(_cycle * 2))
                Stepped?.Invoke();
        }

        // The first picture is standing still, and the walk comes after it.
        ShowFrame(1 + (int)(_cycle * (Frames.Length - 1)));
    }

    /// <summary>Reaches for something. The next <see cref="Animate"/> puts the arm down again.</summary>
    public void Reach()
    {
        // There is only a picture of it from the side.
        if (!_turns || _facing == Facing.Side)
            Show(CharacterArt.Reaching(_name));
    }

    private Texture2D[] Frames => CharacterArt.Frames(_name, _turns ? _facing : Facing.Side);

    private void ShowFrame(int frame) => Show(Frames[frame]);

    private void Show(Texture2D texture)
    {
        if (texture is not AtlasTexture { Region: var region } picture)
            return;

        var corner = new Vector2(-(int)(region.Size.X / 2), -region.Size.Y);
        _legs.Texture = _chest.Texture = picture.Atlas;
        _chest.RegionRect = region with { Size = new Vector2(region.Size.X, ChestRows) };
        _legs.RegionRect = new Rect2(region.Position + new Vector2(0, ChestRows), region.Size - new Vector2(0, ChestRows));
        _chest.Offset = corner;
        _legs.Offset = corner + new Vector2(0, ChestRows);
    }
}
