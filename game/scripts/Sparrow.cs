using System;
using Godot;

/// <summary>A small bird that looks for crumbs. It flies away when the player comes too close, and comes back when it's calm.</summary>
public partial class Sparrow : Node2D
{
    private const float ShyDistance = 95f;
    private const float CalmDistance = 260f;

    private readonly Func<Vector2> _findPlayer;
    private readonly Random _random;
    private readonly PixelCanvas _picture = new();

    private Vector2 _home;
    private Vector2 _flight;
    private float _timer;
    private float _away;
    private int _shown = -1;

    // Godot needs a constructor without parameters.
    public Sparrow() : this(() => Vector2.Inf, 0) { }

    public Sparrow(Func<Vector2> findPlayer, int seed)
    {
        _findPlayer = findPlayer;
        _random = new Random(seed);
    }

    public override void _Ready()
    {
        _home = Position;
        AddChild(_picture);
        ShowPicture(0);
    }

    public override void _Process(double delta)
    {
        _timer -= (float)delta;

        if (_flight != Vector2.Zero)
        {
            Fly((float)delta);
        }
        else if (Position.DistanceTo(_findPlayer()) < ShyDistance)
        {
            var side = Position.X < _findPlayer().X ? -1 : 1;
            _flight = new Vector2(side * (150 + _random.Next(80)), -190 - _random.Next(70));
            _picture.Scale = new Vector2(side, 1);
            _away = 0;
        }
        else if (_timer <= 0)
        {
            PeckOrHop();
        }
    }

    private void Fly(float delta)
    {
        _away += delta;
        if (_away < 3)
        {
            Position += _flight * delta;
            ShowPicture(2 + (int)(_away * 12) % 2);
        }
        else if (_away > 9 && _home.DistanceTo(_findPlayer()) > CalmDistance)
        {
            _flight = Vector2.Zero;
            Position = _home;
            ShowPicture(0);
        }
    }

    private void PeckOrHop()
    {
        _timer = 0.15f + (float)_random.NextDouble() * 0.9f;
        if (_shown == 0 && _random.Next(3) == 0)
        {
            // Never far from home, or they end up in the road.
            var side = Position.X > _home.X + 24 ? -1 : Position.X < _home.X - 24 ? 1 : _random.Next(2) * 2 - 1;
            _picture.Scale = new Vector2(side, 1);
            Position += new Vector2(side * 8, 0);
            return;
        }

        ShowPicture(1 - Mathf.Min(_shown, 1));
    }

    // Standing, pecking, wings up and wings down.
    private void ShowPicture(int picture)
    {
        if (_shown == picture)
            return;

        _shown = picture;
        _picture.Clear();
        if (picture < 2)
            _picture.Rect(-8, -1, 16, 2, new Color(0, 0, 0, 0.25f));

        const string outline = "#241c30", back = "#8a6248", belly = "#d8c4ac", wing = "#5e4238";
        _picture.Rect(-10, -10, 4, 4, outline).Rect(-6, -12, 12, 10, outline).Rect(-4, -10, 8, 4, back).Rect(-4, -6, 8, 2, belly);
        if (picture == 1)
            _picture.Rect(4, -8, 8, 8, outline).Rect(6, -6, 4, 4, back).Rect(10, -2, 2, 2, "#e0a848");
        else
            _picture.Rect(2, -18, 8, 10, outline).Rect(4, -16, 4, 6, back).Rect(6, -14, 2, 2, outline).Rect(10, -14, 2, 2, "#e0a848");

        if (picture < 2)
            _picture.Rect(-2, -8, 4, 2, wing).Rect(-2, -2, 2, 2, outline).Rect(2, -2, 2, 2, outline);
        else if (picture == 2)
            _picture.Rect(-6, -22, 8, 12, outline).Rect(-4, -20, 4, 8, wing);
        else
            _picture.Rect(-6, -8, 8, 10, outline).Rect(-4, -8, 4, 8, wing);
    }
}
