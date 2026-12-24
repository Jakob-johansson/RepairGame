using Godot;

/// <summary>Falling rain inside a rectangle: the whole street, or the glass of a window.</summary>
public partial class Rain : Node2D
{
    private const float DropSpeed = 520f;

    private readonly Rect2 _area;
    private readonly int _drops;

    // Godot needs a constructor without arguments to be able to create the node by itself.
    public Rain() : this(new Rect2(0, 80, 1152, 480), 240)
    {
    }

    public Rain(Rect2 area, int drops)
    {
        _area = area;
        _drops = drops;
    }

    public override void _Ready()
    {
        // Cut off at the edges, so the rain never falls on the wall under a window.
        var clip = new Control
        {
            Position = _area.Position,
            Size = _area.Size,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(clip);
        clip.AddChild(UiFactory.CreateRect(Vector2.Zero, _area.Size, new Color("#2a3458", 0.2f)));

        var seconds = _area.Size.Y / DropSpeed + 0.1f;
        clip.AddChild(new CpuParticles2D
        {
            Position = new Vector2(_area.Size.X / 2, -10),
            Amount = _drops,
            Lifetime = seconds,
            Preprocess = seconds,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(_area.Size.X / 2 + 40, 6),
            Direction = new Vector2(-0.12f, 1),
            Spread = 0,
            Gravity = Vector2.Zero,
            InitialVelocityMin = DropSpeed * 0.85f,
            InitialVelocityMax = DropSpeed * 1.15f,
            Texture = CreateDrop(),
            TextureFilter = TextureFilterEnum.Nearest,
            ScaleAmountMin = PixelCanvas.Pixel,
            ScaleAmountMax = PixelCanvas.Pixel,
            Color = new Color("#b8c8f0", 0.45f)
        });
    }

    private static ImageTexture CreateDrop()
    {
        var image = Image.CreateEmpty(1, 6, false, Image.Format.Rgba8);
        image.Fill(Colors.White);
        return ImageTexture.CreateFromImage(image);
    }
}
