using Godot;

public partial class CustomerNpc : Node2D
{
    private const float WalkSpeed = 120f;
    private const float BarWidth = 40f;
    private const float ExitX = -80f;

    private CharacterSprite _sprite = null!;
    private ColorRect _patienceBar = null!;
    private ColorRect _patienceFill = null!;
    private Label _moodLabel = null!;
    private float _targetX;
    private bool _isLeaving;

    public string CustomerName { get; set; } = "";

    /// <summary>Shown after the name, for example "(pickup)".</summary>
    public string Note { get; set; } = "";

    public override void _Ready()
    {
        _targetX = Position.X;

        _sprite = new CharacterSprite(CharacterLook.For(CustomerName), inTown: false);
        AddChild(_sprite);

        _patienceBar = CreateRect(new Vector2(-BarWidth / 2, -112), new Vector2(BarWidth, 6), new Color(0, 0, 0, 0.6f));
        AddChild(_patienceBar);

        _patienceFill = CreateRect(Vector2.Zero, new Vector2(BarWidth, 6), Colors.Green);
        _patienceBar.AddChild(_patienceFill);

        var nameLabel = new Label
        {
            Text = $"{CustomerName} {Note}".Trim(),
            Position = new Vector2(-100, -144),
            Size = new Vector2(200, 20),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        nameLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(12));
        UiFactory.AddOutline(nameLabel);
        AddChild(nameLabel);

        _moodLabel = new Label { Position = new Vector2(28, -112), Visible = false };
        _moodLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(20));
        AddChild(_moodLabel);
    }

    public override void _Process(double delta)
    {
        var x = Mathf.MoveToward(Position.X, _targetX, WalkSpeed * (float)delta);
        _sprite.Animate(new Vector2(x - Position.X, 0), delta);
        Position = new Vector2(x, Position.Y);

        if (_isLeaving && Mathf.IsEqualApprox(x, _targetX))
            QueueFree();
    }

    public void MoveTo(float x)
    {
        if (!_isLeaving)
            _targetX = x;
    }

    public void SetPatience(float ratio)
    {
        ratio = Mathf.Clamp(ratio, 0f, 1f);
        _patienceFill.Size = new Vector2(BarWidth * ratio, 6);
        _patienceFill.Color = Colors.Red.Lerp(Colors.Green, ratio);
    }

    public void GoToCounter(float x)
    {
        _patienceBar.Visible = false;
        MoveTo(x);
    }

    public void Leave(bool happy)
    {
        _patienceBar.Visible = false;
        _moodLabel.Text = happy ? ":)" : ":(";
        _moodLabel.Modulate = happy ? Colors.LightGreen : Colors.Salmon;
        _moodLabel.Visible = true;
        _targetX = ExitX;
        _isLeaving = true;
    }

    public bool ContainsPoint(Vector2 point) =>
        new Rect2(Position + new Vector2(-20, -90), new Vector2(40, 90)).HasPoint(point);

    private static ColorRect CreateRect(Vector2 position, Vector2 size, Color color) => new()
    {
        Position = position,
        Size = size,
        Color = color,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };
}