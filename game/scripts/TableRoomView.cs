using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Town;

/// <summary>The cafe and the bar: two tables, a counter with the owner behind it, and a free chair for the player.</summary>
public abstract partial class TableRoomView : PlaceView
{
    private static readonly Seat PlayerSeat = new(138, FacesLeft: false);
    private static readonly Seat GuestSeat = new(230, FacesLeft: true);
    private static readonly Seat[] OtherSeats = [new(298, FacesLeft: false), new(390, FacesLeft: true)];

    // For the third one, when everybody waits here because of the rain.
    private const float StandingX = 264f;

    private readonly List<TownJobPerson> _waiting = [];
    private (string Name, Seat Seat)[] _others = [];
    private Node2D _sitting = null!;

    protected override float DoorX => 52f;
    protected override float MaxX => 560f;
    protected override Node2D Pose => _sitting;

    /// <summary>Somebody at the player's table who can be talked to, or null.</summary>
    protected abstract string? Guest { get; }

    /// <summary>What the guest does when there is nothing left to talk about.</summary>
    protected abstract string GuestActivity { get; }

    /// <summary>The ones at the other table.</summary>
    protected abstract IEnumerable<string> Others { get; }

    protected abstract string Host { get; }
    protected abstract float HostX { get; }
    protected abstract string CounterPicture { get; }

    /// <summary>What the promises call this place.</summary>
    protected abstract MeetingPlace Meeting { get; }

    /// <summary>The door in the street that leads here.</summary>
    protected abstract string ArrivalPoint { get; }

    protected override void BuildPlace()
    {
        _sitting = AddPlayerSeat(PlayerSeat);
        if (Guest is { } guest)
            AddSitting(guest, GuestSeat);

        // Whoever waits for the player gets a chair before those who are only here for the coffee.
        var jobs = Session.Day.WaitingAt(Meeting);
        for (var i = 0; i < jobs.Count; i++)
            _waiting.Add(i < OtherSeats.Length
                ? AddJobPerson(jobs[i], new Vector2(OtherSeats[i].X, ChairY), isSitting: true, OtherSeats[i].FacesLeft)
                : AddJobPerson(jobs[i], new Vector2(StandingX, ChairY), isSitting: false, facesLeft: false));
        _others = Others.Zip(OtherSeats.Skip(jobs.Count)).ToArray();
        foreach (var (name, seat) in _others)
            AddSitting(name, seat);
        AddHost(Host, HostX);
        AddFurniture(CounterPicture, new Vector2(416, 172));
    }

    protected override void BuildInteractions()
    {
        AddInteraction("Leave", DoorX, () => GoToTown(ArrivalPoint));
        if (Guest is { } guest)
            AddInteraction(guest, GuestSeat.X, () => TalkOr(guest, $"{guest} is {GuestActivity}."));
        foreach (var (name, seat) in _others)
            AddInteraction(name, seat.X, () => SmallTalk(name, $"{name} is {GuestActivity}."));
        foreach (var person in _waiting)
            AddJobTalk(person);
        AddInteraction("Chair", PlayerSeat.X, () => _sitting.Visible = true);
    }
}
