using Godot;

/// <summary>Two people who stand and talk. The bubble goes back and forth between them. The player can't hear what it's about.</summary>
public partial class Chat : Node2D
{
    private const float Distance = 56f;
    private const float SecondsPerTurn = 2.6f;

    private readonly PixelCanvas _bubble = new();
    private readonly string _left, _right;
    private double _time;
    private int _shown = -1;

    // Godot needs a constructor without parameters.
    public Chat() : this("stranger", "stranger") { }

    public Chat(string left, string right) => (_left, _right) = (left, right);

    public override void _Ready()
    {
        AddPerson(_left, -Distance / 2, Vector2.Right);
        AddPerson(_right, Distance / 2, Vector2.Left);
        AddChild(_bubble);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        // One dot at a time, and then a little silence.
        var step = (int)(_time / SecondsPerTurn * 6) % 12;
        if (step == _shown)
            return;

        _shown = step;
        _bubble.Clear();
        var dots = Mathf.Min(step % 6, 3);
        if (dots == 0 || step % 6 == 5)
            return;

        var x = step < 6 ? -Distance / 2 - 14 : Distance / 2 - 14;
        _bubble.Rect(x + 2, -156, 28, 20, "#2b2440").Rect(x, -154, 32, 16, "#2b2440").Rect(x + 2, -154, 28, 16, "#f4eef8")
            .Rect(x + 12, -138, 6, 4, "#2b2440").Rect(x + 14, -138, 2, 2, "#f4eef8");
        for (var i = 0; i < dots; i++)
            _bubble.Rect(x + 6 + i * 8, -148, 4, 4, "#2b2440");
    }

    private void AddPerson(string name, float x, Vector2 direction)
    {
        var person = new CharacterSprite(name, turns: true) { Position = new Vector2(x, 0) };
        AddChild(person);
        person.LookTowards(direction);
    }
}
