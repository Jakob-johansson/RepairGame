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

    private readonly CharacterLook _look;
    private readonly bool _inTown;
    private Sprite2D _sprite = null!;
    private Facing _facing = Facing.Down;
    private float _cycle = FirstStep;
    private Vector2 _lastPosition;

    // Godot needs a constructor without parameters.
    public CharacterSprite() : this(CharacterLook.Player, false) { }

    public CharacterSprite(CharacterLook look, bool inTown)
    {
        _look = look;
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
            _cycle = (_cycle + distance / CycleLength) % 1;

        // The first picture is standing still. A sheet has the whole walk after it,
        // while the people drawn in code only have two steps, with a stand in between.
        var steps = Frames.Length - 1;
        ShowFrame(steps > 2 ? 1 + (int)(_cycle * steps) : (int)(_cycle * 4) switch { 0 => 1, 2 => 2, _ => 0 });
    }

    /// <summary>Reaches for something. The next <see cref="Animate"/> puts the arm down again.</summary>
    public void Reach()
    {
        if (CharacterArt.Reaching(_look) is { } texture)
            Show(texture, 0);
    }

    private Texture2D[] Frames => _inTown ? CharacterArt.ForTown(_look, _facing) : CharacterArt.ForRoom(_look);

    private void ShowFrame(int frame)
    {
        var frames = Frames;
        var texture = frames[Mathf.Min(frame, frames.Length - 1)];
        // A sprite file has a single picture, so it hops a little instead.
        var hop = frames.Length == 1 && frame > 0 ? 2 : 0;

        Show(texture, hop);
    }

    private void Show(Texture2D texture, int hop)
    {
        var size = texture.GetSize();
        _sprite.Texture = texture;
        _sprite.Offset = new Vector2(-(int)(size.X / 2), -size.Y - hop);
    }
}
