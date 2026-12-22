using Godot;

public partial class CustomerNpc : Node2D
{
    private const float WalkSpeed = 120f;
    private const float BarWidth = 40f;
    private const float ExitX = -80f;

    private static readonly Color[] ShirtColors =
    {
       new("#4f7cac"), new("#c0504d"), new("#9bbb59"), new("#8064a2"), new("#f79646")
    };

    private ColorRect _patienceBar = null!;
    private ColorRect _patienceFill = null!;
    private Label _moodLabel = null!;
    private float _targetX;
    private bool _isLeaving;

    public string CustomerName { get; set; } = "";

    public override void _Ready()
    {
        _targetX = Position.X;

        var shirt = ShirtColors[GD.RandRange(0, ShirtColors.Length - 1)];
        AddChild(CreateRect(new Vector2(-15, -60), new Vector2(30, 60), shirt));
        AddChild(CreateRect(new Vector2(-12, -86), new Vector2(24, 24), new Color("#e0b48a")));

        _patienceBar = CreateRect(new Vector2(-BarWidth / 2, -100), new Vector2(BarWidth, 6), new Color(0, 0, 0, 0.6f));
        AddChild(_patienceBar);

        _patienceFill = CreateRect(Vector2.Zero, new Vector2(BarWidth, 6), Colors.Green);
        _patienceBar.AddChild(_patienceFill);

        var nameLabel = new Label
        {
            Text = CustomerName,
            Position = new Vector2(-100, -126),
            Size = new Vector2(200, 20),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        nameLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(12));
        AddChild(nameLabel);

        _moodLabel = new Label { Position = new Vector2(14, -112), Visible = false };
        _moodLabel.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(20));
        AddChild(_moodLabel);
    }

    public override void _Process(double delta)
    {
        var x = Mathf.MoveToward(Position.X, _targetX, WalkSpeed * (float)delta);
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