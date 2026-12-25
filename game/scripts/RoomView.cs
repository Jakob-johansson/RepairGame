using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Dialogues;

/// <summary>
/// A room seen from the side: walk with A/D, press E at the nearest thing, E or Esc closes panels.
/// Each room adds its picture, the things to do there and a hint.
/// </summary>
public abstract partial class RoomView : Node2D
{
    protected const float FloorY = 520f;

    private readonly List<Interaction> _interactions = new();
    private readonly List<Control> _panels = new();
    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private DialogueBox _dialogueBox = null!;

    protected static GameSession Session => GameSession.Instance;

    protected abstract string Hint { get; }
    protected abstract float MinX { get; }
    protected abstract float MaxX { get; }

    /// <summary>Where the player comes in.</summary>
    protected abstract float StartX { get; }

    /// <summary>Shown instead of the player while they do something special, until they move again.</summary>
    protected virtual Node2D? Pose => null;

    /// <summary>Everything behind the player.</summary>
    protected abstract void BuildRoom();

    /// <summary>What the player can do here, and the panels for it.</summary>
    protected abstract void BuildInteractions();

    /// <summary>What it sounds like to walk here: wood, stone, grass or snow.</summary>
    protected virtual string Ground => "wood";

    /// <summary>The light, or the rain.</summary>
    protected virtual void BuildMood() => AddChild(new RoomMood());

    protected bool IsPanelOpen => _dialogueBox.Visible || _panels.Any(p => p.Visible);

    public override void _Ready()
    {
        BuildRoom();

        _player = new PlayerCharacter { Position = new Vector2(StartX, FloorY), Ground = Ground };
        AddChild(_player);
        BuildMood();

        _hud = new GameHud();
        AddChild(_hud);
        BuildInteractions();
        _dialogueBox = new DialogueBox { AtTop = true };
        _hud.AddChild(_dialogueBox);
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
            var nearest = Interaction.Nearest(_interactions, _player.Position.X);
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

    protected void AddInteraction(string name, float x, Action run) => _interactions.Add(new Interaction(name, x, run));
    protected void RemoveInteraction(string name) => _interactions.RemoveAll(i => i.Name == name);

    protected T AddPanel<T>(T panel) where T : Control
    {
        _hud.AddChild(panel);
        _panels.Add(panel);
        return panel;
    }

    protected void ClosePanels()
    {
        foreach (var panel in _panels)
            panel.Visible = false;
    }
}
