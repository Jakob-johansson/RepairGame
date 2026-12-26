using Godot;

public partial class PlayerCharacter : Node2D
{
    private const float ReachSeconds = 0.3f;
    private const float SecondsUntilTurning = 0.12f;

    private readonly CharacterSprite _sprite = new(CharacterArt.Player, turns: true);

    private Label _promptLabel = null!;
    private float _reachLeft;
    private float _stoodStill = 1;

    /// <summary>What the floor sounds like: wood, stone, grass or snow.</summary>
    public string Ground { get; set; } = "wood";

    public float WalkSpeed { get; set; } = 170f;

    /// <summary>Where the player turns after stopping. Null means the same way as they walked.</summary>
    public Facing? Rest { get; set; }

    public override void _Ready()
    {
        AddChild(_sprite);
        _sprite.LookTowards(Vector2.Right);
        _sprite.Stepped += () => GameSession.Instance.Sounds.PlayStep(Ground);

        _promptLabel = new Label
        {
            Position = new Vector2(-120, -24),
            Size = new Vector2(240, 20),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _promptLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(14));
        UiFactory.AddOutline(_promptLabel);
        AddAboveHead(this).AddChild(_promptLabel);
    }

    /// <summary>A place for text above somebody's head. The rooms are scaled up, but the letters are only sharp in their own size.</summary>
    public static Node2D AddAboveHead(Node2D person)
    {
        var place = new Node2D { Position = new Vector2(0, -132), Scale = Vector2.One / person.GlobalScale };
        person.AddChild(place);
        return place;
    }

    public void Walk(float direction, float delta, float minX, float maxX)
    {
        var x = Mathf.Clamp(Position.X + direction * WalkSpeed * delta, minX, maxX);
        Position = new Vector2(x, Position.Y);

        if (direction == 0)
        {
            StandStill();
            return;
        }

        _reachLeft = 0;
        _stoodStill = 0;
        _sprite.Animate(new Vector2(direction, 0));
    }

    public void StandStill()
    {
        if (_reachLeft > 0)
            return;

        _sprite.Animate(Vector2.Zero);
        if (Rest is { } facing && _stoodStill > SecondsUntilTurning)
            _sprite.Face(facing);
    }

    public override void _Process(double delta)
    {
        _reachLeft -= (float)delta;
        _stoodStill += (float)delta;

        // Next to a wall the text moves in a bit, or the end of it would be outside the window.
        var half = _promptLabel.GetMinimumSize().X / 2 + 6;
        var x = GlobalPosition.X;
        _promptLabel.Position = new Vector2(Mathf.Clamp(x, half, GetViewportRect().Size.X - half) - x - _promptLabel.Size.X / 2, _promptLabel.Position.Y);
    }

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
