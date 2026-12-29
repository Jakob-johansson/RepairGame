using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Story;

/// <summary>
/// A room seen from the side: walk with A/D, press E at the nearest thing, E or Esc closes panels.
/// Each room adds its picture, the things to do there and a hint.
/// Indoors everything is scaled up, so people look closer than in the street. There a position is the pixel in the picture times two.
/// </summary>
public abstract partial class RoomView : Node2D, IWalkable
{
    /// <summary>How much bigger everything is indoors.</summary>
    public const float Zoom = 1.5f;

    /// <summary>A room indoors, before it is scaled up.</summary>
    public static readonly Vector2 Size = new(768, 380);

    /// <summary>A bit slower than outside, because everything is closer.</summary>
    public const float IndoorSpeed = 150f;

    private readonly List<Interaction> _interactions = new();
    private readonly List<Control> _panels = new();
    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private DialogueBox _dialogueBox = null!;
    private readonly Node2D _behindPlayer = new();
    private readonly Node2D _inFrontOfPlayer = new();

    protected static GameSession Session => GameSession.Instance;

    protected abstract string Hint { get; }
    protected abstract float MinX { get; }
    protected abstract float MaxX { get; }

    protected virtual bool IsIndoors => true;

    /// <summary>Where the feet of the player are.</summary>
    protected virtual float FloorY => 328f;

    /// <summary>Where the player comes in.</summary>
    protected abstract float StartX { get; }

    /// <summary>Shown instead of the player while they do something special, until they move again.</summary>
    protected virtual Node2D? Pose => null;

    /// <summary>Everything behind the player.</summary>
    protected abstract void BuildRoom();

    /// <summary>What the player can do here, and the panels for it.</summary>
    protected abstract void BuildInteractions();

    /// <summary>Things that hide the player's legs, like a counter.</summary>
    protected virtual void BuildInFrontOfPlayer()
    {
    }

    /// <summary>For rooms where the player has to walk around something.</summary>
    protected virtual float FloorAt(float x) => FloorY;

    /// <summary>What it sounds like to walk here: wood, stone, grass or snow.</summary>
    protected virtual string Ground => "wood";

    /// <summary>The light, or the rain.</summary>
    protected virtual void BuildMood() => AddChild(new RoomMood());

    protected bool IsTalking => _dialogueBox.Visible;
    public bool CanWalk => !IsPanelOpen && !Session.IsTransitioning;
    protected bool IsPanelOpen => IsTalking || _panels.Any(p => p.Visible);

    public override void _Ready()
    {
        if (IsIndoors)
            ZoomIn(this);
        BuildRoom();
        AddChild(_behindPlayer);

        _player = new PlayerCharacter { Position = new Vector2(StartX, FloorAt(StartX)), Ground = Ground };
        if (IsIndoors)
            _player.WalkSpeed = IndoorSpeed;
        AddChild(_player);
        BuildInFrontOfPlayer();
        AddChild(_inFrontOfPlayer);
        BuildMood();

        _hud = new GameHud();
        AddChild(_hud);
        BuildInteractions();
        _dialogueBox = new DialogueBox { AtTop = true };
        _hud.AddChild(_dialogueBox);
    }

    /// <summary>Below the bar at the top. The bar and the panels are in a layer of their own, so they keep their size.</summary>
    public static void ZoomIn(Node2D room)
    {
        room.Position = new Vector2(0, 80);
        room.Scale = Vector2.One * Zoom;
    }

    public override void _Process(double delta)
    {
        if (IsPanelOpen || Session.IsTransitioning)
        {
            _player.StandStill();
            _player.SetPrompt("");
        }
        else if (Pose is { Visible: true } pose)
        {
            pose.Visible = Input.GetAxis("move_left", "move_right") == 0;
        }
        else
        {
            _player.Walk(Input.GetAxis("move_left", "move_right"), (float)delta, MinX, MaxX);
            _player.Position = new Vector2(_player.Position.X, FloorAt(_player.Position.X));
            var nearest = Interaction.Nearest(_interactions, _player.Position.X);
            _player.SetPrompt(nearest is null ? "" : $"[{Keys.NameOf("interact")}] {nearest.Name}");
            if (IsIndoors)
                _player.Rest = nearest?.Looks ?? Facing.Down;
        }

        _player.Visible = Pose is not { Visible: true };
        _hud.Refresh(Hint);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        var isInteract = @event.IsActionPressed("interact");
        if (Session.IsTransitioning || !isInteract && !@event.IsActionPressed("cancel"))
            return;

        if (_panels.Any(p => p.Visible))
            ClosePanels();
        else if (Pose is { Visible: true } pose)
            pose.Visible = false;
        else if (isInteract)
            Interaction.Nearest(_interactions, _player.Position.X)?.Run();
        else
            return; // Nothing to close, so Esc opens the menu.

        GetViewport().SetInputAsHandled();
    }

    // --- For the rooms ---

    protected void Open(Dialogue dialogue, Action? after = null) => _dialogueBox.Open(dialogue, after);

    /// <summary>Opens a dialogue that is only said once. False if the player has already seen it.</summary>
    protected bool TryOpen(string dialogueId, Action? after = null)
    {
        if (Session.Dialogues.FindById(dialogueId, Session.SeenDialogues) is not { } dialogue)
            return false;

        Open(dialogue, after);
        return true;
    }

    protected void AddInteraction(string name, float x, Action run, Facing looks = Facing.Up) =>
        _interactions.Add(new Interaction(name, x, run, looks));

    protected void RemoveInteraction(string name) => _interactions.RemoveAll(i => i.Name == name);

    /// <summary>Lets Golfen and Balder come and go here. The Y of the door is the part of the floor where they walk.</summary>
    /// <param name="front">A layer of its own for cats on the floor, for rooms that need something in front of them.</param>
    /// <param name="counter">The same for cats on the counter.</param>
    protected void AddCats(CatPlace place, Vector2 door, IReadOnlyList<CatSpot> spots, float? runsTo = null, bool sayHello = false,
        Action<Cat>? pet = null, Node2D? front = null, Node2D? counter = null)
    {
        var cats = new RoomCats
        {
            Place = place, Door = door, Spots = spots, RunsTo = runsTo, SayHello = sayHello,
            Front = front ?? _inFrontOfPlayer, Back = _behindPlayer, Counter = counter,
            PlayerX = () => _player.Position.X,
            Offer = _interactions.Add,
            Withdraw = i => _interactions.Remove(i)
        };
        if (pet is not null)
            cats.Pet = pet;
        AddChild(cats);
    }

    protected T AddPanel<T>(T panel) where T : Control
    {
        _hud.AddChild(panel);
        _panels.Add(panel);
        panel.AddToGroup(UiFactory.PanelGroup);
        return panel;
    }

    protected virtual void ClosePanels()
    {
        foreach (var panel in _panels)
            panel.Visible = false;
    }
}
