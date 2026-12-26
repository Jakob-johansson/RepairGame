using Godot;
using RepairGame.Core.Days;

public partial class CustomerNpc : Node2D
{
    private const float WalkSpeed = 110f;
    private const float BarWidth = 40f;
    private const float FadeSeconds = 0.35f;

    /// <summary>On the mat inside the front door.</summary>
    public static readonly Vector2 Door = new(52, 304);

    private CharacterSprite _sprite = null!;
    private ColorRect _patienceBar = null!;
    private ColorRect _patienceFill = null!;
    private SpeechBubble _bubble = null!;
    private Label _nameLabel = null!;
    private Vector2 _target;
    private Facing _rest;
    private bool _isLeaving;

    public string CustomerName { get; set; } = "";

    /// <summary>Null for somebody who only wants to talk.</summary>
    public CustomerWish? Wish { get; set; }

    public override void _Ready()
    {
        _target = Position;

        _sprite = new CharacterSprite(CustomerName, turns: true);
        AddChild(_sprite);
        var above = PlayerCharacter.AddAboveHead(this);

        _patienceBar = CreateRect(new Vector2(-BarWidth / 2, -6), new Vector2(BarWidth, 6), new Color(0, 0, 0, 0.6f));
        above.AddChild(_patienceBar);

        _patienceFill = CreateRect(Vector2.Zero, new Vector2(BarWidth, 6), Colors.Green);
        _patienceBar.AddChild(_patienceFill);

        _nameLabel = new Label
        {
            Text = CustomerName,
            Position = new Vector2(-100, -40),
            Size = new Vector2(200, 20),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _nameLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(12));
        UiFactory.AddOutline(_nameLabel);
        above.AddChild(_nameLabel);

        _bubble = new SpeechBubble { Position = new Vector2(0, -36) };
        if (Wish is { } wish)
            _bubble.Show(wish);
        above.AddChild(_bubble);

        // Whoever comes in through the door shows up on the mat.
        if (Position == Door)
            Fade(from: 0, to: 1);
    }

    public override void _Process(double delta)
    {
        var isWalking = Position != _target;
        var step = Position.MoveToward(_target, WalkSpeed * (float)delta) - Position;
        Position += step;

        // The floor is only seen a little from above, so a step to the side counts more than one inwards.
        _sprite.Animate(Mathf.Abs(step.X) > 0.01f ? new Vector2(step.X, 0) : step);
        if (!isWalking && !_isLeaving)
            _sprite.Face(_rest);
    }

    /// <param name="rest">Where they look when they are there.</param>
    public void MoveTo(Vector2 place, Facing rest)
    {
        if (_isLeaving)
            return;

        _target = place;
        _rest = rest;
    }

    public void SetPatience(float ratio)
    {
        ratio = Mathf.Clamp(ratio, 0f, 1f);
        _patienceFill.Size = new Vector2(BarWidth * ratio, 6);
        _patienceFill.Color = Colors.Red.Lerp(Colors.Green, ratio);
    }

    /// <summary>In a crowd the names would be written on top of each other.</summary>
    public void ShowName(bool isShown) => _nameLabel.Visible = isShown;

    public void HidePatience() => _patienceBar.Visible = false;

    public void Leave(bool happy)
    {
        _patienceBar.Visible = false;
        _bubble.ShowMood(happy);
        _target = Door;
        _isLeaving = true;

        // Gone just as they reach the door.
        var tween = CreateTween();
        tween.TweenInterval(Mathf.Max(0, Position.DistanceTo(Door) / WalkSpeed - FadeSeconds));
        tween.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    private void Fade(float from, float to)
    {
        Modulate = new Color(1, 1, 1, from);
        CreateTween().TweenProperty(this, "modulate:a", to, FadeSeconds);
    }

    private static ColorRect CreateRect(Vector2 position, Vector2 size, Color color) => new()
    {
        Position = position,
        Size = size,
        Color = color,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };
}