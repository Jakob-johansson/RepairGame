using Godot;

/// <summary>A person with a simple walk animation. Position is where the feet are.</summary>
public partial class CharacterSprite : Node2D
{
    /// <summary>How far a person gets in two steps. The feet follow the ground, however fast somebody walks.</summary>
    private const float CycleLength = 104f;

    // The legs start side by side, which looks better than a big step from standing still.
    private const float FirstStep = 0.25f;

    // Longer than this in one frame is a move to another place, not walking.
    private const float LongestStep = 40f;

    private readonly string _name;
    private readonly bool _inTown;
    /// <summary>Called every time a foot is put down.</summary>
    public event System.Action? Stepped;

    private Sprite2D _sprite = null!;
    private Facing _facing = Facing.Down;
    private float _cycle = FirstStep;
    private Vector2 _lastPosition;

    // Godot needs a constructor without parameters.
    public CharacterSprite() : this(CharacterArt.Player, false) { }

    public CharacterSprite(string name, bool inTown)
    {
        _name = name;
        _inTown = inTown;
    }

    public override void _Ready()
    {
        // A soft shadow, so people stand on the ground instead of floating above it.
        AddChild(new PixelCanvas().Ellipse(0, -1, 24, 5, new Color(0, 0, 0, 0.28f)));

        _sprite = new Sprite2D
        {
            Centered = false,
            Scale = Vector2.One * PixelCanvas.Pixel,
            TextureFilter = TextureFilterEnum.Nearest
        };
        AddChild(_sprite);
        ShowFrame(0);
        _lastPosition = GlobalPosition;
    }

    /// <summary>Call every frame. A direction of zero means standing still.</summary>
    public void Animate(Vector2 direction)
    {
        var distance = GlobalPosition.DistanceTo(_lastPosition);
        _lastPosition = GlobalPosition;

        if (direction == Vector2.Zero)
        {
            _cycle = FirstStep;
            ShowFrame(0);
            return;
        }

        if (Mathf.Abs(direction.X) >= Mathf.Abs(direction.Y))
        {
            _facing = Facing.Side;
            _sprite.FlipH = direction.X < 0;
        }
        else
        {
            _facing = direction.Y < 0 ? Facing.Up : Facing.Down;
            _sprite.FlipH = false;
        }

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
    public void Reach() => Show(CharacterArt.Reaching(_name));

    private Texture2D[] Frames => CharacterArt.Frames(_name, _inTown ? _facing : Facing.Side);

    private void ShowFrame(int frame) => Show(Frames[frame]);

    private void Show(Texture2D texture)
    {
        var size = texture.GetSize();
        _sprite.Texture = texture;
        _sprite.Offset = new Vector2(-(int)(size.X / 2), -size.Y);
    }
}
