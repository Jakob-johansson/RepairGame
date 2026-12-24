using Godot;
using RepairGame.Core.Town;

/// <summary>Ralf's bar. Open in the evenings, with a quiz on Fridays.</summary>
public partial class BarView : PlaceView
{
    private const float GuestX = 350f;
    private const float RalfX = 830f;
    private const float PhoneX = 505f;

    private QuizPanel _quizPanel = null!;

    protected override string Picture => "rooms/bar";
    protected override string Hint => Bar.IsQuizNight(Session.Day)
        ? "Quiz night! Ask Ralf when you're ready."
        : Bar.IsPhoneRinging(Session.Day, Session.SeenDialogues) ? "A phone is ringing somewhere. Everybody pretends not to hear it."
        : "Neon, low voices and an old radio.";
    protected override TownPlace Place => TownPlace.Bar;
    protected override float DoorX => 146f;
    protected override float MaxX => 660f;

    protected override void BuildPlace()
    {
        if (Bar.Guest(Session.Day) is { } guest)
            AddPerson(guest, GuestX, facesLeft: true);
        AddPerson(Bar.OwnerName, RalfX, FloorY - 48, facesLeft: true);
        AddFurniture("rooms/bar_counter", new Vector2(680, 396));
    }

    protected override void BuildInteractions()
    {
        _quizPanel = AddPanel(new QuizPanel { Position = new Vector2(236, 110) });

        AddInteraction("Leave", DoorX, () => GoToTown(GameSession.FromBar));
        if (Bar.Guest(Session.Day) is { } guest)
            AddInteraction(guest, GuestX + 30, () => TalkOr(guest, $"{guest} is listening to the radio."));
        if (Bar.IsPhoneRinging(Session.Day, Session.SeenDialogues))
        {
            AddInteraction("Ringing phone", PhoneX, AnswerPhone);
            Session.Sounds.Play("bell");
        }

        AddInteraction(Bar.OwnerName, 650, () => Talk(Bar.OwnerName, AskRalf));
    }

    private void AnswerPhone()
    {
        if (Session.Dialogues.FindById(Bar.PhoneDialogue, Session.SeenDialogues) is { } dialogue)
            Open(dialogue);
        else
            Session.Message = "It's quiet now. Ralf looks relieved.";
    }

    private void AskRalf()
    {
        if (Session.Day.Quiz is { } quiz)
            _quizPanel.Open(quiz);
        else
            Session.Message = "\"Quiz is on Friday,\" says Ralf, and polishes the same glass again.";
    }
}
