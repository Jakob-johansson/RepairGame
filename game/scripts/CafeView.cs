using System.Linq;
using Godot;
using RepairGame.Core.Town;

/// <summary>Emelie's cafe on Main Street.</summary>
public partial class CafeView : PlaceView
{
    private static readonly Seat PlayerSeat = new(138, FacesLeft: false);
    private static readonly Seat GuestSeat = new(230, FacesLeft: true);
    private static readonly Seat[] OtherSeats = [new(298, FacesLeft: false), new(390, FacesLeft: true)];

    private const float EmelieX = 600f;

    private CoffeePanel _coffeePanel = null!;
    private Node2D _sitting = null!;

    protected override string Hint => "It smells of coffee and cardamom.";
    protected override TownPlace Place => TownPlace.Cafe;
    protected override float DoorX => 52f;
    protected override float MaxX => 560f;

    protected override Node2D Pose => _sitting;

    protected override void BuildBackground() =>
        AddChild(new RoomPicture("cafe", "cafe", glassLeft: 57) { IsNight = TownHours.IsEvening(Session.Day) });

    protected override void BuildPlace()
    {
        _sitting = AddPlayerSeat(PlayerSeat);
        if (Cafe.Guest(Session.Day) is { } guest)
            AddSitting(guest, GuestSeat);
        foreach (var (name, seat) in Passersby.InCafe(Session.DayNumber, TownHours.IsEvening(Session.Day)).Zip(OtherSeats))
            AddSitting(name, seat);
        AddHost(Cafe.OwnerName, EmelieX);
        AddFurniture(TownHours.IsEvening(Session.Day) ? "rooms/cafe_counter_evening" : "rooms/cafe_counter", new Vector2(416, 172));
    }

    protected override void BuildInteractions()
    {
        _coffeePanel = AddPanel(new CoffeePanel { Position = new Vector2(236, 110) });

        AddInteraction("Leave", DoorX, () => GoToTown(GameSession.FromCafe));
        if (Cafe.Guest(Session.Day) is { } guest)
            AddInteraction(guest, GuestSeat.X, () => TalkOr(guest, $"{guest} is busy with a bun."));
        AddInteraction("Chair", PlayerSeat.X, () => _sitting.Visible = true);
        AddInteraction(Cafe.OwnerName, 536, () => Talk(Cafe.OwnerName, _coffeePanel.Open));
    }
}
