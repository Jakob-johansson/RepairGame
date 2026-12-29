using System;
using Godot;

/// <summary>A place on somebody's way. They can stop there for a while and look at something.</summary>
public sealed record WayPoint(float X, float Y, float Seconds = 0, Facing LooksAt = Facing.Down)
{
    public Vector2 Position => new(X, Y);
}

/// <summary>
/// Somebody who walks through town, stops at a window now and then, and comes back later.
/// They don't bump into the player: they stop and wait until the way is free.
/// </summary>
public partial class Passerby : Node2D
{
    public const float SecondsToTalk = 5f;
    private const float PersonalSpace = 58f;

    private readonly string _name;
    private readonly WayPoint[] _way;
    private readonly Func<Vector2> _findPlayer;
    private readonly Random _random;
    private readonly float _speed;

    private CharacterSprite _sprite = null!;
    private int _next;
    private int _step = 1;
    private float _wait;
    private float _listening;

    // Godot needs a constructor without parameters.
    public Passerby() : this("stranger", [new WayPoint(0, 0), new WayPoint(1, 0)], () => Vector2.Inf, 0) { }

    /// <param name="way">The first and the last place should be out of sight, or at a door.</param>
    public Passerby(string name, WayPoint[] way, Func<Vector2> findPlayer, int seed)
    {
        _name = name;
        _way = way;
        _findPlayer = findPlayer;
        _random = new Random(seed);
        _speed = 62 + _random.Next(28);
    }

    public override void _Ready()
    {
        _sprite = new CharacterSprite(_name, turns: true);
        AddChild(_sprite);

        // Everybody is already somewhere on their way when the player comes out.
        _next = _random.Next(1, _way.Length);
        Position = _way[_next - 1].Position.Lerp(_way[_next].Position, (float)_random.NextDouble());
        if (_random.Next(2) == 0)
            (_step, _next) = (-1, _next - 1);
    }

    /// <summary>Stops where they are and looks at whoever is talking to them, long enough to say something.</summary>
    public void Listen(Func<Vector2> findSpeaker)
    {
        _listening = SecondsToTalk;
        _sprite.Animate(Vector2.Zero);
        _sprite.LookTowards(findSpeaker() - Position);
    }

    public override void _Process(double delta)
    {
        if (_listening > 0)
        {
            _listening -= (float)delta;
            return;
        }

        if (_wait > 0)
        {
            _wait -= (float)delta;
            Visible = _wait <= 0 || !IsAtTheEnd;
            return;
        }

        var goal = _way[_next];
        var direction = Position.DirectionTo(goal.Position);
        var toPlayer = _findPlayer() - Position;
        if (toPlayer.Length() < PersonalSpace && toPlayer.Dot(direction) > 0)
        {
            _sprite.Animate(Vector2.Zero);
            _sprite.LookTowards(toPlayer);
            return;
        }

        Position = Position.MoveToward(goal.Position, _speed * (float)delta);
        _sprite.Animate(direction);
        if (Position == goal.Position)
            Arrive(goal);
    }

    private bool IsAtTheEnd => Position == _way[0].Position || Position == _way[^1].Position;

    private void Arrive(WayPoint place)
    {
        _sprite.Animate(Vector2.Zero);
        if (_next + _step < 0 || _next + _step >= _way.Length)
        {
            _step = -_step;
            _wait = 5 + _random.Next(12);
        }
        else if (place.Seconds > 0 && _random.Next(3) > 0)
        {
            _wait = place.Seconds + _random.Next(3);
            _sprite.Face(place.LooksAt);
        }

        _next += _step;
    }
}
