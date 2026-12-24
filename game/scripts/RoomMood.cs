using Godot;

/// <summary>Soft light for the side-view rooms: darker corners and dust that floats in the lamplight.</summary>
public partial class RoomMood : Node2D
{
    private readonly Rect2 _room;

    // Godot needs a constructor without arguments to be able to create the node by itself.
    public RoomMood() : this(new Rect2(0, 80, 1152, 480))
    {
    }

    public RoomMood(Rect2 room)
    {
        _room = room;
    }

    public override void _Ready()
    {
        // The pictures in the evening style have their light painted in already.
        if (!ArtStyle.IsModern)
        {
            AddShade(new Vector2(0, 0), new Vector2(1, 0), 0.32f);
            AddShade(new Vector2(0, 0), new Vector2(0, 1), 0.22f);
        }

        AddDust();
    }

    // Dark at both ends, clear in the middle.
    private void AddShade(Vector2 from, Vector2 to, float strength)
    {
        var dark = new Color(0.1f, 0.05f, 0.03f, strength);
        var clear = new Color(dark, 0);

        var gradient = new Gradient
        {
            Offsets = [0f, 0.2f, 0.8f, 1f],
            Colors = [dark, clear, clear, dark]
        };

        AddChild(new TextureRect
        {
            Position = _room.Position,
            Size = _room.Size,
            Texture = new GradientTexture2D { Gradient = gradient, FillFrom = from, FillTo = to },
            StretchMode = TextureRect.StretchModeEnum.Scale,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
    }

    private void AddDust()
    {
        var fade = new Gradient
        {
            Offsets = [0f, 0.3f, 0.7f, 1f],
            Colors = [new Color(1, 1, 1, 0), Colors.White, Colors.White, new Color(1, 1, 1, 0)]
        };

        AddChild(new CpuParticles2D
        {
            Position = _room.GetCenter(),
            Amount = 26,
            Lifetime = 9,
            Preprocess = 9,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = _room.Size / 2 - new Vector2(20, 40),
            Direction = new Vector2(1, -0.4f),
            Spread = 60,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 3,
            InitialVelocityMax = 9,
            ScaleAmountMin = 2,
            ScaleAmountMax = 2,
            Color = new Color("#ffe9a8", 0.35f),
            ColorRamp = fade
        });
    }
}
