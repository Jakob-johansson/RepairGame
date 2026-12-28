using System.Collections.Generic;
using Godot;
using RepairGame.Core.Town;

/// <summary>Emelie's cafe on Main Street.</summary>
public partial class CafeView : TableRoomView
{
    private CoffeePanel _coffeePanel = null!;

    private static bool IsEvening => TownHours.IsEvening(Session.Day);

    protected override string Hint => "It smells of coffee and cardamom.";
    protected override TownPlace Place => TownPlace.Cafe;
    protected override MeetingPlace Meeting => MeetingPlace.Cafe;
    protected override string? Guest => Cafe.Guest(Session.Day);
    protected override string GuestActivity => "busy with a bun";
    protected override IEnumerable<string> Others => Passersby.InCafe(Session.DayNumber, IsEvening, Session.Day.BusyInTown());
    protected override string Host => Cafe.OwnerName;
    protected override float HostX => 600f;
    protected override string CounterPicture => IsEvening ? "rooms/cafe_counter_evening" : "rooms/cafe_counter";
    protected override string ArrivalPoint => GameSession.FromCafe;

    protected override void BuildBackground() =>
        AddChild(new RoomPicture("cafe", "cafe", glassLeft: 57) { IsNight = IsEvening });

    protected override void BuildInteractions()
    {
        base.BuildInteractions();
        _coffeePanel = AddPanel(new CoffeePanel { Position = new Vector2(236, 110) });
        AddInteraction(Cafe.OwnerName, 536, () => Talk(Cafe.OwnerName, _coffeePanel.Open));
    }
}
