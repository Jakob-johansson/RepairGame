using Godot;
using RepairGame.Core.Town;

/// <summary>Emelie's cafe on Main Street.</summary>
public partial class CafeView : PlaceView
{
    private const float GuestX = 334f;
    private const float EmelieX = 800f;

    private CoffeePanel _coffeePanel = null!;

    protected override string Picture => TownHours.IsEvening(Session.Day) ? "rooms/cafe_evening" : "rooms/cafe_day";
    protected override string Hint => "It smells of coffee and cardamom.";
    protected override TownPlace Place => TownPlace.Cafe;
    protected override float DoorX => 146f;
    protected override float MaxX => 640f;

    protected override void BuildPlace()
    {
        if (Cafe.Guest(Session.Day) is { } guest)
            AddPerson(guest, GuestX, facesLeft: true);
        AddPerson(Cafe.OwnerName, EmelieX, FloorY - 48, facesLeft: true);
        AddFurniture("rooms/cafe_counter", new Vector2(640, 396));
    }

    protected override void BuildInteractions()
    {
        _coffeePanel = AddPanel(new CoffeePanel { Position = new Vector2(236, 110) });

        AddInteraction("Leave", DoorX, () => GoToTown(GameSession.FromCafe));
        if (Cafe.Guest(Session.Day) is { } guest)
            AddInteraction(guest, GuestX + 40, () => Talk(guest, () => Session.Message = $"{guest} is busy with a bun."));
        AddInteraction(Cafe.OwnerName, 625, () => Talk(Cafe.OwnerName, _coffeePanel.Open));
    }
}
