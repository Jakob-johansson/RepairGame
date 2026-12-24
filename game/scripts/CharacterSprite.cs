using Godot;

/// <summary>A person with a simple walk animation. Position is where the feet are.</summary>
public partial class CharacterSprite : Node2D
{
    private const float StepsPerSecond = 7f;

    private readonly CharacterLook _look;
    private readonly bool _inTown;
    private Sprite2D _sprite = null!;
    private Facing _facing = Facing.Down;
    private float _time;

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
    }

    /// <summary>Call every frame. A direction of zero means standing still.</summary>
    public void Animate(Vector2 direction, double delta)
    {
        if (direction == Vector2.Zero)
        {
            _time = 0;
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

        _time += (float)delta * StepsPerSecond;

        // Step, stand, other step, stand.
        ShowFrame(((int)_time % 4) switch { 0 => 1, 2 => 2, _ => 0 });
    }

    private void ShowFrame(int frame)
    {
        var frames = _inTown ? CharacterArt.ForTown(_look, _facing) : CharacterArt.ForRoom(_look);
        var texture = frames[Mathf.Min(frame, frames.Length - 1)];
        var size = texture.GetSize();

        // A sprite file has a single picture, so it hops a little instead.
        var hop = frames.Length == 1 && frame > 0 ? 2 : 0;

        _sprite.Texture = texture;
        _sprite.Offset = new Vector2(-(int)(size.X / 2), -size.Y - hop);
    }
}
