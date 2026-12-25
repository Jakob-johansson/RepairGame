using Godot;

public partial class PlayerCharacter : Node2D
{
    private const float WalkSpeed = 170f;

    private readonly CharacterSprite _sprite = new(CharacterArt.Player, inTown: false);
    private const float ReachSeconds = 0.3f;

    private Label _promptLabel = null!;
    private float _reachLeft;

    /// <summary>What the floor sounds like: wood, stone, grass or snow.</summary>
    public string Ground { get; set; } = "wood";

    public override void _Ready()
    {
        AddChild(_sprite);
        _sprite.Stepped += () => GameSession.Instance.Sounds.PlayStep(Ground);

        _promptLabel = new Label
        {
            Position = new Vector2(-120, -156),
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

        if (direction != 0)
            _reachLeft = 0;
        if (_reachLeft <= 0)
            _sprite.Animate(new Vector2(direction, 0));
    }

    public void StandStill()
    {
        if (_reachLeft <= 0)
            _sprite.Animate(Vector2.Zero);
    }

    public override void _Process(double delta) => _reachLeft -= (float)delta;

    // Only looks at the key. The room still decides what happens.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_promptLabel.Text == "" || !@event.IsActionPressed("interact"))
            return;

        _reachLeft = ReachSeconds;
        _sprite.Reach();
    }

    public void SetPrompt(string text) => _promptLabel.Text = text;
}