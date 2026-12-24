using Godot;

public partial class PlayerCharacter : Node2D
{
    private const float WalkSpeed = 220f;

    private readonly CharacterSprite _sprite = new(CharacterLook.Player, inTown: false);
    private Label _promptLabel = null!;

    public override void _Ready()
    {
        AddChild(_sprite);

        _promptLabel = new Label
        {
            Position = new Vector2(-120, -138),
            Size = new Vector2(240, 20),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _promptLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(14));
        UiFactory.AddOutline(_promptLabel);
        AddChild(_promptLabel);
    }

    public void Walk(float direction, float delta, float minX, float maxX)
    {
        var x = Mathf.Clamp(Position.X + direction * WalkSpeed * delta, minX, maxX);
        Position = new Vector2(x, Position.Y);
        _sprite.Animate(new Vector2(direction, 0), delta);
    }

    public void StandStill() => _sprite.Animate(Vector2.Zero, 0);

    public void SetPrompt(string text) => _promptLabel.Text = text;
}