using System.Linq;
using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>Ralf's bar. Open in the evenings, with a quiz on Fridays.</summary>
public partial class BarView : PlaceView
{
    private static readonly Seat PlayerSeat = new(138, FacesLeft: false);
    private static readonly Seat GuestSeat = new(230, FacesLeft: true);
    private static readonly Seat[] OtherSeats = [new(298, FacesLeft: false), new(390, FacesLeft: true)];

    private const float RalfX = 584f;
    private const float PhoneX = 430f;
    private const float RadioX = 476f;
    private const float AtticX = 90f;

    private QuizPanel _quizPanel = null!;
    private Node2D _sitting = null!;

    protected override string Hint => Bar.IsQuizNight(Session.Day)
        ? "Quiz night! Ask Ralf when you're ready."
        : Bar.IsPhoneRinging(Session.Day, Session.SeenDialogues) ? "A phone is ringing somewhere. Everybody pretends not to hear it."
        : RadioStory.IsReady(Session.Workshop, Session.SeenDialogues) ? "Everybody is here, and nobody says anything. There is light on the stairs to the attic."
        : RadioStory.CanListen(Session.DayNumber, Session.SeenDialogues) ? "That song again. Haven't you heard it somewhere else today?"
        : "Neon, low voices and an old radio.";
    protected override TownPlace Place => TownPlace.Bar;
    protected override float DoorX => 52f;
    protected override float MaxX => 560f;

    protected override Node2D Pose => _sitting;

    protected override void BuildBackground() => ArtStyle.AddRoom(this, "rooms/bar");

    protected override void BuildPlace()
    {
        _sitting = AddPlayerSeat(PlayerSeat);
        if (Bar.Guest(Session.Day) is { } guest)
            AddSitting(guest, GuestSeat);
        foreach (var (name, seat) in Passersby.InBar(Session.DayNumber).Zip(OtherSeats))
            AddSitting(name, seat);
        AddHost(Bar.OwnerName, RalfX);
        AddFurniture("rooms/bar_counter", new Vector2(416, 172));
    }

    protected override void BuildInteractions()
    {
        _quizPanel = AddPanel(new QuizPanel { Position = new Vector2(236, 110) });

        AddInteraction("Leave", DoorX, () => GoToTown(GameSession.FromBar));
        if (Bar.Guest(Session.Day) is { } guest)
            AddInteraction(guest, GuestSeat.X, () => TalkOr(guest, $"{guest} is listening to the radio."));
        AddInteraction("Chair", PlayerSeat.X, () => _sitting.Visible = true);
        if (Bar.IsPhoneRinging(Session.Day, Session.SeenDialogues))
        {
            AddInteraction("Ringing phone", PhoneX, AnswerPhone);
            Session.Sounds.Play("bell");
        }

        if (RadioStory.CanListen(Session.DayNumber, Session.SeenDialogues))
            AddInteraction("The radio", RadioX, ListenToRadio);
        if (RadioStory.IsReady(Session.Workshop, Session.SeenDialogues))
            AddInteraction("Up to the attic", AtticX, GoUpToTheAttic);

        AddInteraction(Bar.OwnerName, 524, () => Talk(Bar.OwnerName, AskRalf));
    }

    // The radio on the counter plays the same song as the one on the market. It only means something to somebody who has heard about both.
    private void ListenToRadio()
    {
        if (Session.Dialogues.FindById(RadioStory.FirstDialogue, Session.SeenDialogues) is { } dialogue)
            Open(dialogue);
        else
            Session.Say("The scratch comes back, right after the second verse.");
    }

    private void GoUpToTheAttic()
    {
        if (Session.Dialogues.FindById(RadioStory.OnAirDialogue, Session.SeenDialogues) is { } dialogue)
            Open(dialogue, () => RadioStory.GoOnAir(Session.Workshop));
        else
            Session.Say("Ralf has hung a sign on the door. \"Quiet. I'm talking.\"");
    }

    private void AnswerPhone()
    {
        if (Session.Dialogues.FindById(Bar.PhoneDialogue, Session.SeenDialogues) is { } dialogue)
            Open(dialogue);
        else
            Session.Say("It's quiet now. Ralf looks relieved.");
    }

    private void AskRalf()
    {
        if (Session.Day.Quiz is { } quiz)
            _quizPanel.Open(quiz);
        else
            Session.Say("\"Quiz is on Friday,\" says Ralf, and polishes the same glass again.");
    }
}
