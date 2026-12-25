using Godot;

/// <summary>
/// The player seen from above. A CharacterBody2D stops at walls by itself when it is moved with MoveAndSlide,
/// so the town doesn't need any rules for where you can walk.
/// </summary>
public partial class TownPlayer : CharacterBody2D
{
    private const float WalkSpeed = 170f;

    private readonly CharacterSprite _sprite = new(CharacterArt.Player, inTown: true);

    public override void _Ready()
    {
        // Floating means there is no floor or gravity, which is what you want from above.
        MotionMode = MotionModeEnum.Floating;

        // Only the feet collide, so the head can overlap things behind the player.
        AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(32, 16) },
            Position = new Vector2(0, -8)
        });
        AddChild(_sprite);
        _sprite.Stepped += () => GameSession.Instance.Sounds.PlayStep(SeasonLook.Ground("stone"));
    }

    public void Walk(Vector2 direction, double delta)
    {
        Velocity = direction * WalkSpeed;
        MoveAndSlide();
        _sprite.Animate(direction);
    }
}
