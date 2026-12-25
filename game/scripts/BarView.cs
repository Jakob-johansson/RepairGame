using System.Linq;
using Godot;
using RepairGame.Core.Town;

/// <summary>Ralf's bar. Open in the evenings, with a quiz on Fridays.</summary>
public partial class BarView : PlaceView
{
    private static readonly Seat PlayerSeat = new(138, FacesLeft: false);
    private static readonly Seat GuestSeat = new(230, FacesLeft: true);
    private static readonly Seat[] OtherSeats = [new(298, FacesLeft: false), new(390, FacesLeft: true)];

    private const float RalfX = 584f;
    private const float PhoneX = 430f;

    private QuizPanel _quizPanel = null!;
    private Node2D _sitting = null!;

    protected override string Hint => Bar.IsQuizNight(Session.Day)
        ? "Quiz night! Ask Ralf when you're ready."
        : Bar.IsPhoneRinging(Session.Day, Session.SeenDialogues) ? "A phone is ringing somewhere. Everybody pretends not to hear it."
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

        AddInteraction(Bar.OwnerName, 524, () => Talk(Bar.OwnerName, AskRalf));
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
