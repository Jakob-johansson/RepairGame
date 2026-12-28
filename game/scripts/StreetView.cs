using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>
/// What all parts of town have in common: walking around, places to press E at, houses, walls and light.
/// Each district builds its own street on top of this. Time stands still here.
/// </summary>
public abstract partial class StreetView : Node2D, IWalkable
{
    private const float SpotRange = 56f;

    // Somebody who stops for the player keeps a little distance, see Passerby.
    private const float TalkRange = 74f;

    /// <summary>A place where the player can press E, or somebody who walks around.</summary>
    /// <param name="Find">Where it is right now.</param>
    /// <param name="IsPasserby">Doors and everything else come first, so nobody can walk in between.</param>
    private sealed record Spot(string Name, Func<Vector2> Find, Action Run, bool IsPasserby = false)
    {
        public Vector2 Position => Find();
    }

    private readonly List<Spot> _spots = new();
    private readonly List<Control> _panels = new();

    private readonly Node2D _glows = new();

    private StaticBody2D _walls = null!;
    private TownPlayer _player = null!;
    private Label _prompt = null!;

    protected static GameSession Session => GameSession.Instance;
    protected static bool IsEvening => TownHours.IsEvening(Session.Day);

    protected abstract Vector2 WorldSize { get; }
    protected abstract Vector2 StartPosition { get; }
    protected abstract string Hint { get; }

    /// <summary>Things in the street. Whoever stands further down the screen is drawn in front.</summary>
    protected Node2D Sorted { get; private set; } = null!;
    protected GameHud Hud { get; private set; } = null!;
    protected DialogueBox DialogueBox { get; private set; } = null!;

    /// <summary>Ground, houses, walls, light and things in the street.</summary>
    protected abstract void BuildStreet();

    /// <summary>Panels and places to press E at. The HUD exists now.</summary>
    protected abstract void BuildPlaces();

    public override void _Ready()
    {
        _walls = new StaticBody2D();
        Sorted = new Node2D { YSortEnabled = true };

        // The picture of the street already has the right light, so only people and loose things are tinted.
        if (IsEvening)
            Sorted.Modulate = new Color("#b9aad2");

        BuildStreet();

        AddChild(_walls);
        AddChild(Sorted);
        AddChild(_glows);

        _player = new TownPlayer { Position = StartPosition };
        Sorted.AddChild(_player);

        BuildCamera();
        BuildHud();
        BuildPlaces();
        Hud.Refresh(Hint);
    }

    public bool CanWalk => !DialogueBox.Visible && !_panels.Any(p => p.Visible) && !Session.IsTransitioning;

    public override void _PhysicsProcess(double delta)
    {
        var canWalk = CanWalk;
        var direction = canWalk ? Input.GetVector("move_left", "move_right", "move_up", "move_down") : Vector2.Zero;
        _player.Walk(direction);

        var spot = canWalk ? NearestSpot() : null;
        _prompt.Text = spot is null ? "" : $"[{Keys.NameOf("interact")}] {spot.Name}";
        _prompt.Position = _player.Position + new Vector2(-150, -150);
        Hud.Refresh(Hint);
        CallOut();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Session.IsTransitioning)
            return;

        var isInteract = @event.IsActionPressed("interact");
        if (!isInteract && !@event.IsActionPressed("cancel"))
            return;

        if (_panels.FirstOrDefault(p => p.Visible) is { } open)
            open.Visible = false;
        else if (isInteract)
            NearestSpot()?.Run();
        else
            return; // Nothing to close, so Esc opens the menu.

        GetViewport().SetInputAsHandled();
    }

    private Spot? NearestSpot() => _spots
        .Where(s => s.Position.DistanceTo(_player.Position) <= (s.IsPasserby ? TalkRange : SpotRange))
        .OrderBy(s => s.IsPasserby)
        .ThenBy(s => s.Position.DistanceTo(_player.Position))
        .FirstOrDefault();

    // --- For the districts ---

    protected void AddSpot(string name, Vector2 position, Action run) => _spots.Add(new Spot(name, () => position, run));

    /// <summary>A place that only has something to say.</summary>
    protected void AddClosedPlace(string name, Vector2 position, string message) =>
        AddSpot(name, position, () => Session.Say(message));

    /// <summary>Something the town has paid for together. The first time somebody else is there too.</summary>
    protected void TalkAtProject(string id, string message)
    {
        if (Session.Dialogues.FindById(TownProjects.Get(id).Dialogue, Session.SeenDialogues) is { } dialogue)
            DialogueBox.Open(dialogue);
        else
            Session.Say(message);
    }

    /// <summary>A panel that is closed with E or Esc. The player stands still while it's open.</summary>
    protected T AddPanel<T>(T panel) where T : Control
    {
        Hud.AddChild(panel);
        _panels.Add(panel);
        panel.AddToGroup(UiFactory.PanelGroup);
        return panel;
    }

    protected static void GoTo(string scene, string arrivalPoint)
    {
        Session.Message = "";
        Session.ChangeScene(scene, arrivalPoint);
    }

    /// <summary>An invisible wall. Turn on Debug > Visible Collision Shapes in Godot to see them.</summary>
    protected void Block(float left, float top, float right, float bottom) => _walls.AddChild(new CollisionShape2D
    {
        Shape = new RectangleShape2D { Size = new Vector2(right - left, bottom - top) },
        Position = new Vector2((left + right) / 2, (top + bottom) / 2)
    });

    /// <summary>A street lamp, with light around it in the evening.</summary>
    protected void AddLamp(float x, float y)
    {
        Sorted.AddChild(TownArt.Create("lamp", new Vector2(x, y)));
        Block(x - 8, y - 10, x + 8, y + 2);
        AddGlow(new Vector2(x, y - 146), 2.2f);
    }

    /// <summary>The big tree with lights. It stands in the way, like a real one.</summary>
    protected void AddChristmasTree(Vector2 position)
    {
        Sorted.AddChild(TownArt.Create("christmas_tree", position));
        Block(position.X - 40, position.Y - 24, position.X + 40, position.Y);
        AddGlow(position + new Vector2(0, -110), 3f);
    }

    /// <summary>Warm light. Only shown in the evening.</summary>
    protected void AddGlow(Vector2 position, float scale)
    {
        if (!IsEvening)
            return;

        _glows.AddChild(UiFactory.CreateGlow(position, Vector2.One * scale * 0.6f, 0.2f));
    }

    /// <summary>The whole street as one picture.</summary>
    protected void AddStreetPicture(string name) => ArtStyle.AddPicture(
        this, SeasonLook.PictureName($"town/{name}_{(IsEvening ? "evening" : "day")}"), new Rect2(Vector2.Zero, WorldSize));

    protected void AddPerson(string name, Vector2 position) =>
        Sorted.AddChild(new CharacterSprite(name, turns: true) { Position = position, LooksAround = true, Notices = FindPlayer });

    // The player comes last into the street, so everybody else has to ask every time.
    private Vector2 FindPlayer() => _player?.Position ?? Vector2.Inf;

    // --- Life in the street ---

    /// <summary>People on their way somewhere. The first two of them stand and talk instead, unless it rains.</summary>
    protected void AddPassersby(IReadOnlyList<string> people, Vector2 chat, params WayPoint[][] ways)
    {
        var isTalking = people.Count > 1 && !Weather.IsRainy(Session.DayNumber);
        var walkers = isTalking ? people.Skip(2) : people;
        foreach (var (name, way) in walkers.Zip(ways))
        {
            var walker = new Passerby(name, way, FindPlayer, seed: name.GetHashCode());
            Sorted.AddChild(walker);
            AddTalk(name, () => walker.Visible ? walker.Position : Vector2.Inf, () => walker.Listen(FindPlayer));
        }

        if (!isTalking)
            return;

        var pair = new Chat(people[0], people[1]) { Position = chat };
        Sorted.AddChild(pair);
        for (var i = 0; i < 2; i++)
        {
            var who = i;
            AddTalk(people[who], () => pair.PlaceOf(who), () => pair.Listen(who, FindPlayer));
        }
    }

    // They stop what they are doing, turn to the player and say something.
    private void AddTalk(string name, Func<Vector2> find, Action listen) => _spots.Add(new Spot(name, find, () =>
    {
        listen();
        SmallTalk(name);
    }, IsPasserby: true));

    private static void SmallTalk(string person) => Session.Say(
        Session.Day.ChatWith(person) is { } words ? $"{person}: \"{words}\"" : $"{person} nods. You have already talked today.");

    /// <summary>Birds are asleep in the evening, and don't like rain.</summary>
    protected void AddSparrows(params Vector2[] places)
    {
        if (IsEvening || Weather.IsRainy(Session.DayNumber))
            return;

        for (var i = 0; i < places.Length; i++)
            Sorted.AddChild(new Sparrow(FindPlayer, seed: i) { Position = places[i] });
    }

    /// <summary>Smoke from a chimney, in the same square pixels as everything else.</summary>
    protected void AddSmoke(float x, float y)
    {
        var fade = new Gradient { Offsets = [0f, 0.2f, 1f], Colors = [new Color(1, 1, 1, 0), Colors.White, new Color(1, 1, 1, 0)] };
        AddChild(new CpuParticles2D
        {
            Position = new Vector2(x, y),
            Amount = 9,
            Lifetime = 5,
            Preprocess = 5,
            Direction = new Vector2(0.35f, -1),
            Spread = 12,
            Gravity = new Vector2(3, 0),
            InitialVelocityMin = 12,
            InitialVelocityMax = 20,
            ScaleAmountMin = 6,
            ScaleAmountMax = 12,
            Color = new Color(IsEvening ? "#8a7a9c" : "#e8e4f0", 0.55f),
            ColorRamp = fade
        });
    }

    /// <summary>Whoever is here today according to their habits, with somebody to talk to if there is one.</summary>
    protected void AddTownsperson(TownPlace place, Vector2 position)
    {
        // The last evening of the year they are all in the main street.
        if (YearEnd.IsLastEvening(Session.Day) || Townspeople.FindAt(place, Session.DayNumber, IsEvening) is not { } person)
            return;

        AddPerson(person, position);
        AddSpot(person, position + new Vector2(0, 14), () =>
        {
            if (Session.FindTownDialogue(person, place) is { } dialogue)
                DialogueBox.Open(dialogue);
            else
                SmallTalk(person);
        });
    }

    // --- People who need the player ---

    private const float CallDistance = 230f;

    private TownJobPanel? _jobPanel;
    private TownJobPerson? _caller;

    private TownJobPanel JobPanel => _jobPanel ??= AddPanel(new TownJobPanel());

    /// <summary>Everybody who waits for the player here, and what has been lost here.</summary>
    protected void AddTownJobs(MeetingPlace place, Vector2[] people, Vector2[] lost)
    {
        foreach (var (job, position) in Session.Day.WaitingAt(place).Zip(people))
            AddJobPerson(new TownJobPerson(job, CreateWaiting(job.Person)), position);

        foreach (var job in Session.Day.LostAt(place))
        {
            // Always the same place for the same promise, so it doesn't move when the player comes back.
            var position = lost[job.DueDay % lost.Length];
            var phone = new LostPhone(job.Model.Id) { Position = position };
            Sorted.AddChild(phone);
            AddSpot("Something glitters", position, () =>
            {
                TownJobPanel.Find(job);
                phone.QueueFree();
                _spots.RemoveAll(s => s.Position == position);
            });
        }
    }

    /// <summary>Somebody with a phone in their hand who has been waiting for the player to come out.</summary>
    protected void AddStreetOffer(Vector2 position)
    {
        if (Session.Day.StreetOffer is not { } offer)
            return;

        _caller = new TownJobPerson(offer, CreateWaiting(offer.Person));
        AddJobPerson(_caller, position);
    }

    private CharacterSprite CreateWaiting(string name) => new(name, turns: true) { LooksAround = true, Notices = FindPlayer };

    private void AddJobPerson(TownJobPerson person, Vector2 position)
    {
        person.Position = position;
        Sorted.AddChild(person);
        AddSpot(person.PersonName, position + new Vector2(0, 14), () => JobPanel.TalkTo(person));
    }

    // Once each time the player comes out, as soon as they are close enough to hear it.
    private void CallOut()
    {
        if (_caller is not { Offer: not null } caller || !CanWalk || caller.Position.DistanceTo(_player.Position) > CallDistance)
            return;

        _caller = null;
        Session.Say($"\"Excuse me! Are you the one with the repair shop?\" {caller.PersonName} waves at you.");
    }

    // --- The same everywhere ---

    private void BuildCamera()
    {
        // The limits leave room for the dark bars of the HUD at the top and the bottom.
        _player.AddChild(new Camera2D
        {
            LimitLeft = 0,
            LimitRight = (int)WorldSize.X,
            LimitTop = -80,
            LimitBottom = (int)WorldSize.Y - 20,
            PositionSmoothingEnabled = true,
            PositionSmoothingSpeed = 8f
        });
    }

    private void BuildHud()
    {
        // On a layer of its own, so it stays in place on the screen while the camera moves.
        if (SeasonLook.CreateWeather() is { } weather)
        {
            var sky = new CanvasLayer { Layer = 0 };
            sky.AddChild(weather);
            AddChild(sky);
        }

        // The prompt floats above everything in the street, and isn't darkened by the evening.
        var promptLayer = new CanvasLayer { Layer = 0, FollowViewportEnabled = true };
        AddChild(promptLayer);
        _prompt = UiFactory.CreateLabel();
        _prompt.Size = new Vector2(300, 32);
        _prompt.HorizontalAlignment = HorizontalAlignment.Center;
        UiFactory.AddOutline(_prompt);
        promptLayer.AddChild(_prompt);

        Hud = new GameHud { HasBar = true };
        AddChild(Hud);

        DialogueBox = new DialogueBox();
        Hud.AddChild(DialogueBox);
    }
}
