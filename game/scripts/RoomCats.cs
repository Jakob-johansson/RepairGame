using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Story;

/// <summary>A place where a cat likes to be.</summary>
/// <param name="At">Where its paws are.</param>
/// <param name="PetFrom">Where the player stands to pet it, or null if they can't reach. Beside it, if it's low enough for the player to hide it.</param>
/// <param name="IsSoft">Good for a nap.</param>
/// <param name="IsFree">False while something else is in the way.</param>
/// <param name="Only">The cat that has chosen it, or null when anybody can have it.</param>
/// <param name="IsOnCounter">On something that the player stands behind.</param>
public sealed record CatSpot(Vector2 At, float? PetFrom, bool IsSoft = false, Func<bool>? IsFree = null, Cat? Only = null, bool IsOnCounter = false);

/// <summary>
/// The cats in one room. They come and go through the door when Core says that they are somewhere else, change places now and then,
/// and say hello when the player comes home. On the floor they are in front of the player, and up on things they are behind.
/// </summary>
public partial class RoomCats : Node
{
    private const float ShortestStay = 22;
    private const float LongestStay = 60;
    private const float HelloSeconds = 9;
    private const float RunChance = 0.2f;

    private sealed class Guest(CatSprite sprite)
    {
        public readonly CatSprite Sprite = sprite;
        public CatSpot? Spot;
        public float StaysFor;
        public bool IsLeaving;
        public bool HasPurred;
        public Interaction? Petting;
    }

    private readonly List<Guest> _guests = [];
    private bool _hasStarted;

    public required CatPlace Place { get; init; }
    public required IReadOnlyList<CatSpot> Spots { get; init; }

    /// <summary>Where they walk in and out. Its Y is the part of the floor where they walk.</summary>
    public required Vector2 Door { get; init; }

    /// <summary>For cats on the floor, and for cats on things. The same one where the player never comes in front of them.</summary>
    public required Node2D Front { get; init; }
    public required Node2D Back { get; init; }

    /// <summary>For cats on the counter, in rooms that have one: in front of the player, but behind the customers.</summary>
    public Node2D? Counter { get; init; }

    /// <summary>How far to the right they run when they run for no reason, or null when there is no room for it.</summary>
    public float? RunsTo { get; init; }

    /// <summary>They come up to the player the first thing they do.</summary>
    public bool SayHello { get; init; }

    public required Func<float> PlayerX { get; init; }
    public required Action<Interaction> Offer { get; init; }
    public required Action<Interaction> Withdraw { get; init; }

    /// <summary>What happens when it's petted in a place of its own, like the park. At home nothing has to be chosen.</summary>
    public Action<Cat>? Pet { get; set; }

    private static GameSession Session => GameSession.Instance;

    private static string NameOf(Cat cat) => cat.Visits == 0 ? "The cat" : cat.Name;

    public override void _Process(double delta)
    {
        // Whoever is here already doesn't walk in through the door.
        foreach (var cat in new[] { Session.Workshop.Golfen, Session.Workshop.Balder })
        {
            var isHere = IsHere(cat);
            var guest = _guests.Find(g => g.Sprite.Who == cat);
            if (isHere && guest is null)
                Add(cat);
            else if (!isHere && guest is { IsLeaving: false, Sprite.IsPurring: false })
                Leave(guest);
        }

        _hasStarted = true;
        foreach (var guest in _guests.ToList())
            Look(guest, (float)delta);
    }

    private bool IsHere(Cat cat) =>
        CatLife.PlaceOf(cat, Session.Workshop, Session.Day) == Place && (Place != CatPlace.Park || cat.IsInPark(Session.Day));

    private void Add(Cat cat)
    {
        var guest = new Guest(new CatSprite(cat));
        _guests.Add(guest);

        if (_hasStarted)
        {
            Front.AddChild(guest.Sprite);
            guest.Sprite.Position = Door;
            GoSomewhere(guest);
        }
        else if (FindSpot(guest) is { } spot)
        {
            LayerOf(spot).AddChild(guest.Sprite);
            guest.Sprite.Position = spot.At;
            guest.Sprite.IsComfortable = spot.IsSoft;
            guest.Spot = spot;
            guest.StaysFor = Mathf.Lerp(ShortestStay / 2, LongestStay, GD.Randf());
            if (SayHello && cat.Visits > 0)
                ComeToPlayer(guest);
            else if (spot.IsSoft && GD.Randf() < 0.6f)
                guest.Sprite.Nap();
        }
    }

    private void Look(Guest guest, float delta)
    {
        var sprite = guest.Sprite;
        var isStill = !sprite.IsMoving;
        if (isStill && guest.IsLeaving)
        {
            _guests.Remove(guest);
            sprite.QueueFree();
            return;
        }

        if (!isStill)
        {
            StopPetting(guest);
            return;
        }

        // It can only be petted where it has settled down.
        if (guest.Spot is { } spot)
        {
            MoveTo(sprite, LayerOf(spot));
            if (guest.Petting is null && spot.PetFrom is { } x)
                Offer(guest.Petting = new Interaction(NameOf(sprite.Who), x, () => PetNow(guest), IsOnFloor(spot) ? Facing.Down : Facing.Up));
        }

        sprite.Notice(PlayerX());
        guest.StaysFor -= delta;
        if (guest.StaysFor <= 0)
            GoSomewhere(guest);
    }

    private void PetNow(Guest guest)
    {
        // It only counts once a day, but at home a cat purrs again every time they meet.
        var cat = guest.Sprite.Who;
        var purrs = cat.CanPet(Session.DayNumber) || Pet is null && !guest.HasPurred;
        if (purrs)
        {
            guest.HasPurred = true;
            guest.Sprite.LookAt(PlayerX());
            guest.Sprite.Purr();
            guest.StaysFor = Mathf.Max(guest.StaysFor, 8);
        }

        if (Pet is not null)
            Pet(cat);
        else if (purrs)
            PurrAtHome(cat);
        else
            Session.Say(CatLife.HasHadEnough(cat, Session.DayNumber));

        // Asked again right away, because the player learns its name the first time.
        StopPetting(guest);
    }

    private void StopPetting(Guest guest)
    {
        if (guest.Petting is not null)
            Withdraw(guest.Petting);
        guest.Petting = null;
    }

    private static void PurrAtHome(Cat cat)
    {
        if (cat.CanPet(Session.DayNumber))
            cat.Pet(Session.DayNumber);

        Session.Sounds.PlayPurr();
        Session.Say(CatLife.Purr(cat, Session.Day));
    }

    // --- Where to ---

    private bool IsOnFloor(CatSpot spot) => spot.At.Y >= Door.Y - 12;

    private Node2D LayerOf(CatSpot spot) => IsOnFloor(spot) ? Front : spot.IsOnCounter && Counter is not null ? Counter : Back;

    private CatSpot? FindSpot(Guest guest)
    {
        var free = Spots.Where(s => s != guest.Spot && (s.Only is null || s.Only == guest.Sprite.Who) && s.IsFree?.Invoke() != false
            && _guests.All(g => g == guest || g.Spot is not { } taken || taken.At.DistanceTo(s.At) > 40)).ToList();
        return free.Count == 0 ? null : free[(int)(GD.Randi() % free.Count)];
    }

    private void GoSomewhere(Guest guest)
    {
        guest.StaysFor = Mathf.Lerp(ShortestStay, LongestStay, GD.Randf());
        if (FindSpot(guest) is not { } spot)
            return;

        ClimbDown(guest);

        // Every cat owner knows this one.
        if (RunsTo is { } end && guest.Sprite.Who == Session.Workshop.Golfen && GD.Randf() < RunChance)
        {
            guest.Sprite.WalkTo(new Vector2(end, Door.Y), runs: true);
            guest.Sprite.WalkTo(new Vector2(Door.X + 30, Door.Y), runs: true);
            guest.Sprite.WalkTo(new Vector2((Door.X + end) / 2, Door.Y), runs: true);
        }

        guest.Spot = spot;
        guest.Sprite.IsComfortable = spot.IsSoft;
        if (IsOnFloor(spot))
        {
            guest.Sprite.WalkTo(spot.At);
            return;
        }

        guest.Sprite.WalkTo(new Vector2(spot.At.X, Door.Y));
        guest.Sprite.JumpTo(spot.At);
    }

    private void ComeToPlayer(Guest guest)
    {
        ClimbDown(guest);
        var nextTo = PlayerX() + 44 + 46 * _guests.IndexOf(guest);
        var place = new Vector2(nextTo, Door.Y);
        guest.Spot = new CatSpot(place, nextTo);
        guest.Sprite.IsComfortable = false;
        guest.Sprite.WalkTo(place, runs: guest.Sprite.Who == Session.Workshop.Golfen);
        guest.StaysFor = HelloSeconds;
    }

    private void Leave(Guest guest)
    {
        guest.IsLeaving = true;
        ClimbDown(guest);
        guest.Spot = null;
        guest.Sprite.WalkTo(Door);
    }

    private void ClimbDown(Guest guest)
    {
        MoveTo(guest.Sprite, Front);
        if (guest.Spot is { } spot && !IsOnFloor(spot))
            guest.Sprite.JumpTo(new Vector2(spot.At.X, Door.Y));
    }

    private static void MoveTo(CatSprite sprite, Node2D layer)
    {
        if (sprite.GetParent() != layer)
            sprite.Reparent(layer);
    }
}
