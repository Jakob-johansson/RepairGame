using Godot;

/// <summary>Snow in the winter and leaves in the autumn, falling slowly inside a rectangle. The faster one is <see cref="Rain"/>.</summary>
public partial class Snow : Node2D
{
    private readonly Rect2 _area;
    private readonly int _amount;
    private readonly bool _isLeaves;

    // Godot needs a constructor without arguments to be able to create the node by itself.
    public Snow() : this(new Rect2(0, 80, 1152, 480), 160)
    {
    }

    public Snow(Rect2 area, int amount, bool isLeaves = false)
    {
        _area = area;
        _amount = amount;
        _isLeaves = isLeaves;
    }

    public override void _Ready()
    {
        // Cut off at the edges, just like the rain.
        var clip = new Control
        {
            Position = _area.Position,
            Size = _area.Size,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(clip);

        var image = Image.CreateEmpty(2, _isLeaves ? 1 : 2, false, Image.Format.Rgba8);
        image.Fill(Colors.White);

        var speed = _isLeaves ? 60f : 50f;
        var seconds = _area.Size.Y / (speed * 0.7f);
        var things = new CpuParticles2D
        {
            Position = new Vector2(_area.Size.X / 2, -10),
            Amount = _amount,
            Lifetime = seconds,
            Preprocess = seconds,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(_area.Size.X / 2 + 120, 6),
            Direction = new Vector2(-0.25f, 1),
            Spread = 16,
            Gravity = Vector2.Zero,
            InitialVelocityMin = speed * 0.7f,
            InitialVelocityMax = speed * 1.4f,
            Texture = ImageTexture.CreateFromImage(image),
            TextureFilter = TextureFilterEnum.Nearest,
            ScaleAmountMin = PixelCanvas.Pixel * (_isLeaves ? 1.5f : 0.75f),
            ScaleAmountMax = PixelCanvas.Pixel * (_isLeaves ? 2 : 1.25f),
            Color = new Color("#f6f8ff", 0.9f)
        };

        if (_isLeaves)
        {
            things.Color = Colors.White;
            things.AngleMax = 360;
            things.AngularVelocityMin = -90;
            things.AngularVelocityMax = 90;
            things.ColorInitialRamp = new Gradient
            {
                Offsets = [0, 0.35f, 0.7f],
                Colors = [new Color("#c8743c"), new Color("#ecb858"), new Color("#a84438")],
                InterpolationMode = Gradient.InterpolationModeEnum.Constant
            };
        }

        clip.AddChild(things);
    }
}
