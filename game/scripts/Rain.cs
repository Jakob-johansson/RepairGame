using Godot;

/// <summary>Falling rain inside a rectangle: the whole street, or the glass of a window.</summary>
public partial class Rain : FallingWeather
{
    private const float DropSpeed = 520f;

    private readonly int _drops;

    /// <summary>Lies over everything behind the rain.</summary>
    public Color Gloom { get; init; } = new("#2a3458", 0.2f);
    public Color Drops { get; init; } = new("#b8c8f0", 0.45f);

    // Godot needs a constructor without arguments to be able to create the node by itself.
    public Rain() : this(Street, 240)
    {
    }

    public Rain(Rect2 area, int drops) : base(area)
    {
        _drops = drops;
    }

    protected override void Fill(Control sky)
    {
        sky.AddChild(UiFactory.CreateRect(Vector2.Zero, Area.Size, Gloom));

        var seconds = Area.Size.Y / DropSpeed + 0.1f;
        sky.AddChild(new CpuParticles2D
        {
            Position = new Vector2(Area.Size.X / 2, -10),
            Amount = _drops,
            Lifetime = seconds,
            Preprocess = seconds,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(Area.Size.X / 2 + 40, 6),
            Direction = new Vector2(-0.12f, 1),
            Spread = 0,
            Gravity = Vector2.Zero,
            InitialVelocityMin = DropSpeed * 0.85f,
            InitialVelocityMax = DropSpeed * 1.15f,
            Texture = CreateDrop(),
            TextureFilter = TextureFilterEnum.Nearest,
            ScaleAmountMin = PixelCanvas.Pixel,
            ScaleAmountMax = PixelCanvas.Pixel,
            Color = Drops
        });
    }

    private static ImageTexture CreateDrop()
    {
        var image = Image.CreateEmpty(1, 6, false, Image.Format.Rgba8);
        image.Fill(Colors.White);
        return ImageTexture.CreateFromImage(image);
    }
}
