using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Town;

/// <summary>
/// The places in town you visit from the side: the cafe, the bar and the park. They share walking, panels and
/// conversations, and each place adds its picture, its people and the things to do there.
/// </summary>
public abstract partial class PlaceView : Node2D
{
    protected const float FloorY = 520f;
    private static readonly Vector2 PictureCorner = new(0, 80);

    private readonly List<Interaction> _interactions = new();
    private readonly List<Control> _panels = new();
    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private DialogueBox _dialogueBox = null!;

    protected static GameSession Session => GameSession.Instance;

    /// <summary>The name of the picture in assets/sprites/modern.</summary>
    protected abstract string Picture { get; }
    protected abstract string Hint { get; }
    protected abstract TownPlace Place { get; }
    protected abstract float DoorX { get; }
    protected abstract float MaxX { get; }
    protected virtual float MinX => DoorX;
    protected virtual bool IsIndoors => true;

    /// <summary>Shown instead of the player while they do something special, until they move again.</summary>
    protected virtual Node2D? Pose => null;

    /// <summary>People and furniture behind the player.</summary>
    protected abstract void BuildPlace();

    /// <summary>What the player can do here, and the panels for it.</summary>
    protected abstract void BuildInteractions();

    public override void _Ready()
    {
        BuildBackground();
        BuildPlace();

        _player = new PlayerCharacter { Position = new Vector2(DoorX, FloorY) };
        AddChild(_player);
        if (IsIndoors)
            AddChild(new RoomMood());
        else if (Weather.IsRainy(Session.DayNumber))
            AddChild(new Rain());

        _hud = new GameHud();
        AddChild(_hud);
        BuildInteractions();
        _dialogueBox = new DialogueBox { AtTop = true };
        _hud.AddChild(_dialogueBox);
    }

    public override void _Process(double delta)
    {
        if (_dialogueBox.Visible || _panels.Any(p => p.Visible) || Session.IsTransitioning)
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
            var nearest = Interaction.Nearest(_interactions.ToArray(), _player.Position.X);
            _player.SetPrompt(nearest is null ? "" : $"[E] {nearest.Name}");
        }

        _player.Visible = Pose is not { Visible: true };
        _hud.Refresh(Hint);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        var isInteract = @event.IsActionPressed("interact");
        if (Session.IsTransitioning || !isInteract && !@event.IsActionPressed("cancel"))
            return;

        if (_panels.FirstOrDefault(p => p.Visible) is { } open)
            open.Visible = false;
        else if (Pose is { Visible: true } pose)
            pose.Visible = false;
        else if (isInteract)
            Interaction.Nearest(_interactions.ToArray(), _player.Position.X)?.Run();
        else
            return; // Nothing to close, so Esc opens the menu.

        GetViewport().SetInputAsHandled();
    }

    // --- For the places ---

    protected virtual void BuildBackground()
    {
        if (ArtStyle.FindInAnyStyle(Picture) is { } picture)
            AddChild(ArtStyle.CreatePicture(picture, PictureCorner));
        else
            AddChild(new PixelCanvas().Wall(0, 80, 1152, 440, "#94826c", "#68402b").Floor(0, 520, 1152, 40, "#875535"));
    }

    protected void Open(Dialogue dialogue, Action? after = null) => _dialogueBox.Open(dialogue, after);

    protected void AddInteraction(string name, float x, Action run) => _interactions.Add(new Interaction(name, x, run));

    protected T AddPanel<T>(T panel) where T : Control
    {
        _hud.AddChild(panel);
        _panels.Add(panel);
        return panel;
    }

    protected void AddFurniture(string name, Vector2 position)
    {
        if (ArtStyle.FindInAnyStyle(name) is { } picture)
            AddChild(ArtStyle.CreatePicture(picture, position));
    }

    /// <param name="y">Where the feet are. People behind a counter stand a little higher up.</param>
    protected void AddPerson(string name, float x, float y = FloorY, bool facesLeft = false) =>
        AddChild(new CharacterSprite(CharacterLook.For(name), inTown: false)
        {
            Position = new Vector2(x, y),
            Scale = new Vector2(facesLeft ? -1 : 1, 1)
        });

    protected static void GoToTown(string arrivalPoint)
    {
        Session.Message = "";
        Session.ChangeScene(GameSession.TownScene, arrivalPoint);
    }

    /// <summary>Starts today's conversation, if there is one left. Then <paramref name="after"/> happens.</summary>
    protected void Talk(string person, Action after)
    {
        if (Session.FindTownDialogue(person, Place) is { } dialogue)
            _dialogueBox.Open(dialogue, after);
        else
            after();
    }

    /// <summary>Starts today's conversation. The message is only for when there is nothing left to talk about.</summary>
    protected void TalkOr(string person, string silentMessage)
    {
        if (Session.FindTownDialogue(person, Place) is { } dialogue)
            _dialogueBox.Open(dialogue);
        else
            Session.Message = silentMessage;
    }
}
