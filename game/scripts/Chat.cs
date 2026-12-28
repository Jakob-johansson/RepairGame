using System;
using Godot;

/// <summary>Two people who stand and talk. The bubble goes back and forth between them. The player can interrupt them.</summary>
public partial class Chat : Node2D
{
    private const float Distance = 56f;
    private const float SecondsPerTurn = 2.6f;

    private readonly PixelCanvas _bubble = new();
    private readonly string _left, _right;
    private double _time;
    private int _shown = -1;
    private float _listening;
    private readonly CharacterSprite[] _people = new CharacterSprite[2];

    // Godot needs a constructor without parameters.
    public Chat() : this("stranger", "stranger") { }

    public Chat(string left, string right) => (_left, _right) = (left, right);

    public override void _Ready()
    {
        _people[0] = AddPerson(_left, -Distance / 2);
        _people[1] = AddPerson(_right, Distance / 2);
        FaceEachOther();
        AddChild(_bubble);
    }

    /// <summary>Where one of them stands in the street: 0 is the left one, 1 the right one.</summary>
    public Vector2 PlaceOf(int who) => Position + new Vector2(who == 0 ? -Distance / 2 : Distance / 2, 0);

    /// <summary>One of them turns to the player for a while, and the other one waits.</summary>
    public void Listen(int who, Func<Vector2> findSpeaker)
    {
        FaceEachOther();
        _listening = Passerby.SecondsToTalk;
        _people[who].LookTowards(findSpeaker() - PlaceOf(who));
        _bubble.Clear();
        _shown = -1;
    }

    private void FaceEachOther()
    {
        _people[0].LookTowards(Vector2.Right);
        _people[1].LookTowards(Vector2.Left);
    }

    public override void _Process(double delta)
    {
        if (_listening > 0)
        {
            _listening -= (float)delta;
            if (_listening <= 0)
                FaceEachOther();
            return;
        }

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

    private CharacterSprite AddPerson(string name, float x)
    {
        var person = new CharacterSprite(name, turns: true) { Position = new Vector2(x, 0) };
        AddChild(person);
        return person;
    }
}
