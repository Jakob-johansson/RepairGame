using Godot;

/// <summary>Dust that floats in the lamplight of the side-view rooms.</summary>
public partial class RoomMood : Node2D
{
    private readonly Rect2 _room;

    // Godot needs a constructor without arguments to be able to create the node by itself.
    public RoomMood() : this(new Rect2(Vector2.Zero, RoomView.Size))
    {
    }

    public RoomMood(Rect2 room)
    {
        _room = room;
    }

    public override void _Ready()
    {
        AddDust();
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
