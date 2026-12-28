using System.Collections.Generic;
using Godot;
using RepairGame.Core.Story;

/// <summary>
/// Golfen or Balder. The cat sits, washes, naps and stretches by itself, and walks, runs and jumps when somebody (usually <see cref="RoomCats"/>) asks.
/// Its paws are at the position of the node. The sheets are made by tools/modern_art/cats.py, and everybody in them looks to the left.
/// </summary>
public partial class CatSprite : Node2D
{
    private const int FrameWidth = 28;
    private const int FrameHeight = 22;
    private const float PawsAt = 12;

    private const float WalkSpeed = 64;
    private const float RunSpeed = 250;
    private const float JumpSeconds = 0.38f;
    private const float JumpHeight = 22;
    private const float NoticeRange = 130;

    // The order in the sheet.
    private const int Sits = 0, Blinks = 1, FlicksTail = 2, Washes = 3, Sleeps = 5, Walks = 7, Runs = 11, Stretches = 13;

    private enum Doing
    {
        Sitting,
        Washing,
        Sleeping,
        Stretching,
        Purring
    }

    private readonly record struct Step(Vector2 To, bool IsJump, bool IsRun);

    private readonly bool _isLazy;
    private readonly Texture2D? _sheet;
    private readonly Queue<Step> _way = new();
    private readonly PixelCanvas _shadow = new();
    private Vector2 _from;
    private float _jumped;
    private Doing _doing;
    private float _left;
    private float _time;
    private int _frame;
    private bool _looksRight;

    public CatSprite(Cat cat)
    {
        Who = cat;
        _isLazy = cat.Name == "Balder";
        _sheet = ArtStyle.Find($"characters/{cat.Name.ToLowerInvariant()}");
        _looksRight = _isLazy;
        _time = GD.Randf() * 10;
        _left = 2 + GD.Randf() * 4;
        _shadow.Ellipse(0, -1, 18, 4, new Color(0, 0, 0, 0.28f));
        _shadow.ShowBehindParent = true;
        AddChild(_shadow);
        TextureFilter = TextureFilterEnum.Nearest;
    }

    public Cat Who { get; }
    public bool IsMoving => _way.Count > 0;
    public bool IsPurring => _doing == Doing.Purring;

    /// <summary>A place to sleep, like the bed. On the floor a cat mostly sits.</summary>
    public bool IsComfortable { get; set; }

    /// <summary>For places where the cat has to stay awake.</summary>
    public bool IsAlert { get; set; }

    public void WalkTo(Vector2 place, bool runs = false) => _way.Enqueue(new Step(place, false, runs));
    public void JumpTo(Vector2 place) => _way.Enqueue(new Step(place, true, false));

    public void Nap() => Start(Doing.Sleeping, 20 + GD.Randf() * 30);
    public void Purr() => Start(Doing.Purring, 3.4f);

    public void LookAt(float x)
    {
        if (Mathf.Abs(x - Position.X) > 6)
            _looksRight = x > Position.X;
    }

    /// <summary>Turns to somebody who comes close, unless there is something better to do.</summary>
    public void Notice(float x)
    {
        if (!IsMoving && _doing == Doing.Sitting && Mathf.Abs(x - Position.X) < NoticeRange)
            LookAt(x);
    }

    private void Start(Doing what, float seconds) => (_doing, _left) = (what, seconds);

    public override void _Process(double delta)
    {
        _time += (float)delta;
        if (IsMoving)
            Move((float)delta);
        else
            Rest((float)delta);

        _shadow.Visible = _jumped <= 0;
        QueueRedraw();
    }

    // --- On its way ---

    private void Move(float delta)
    {
        var step = _way.Peek();
        if (Mathf.Abs(step.To.X - Position.X) > 1)
            _looksRight = step.To.X > Position.X;

        if (step.IsJump)
        {
            if (_jumped <= 0)
                _from = Position;
            _jumped += delta / JumpSeconds;
            var at = Mathf.Min(_jumped, 1);
            Position = _from.Lerp(step.To, at) + new Vector2(0, -Mathf.Sin(at * Mathf.Pi) * JumpHeight);
            _frame = Runs;
            if (_jumped < 1)
                return;
            _jumped = 0;
        }
        else
        {
            Position = Position.MoveToward(step.To, (step.IsRun ? RunSpeed : WalkSpeed) * delta);
            _frame = step.IsRun ? Runs + (int)(_time * 9) % 2 : Walks + (int)(_time * 7) % 4;
            if (Position.DistanceTo(step.To) > 0.5f)
                return;
        }

        Position = step.To;
        _way.Dequeue();
        if (!IsMoving)
            Start(Doing.Sitting, 2 + GD.Randf() * 4);
    }

    // --- At rest ---

    private void Rest(float delta)
    {
        _left -= delta;
        if (_left <= 0)
            FindSomethingToDo();

        var beat = _time % 5.2f;
        _frame = _doing switch
        {
            Doing.Washing => Washes + (int)(_time * 4) % 2,
            Doing.Sleeping => Sleeps + (int)(_time * 0.7f) % 2,
            Doing.Stretching => Stretches + (int)(_time * 5) % 2,
            Doing.Purring => Blinks,
            _ when beat < 0.16f => Blinks,
            _ when beat is > 2.2f and < 2.7f or > 3f and < 3.4f => FlicksTail,
            _ => Sits
        };
    }

    private void FindSomethingToDo()
    {
        // Nobody gets up without stretching first.
        if (_doing == Doing.Sleeping)
        {
            Start(Doing.Stretching, 1.4f);
            return;
        }

        var roll = GD.Randf();
        var sleepy = (_isLazy ? 0.35f : 0.15f) + (IsComfortable ? 0.4f : 0);
        if (roll < sleepy && !IsAlert)
            Nap();
        else if (roll < sleepy + 0.25f)
            Start(Doing.Washing, 2.5f + GD.Randf() * 3);
        else
            Start(Doing.Sitting, 4 + GD.Randf() * 6);
    }

    public override void _Draw()
    {
        const int pixel = PixelCanvas.Pixel;
        var trembles = _doing == Doing.Purring && !IsMoving && (int)(_time * 12) % 2 == 0 ? 1 : 0;
        var corner = new Vector2(-PawsAt * pixel + trembles, -FrameHeight * pixel);
        DrawSetTransform(Vector2.Zero, 0, new Vector2(_looksRight ? -1 : 1, 1));

        if (_sheet is null)
            DrawRect(new Rect2(-14, -20, 28, 20), new Color("#8a7a6c"));
        else
            DrawTextureRectRegion(_sheet, new Rect2(corner, new Vector2(FrameWidth, FrameHeight) * pixel),
                new Rect2(_frame * FrameWidth, 0, FrameWidth, FrameHeight));
    }
}
