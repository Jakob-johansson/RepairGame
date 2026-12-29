using System;
using Godot;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Town;

/// <summary>
/// The places in town you visit from the side: the cafe, the bar and the park.
/// On top of what every room has, they have a picture of their own and people to talk to.
/// </summary>
public abstract partial class PlaceView : RoomView
{
    /// <summary>A chair in the picture of the room.</summary>
    protected sealed record Seat(float X, bool FacesLeft);

    protected abstract TownPlace Place { get; }
    protected abstract float DoorX { get; }
    protected override float MinX => DoorX;
    protected override float StartX => DoorX;

    /// <summary>Where the feet of somebody on a chair are.</summary>
    protected virtual float ChairY => 314f;

    /// <summary>People and furniture behind the player.</summary>
    protected abstract void BuildPlace();

    protected override void BuildRoom()
    {
        BuildBackground();
        BuildPlace();
    }

    protected override void BuildMood()
    {
        if (IsIndoors)
            base.BuildMood();
        else if (SeasonLook.CreateWeather() is { } weather)
            AddChild(weather);
    }

    // --- For the places ---

    protected abstract void BuildBackground();

    protected void AddFurniture(string name, Vector2 position)
    {
        if (ArtStyle.Find(name) is { } picture)
            AddChild(ArtStyle.CreatePicture(picture, position));
    }

    /// <summary>Somebody behind a counter, turned towards us.</summary>
    protected void AddHost(string name, float x) =>
        AddChild(new CharacterSprite(name, turns: true) { Position = new Vector2(x, 274), LooksAround = true });

    /// <summary>Somebody seen from the side.</summary>
    protected void AddPerson(string name, float x, float y, bool facesLeft = false) =>
        AddChild(new CharacterSprite(name, turns: false)
        {
            Position = new Vector2(x, y),
            Scale = new Vector2(facesLeft ? -1 : 1, 1),
            LooksAround = true
        });

    /// <summary>Somebody on a chair, with a cup.</summary>
    protected Node2D AddSitting(string name, Seat seat)
    {
        var person = new CharacterSprite(name, turns: false)
        {
            Position = new Vector2(seat.X, ChairY),
            Scale = new Vector2(seat.FacesLeft ? -1 : 1, 1),
            IsSitting = true
        };
        AddChild(person);
        return person;
    }

    /// <summary>The player on a chair. Hidden until they sit down.</summary>
    protected Node2D AddPlayerSeat(Seat seat)
    {
        var player = AddSitting(CharacterArt.Player, seat);
        player.Visible = false;
        return player;
    }

    // --- People who need the player ---

    private TownJobPanel? _jobPanel;

    /// <summary>Somebody who waits for the player here, on a chair or on their feet. Call it from BuildPlace.</summary>
    protected TownJobPerson AddJobPerson(TownJob job, Vector2 position, bool isSitting, bool facesLeft)
    {
        var person = new TownJobPerson(job, new CharacterSprite(job.Person, turns: false)
        {
            Scale = new Vector2(facesLeft ? -1 : 1, 1),
            IsSitting = isSitting,
            LooksAround = !isSitting
        })
        { Position = position };
        AddChild(person);
        return person;
    }

    /// <summary>Call it from BuildInteractions.</summary>
    protected void AddJobTalk(TownJobPerson person)
    {
        _jobPanel ??= AddPanel(new TownJobPanel());
        AddInteraction(person.PersonName, person.Position.X, () => _jobPanel.TalkTo(person));
    }

    protected static void GoToTown(string arrivalPoint)
    {
        Session.Message = "";
        Session.ChangeScene(GameSession.TownScene, arrivalPoint);
    }

    /// <summary>Starts today's conversation, if there is one left. Then <paramref name="after"/> happens.</summary>
    protected void Talk(string person, Action after)
    {
        // After getting a phone back nobody wants to talk about coffee or quizzes.
        if (Session.FindTownDialogue(person, Place) is { } dialogue)
            Open(dialogue, dialogue.When == DialogueMoment.Return ? null : after);
        else
            after();
    }

    /// <summary>Starts today's conversation. The message is only for when there is nothing left to talk about.</summary>
    protected void TalkOr(string person, string silentMessage)
    {
        if (Session.FindTownDialogue(person, Place) is { } dialogue)
            Open(dialogue);
        else
            SmallTalk(person, silentMessage);
    }

    /// <summary>A few words from somebody who has no story to tell today, and then the message.</summary>
    protected static void SmallTalk(string person, string silentMessage) =>
        Session.Say(Session.Day.ChatWith(person) is { } words ? $"{person}: \"{words}\"" : silentMessage);
}
