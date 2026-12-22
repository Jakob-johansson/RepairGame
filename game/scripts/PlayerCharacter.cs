using Godot;

public partial class PlayerCharacter : Node2D
{
    private const float WalkSpeed = 220f;

    private Label _promptLabel = null!;

    public override void _Ready()
    {
        AddChild(CreateRect(new Vector2(-15, -60), new Vector2(30, 60), new Color("#d9d9d9")));
        AddChild(CreateRect(new Vector2(-12, -86), new Vector2(24, 24), new Color("#e0b48a")));

        _promptLabel = new Label
        {
            Position = new Vector2(-120, -140),
            Size = new Vector2(240, 20),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _promptLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(14));
        AddChild(_promptLabel);
    }

    public void Walk(float direction, float delta, float minX, float maxX)
    {
        var x = Mathf.Clamp(Position.X + direction * WalkSpeed * delta, minX, maxX);
        Position = new Vector2(x, Position.Y);
    }

    public void SetPrompt(string text) => _promptLabel.Text = text;

    private static ColorRect CreateRect(Vector2 position, Vector2 size, Color color) => new()
    {
        Position = position,
        Size = size,
        Color = color,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };
}