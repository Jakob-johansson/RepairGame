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
    private static readonly Vector2 PictureCorner = new(0, 80);

    /// <summary>The name of the picture in assets/sprites.</summary>
    protected abstract string Picture { get; }
    protected abstract TownPlace Place { get; }
    protected abstract float DoorX { get; }
    protected override float MinX => DoorX;
    protected override float StartX => DoorX;
    protected virtual bool IsIndoors => true;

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

    protected virtual void BuildBackground()
    {
        ArtStyle.AddPicture(this, Picture, new Rect2(PictureCorner, new Vector2(1152, 568)));
    }

    protected void AddFurniture(string name, Vector2 position)
    {
        if (ArtStyle.Find(name) is { } picture)
            AddChild(ArtStyle.CreatePicture(picture, position));
    }

    /// <param name="y">Where the feet are. People behind a counter stand a little higher up.</param>
    protected void AddPerson(string name, float x, float y = FloorY, bool facesLeft = false) =>
        AddChild(new CharacterSprite(name, inTown: false)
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
            Session.Say(silentMessage);
    }
}
