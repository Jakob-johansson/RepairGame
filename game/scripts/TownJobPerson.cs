using System;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Town;

/// <summary>
/// Somebody in town who needs the player: they want to hand over a phone, or are waiting to get it back.
/// The bubble above their head says why, so they can be told from everybody who is only out for a walk.
/// </summary>
public partial class TownJobPerson : Node2D
{
    // The bubble is lower for somebody on a chair.
    private const float SittingDown = 26f;

    private readonly CharacterSprite _sprite;
    private readonly SpeechBubble _bubble = new();
    private bool _isHappy;

    /// <summary>What they ask for in the street, until the player says yes.</summary>
    public TownOffer? Offer { get; private set; }

    /// <summary>What the player has promised them, or null.</summary>
    public TownJob? Job { get; private set; }

    public string PersonName { get; }

    // Godot needs a constructor without parameters.
    public TownJobPerson() : this("stranger", new CharacterSprite(), null, null) { }

    public TownJobPerson(TownOffer offer, CharacterSprite sprite) : this(offer.Person, sprite, offer, null) { }
    public TownJobPerson(TownJob job, CharacterSprite sprite) : this(job.Person, sprite, null, job) { }

    private TownJobPerson(string name, CharacterSprite sprite, TownOffer? offer, TownJob? job)
    {
        (PersonName, _sprite, Offer, Job) = (name, sprite, offer, job);
    }

    public override void _Ready()
    {
        AddChild(_sprite);
        _bubble.Position = new Vector2(0, _sprite.IsSitting ? SittingDown : 0);
        PlayerCharacter.AddAboveHead(this).AddChild(_bubble);
        Refresh();
    }

    /// <summary>The player has the phone now.</summary>
    public void SetJob(TownJob job)
    {
        (Offer, Job) = (null, job);
        Refresh();
    }

    /// <summary>They got it back, and stay for a while to look at it.</summary>
    public void Thank()
    {
        (Offer, Job, _isHappy) = (null, null, true);
        Refresh();
    }

    private void Refresh()
    {
        _bubble.Visible = true;
        if (_isHappy)
            _bubble.ShowMood(happy: true);
        else if (Job is { IsReady: true })
            _bubble.Show(CustomerWish.Pickup);
        else if (Offer?.Request is { Part: { } part } request)
            _bubble.Show(CustomerWishes.Of(part, request.Fault));
        else if (Job is { IsPickedUp: false, IsLost: false } waiting)
            _bubble.Show(CustomerWishes.Of(waiting.Job));
        else
            _bubble.Visible = false;
    }
}

/// <summary>A phone that somebody has dropped. It glitters now and then, so it can be found by looking.</summary>
public partial class LostPhone : Node2D
{
    private const double SecondsPerGlint = 1.7;

    private readonly PixelCanvas _glint = new();
    private readonly string _modelId;
    private double _time;
    private int _shown = -1;

    // Godot needs a constructor without parameters.
    public LostPhone() : this("") { }
    public LostPhone(string modelId) => _modelId = modelId;

    public override void _Ready()
    {
        AddChild(new PixelCanvas().Ellipse(0, 0, 16, 4, new Color(0, 0, 0, 0.3f)));
        if (ArtStyle.Find($"phones/{_modelId}/icon_small") is { } icon)
            AddChild(new Sprite2D
            {
                Texture = icon, Position = new Vector2(0, -6), RotationDegrees = 90, Scale = Vector2.One * PixelCanvas.Pixel,
                TextureFilter = TextureFilterEnum.Nearest
            });
        AddChild(_glint);
    }

    // A star that opens and closes in four steps, and then a pause.
    public override void _Process(double delta)
    {
        _time += delta;
        var step = (int)(_time % SecondsPerGlint / 0.09);
        if (step == _shown)
            return;

        _shown = step;
        _glint.Clear();
        var size = step switch { 0 or 4 => 1, 1 or 3 => 2, 2 => 3, _ => 0 };
        for (var i = 0; i < size; i++)
        {
            var light = new Color(1, 1, 0.92f, 1f - i * 0.25f);
            _glint.Rect(6 + i * 2, -16, 2, 2, light).Rect(6 - i * 2, -16, 2, 2, light).Rect(6, -16 + i * 2, 2, 2, light).Rect(6, -16 - i * 2, 2, 2, light);
        }
    }
}
