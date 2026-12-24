namespace RepairGame.Core.Home;

/// <summary>Things for the flat. They don't earn anything, and that is the point.</summary>
public enum Furniture
{
    StringLights,
    Rug,
    WallClock,
    Guitar,
    RecordPlayer,
    Aquarium
}

/// <param name="Thoughts">What the player thinks when looking at it, a new one each day. Empty if there is nothing to look at.</param>
public record FurnitureInfo(Furniture Type, string Name, string Description, int Cost, IReadOnlyList<string> Thoughts);

public static class FurnitureCatalog
{
    public static IReadOnlyList<FurnitureInfo> All { get; } =
    [
        new(Furniture.StringLights, "String lights", "It's always somebody's birthday.", 600, []),
        new(Furniture.Rug, "A big rug", "For cold feet in the morning.", 900, []),
        new(Furniture.WallClock, "A wall clock", "Four minutes slow, like you.", 1500, []),
        new(Furniture.Guitar, "A guitar", "You know three chords. Two of them are the same.", 3000,
        [
            "You play all three chords. Downstairs, something falls off a shelf.",
            "One string is out of tune. You don't know which one, but it knows.",
            "You play a song. If it has a name, it would rather not be mentioned."
        ]),
        new(Furniture.RecordPlayer, "A record player", "Comes with one record. Somebody has loved it a lot.", 6000,
        [
            "Side A. It crackles more than it sings, and it's perfect.",
            "Side B is only one song. You have heard somebody hum it, but where?",
            "The needle jumps back, and she sings the same line twice. You like that line."
        ]),
        new(Furniture.Aquarium, "An aquarium", "Three fish and a very small castle.", 12000,
        [
            "Volt, Ampere and Ohm. Ohm is the one who refuses to move.",
            "Ampere swims through the castle again. He looks surprised every time.",
            "You feed the fish. Volt eats everything before the others have noticed."
        ])
    ];

    public static FurnitureInfo Get(Furniture type) => All.Single(f => f.Type == type);
}

/// <summary>What the player has bought for the flat.</summary>
public class HomeInterior
{
    private readonly HashSet<Furniture> _owned = new();

    public IReadOnlyCollection<Furniture> Owned => _owned;
    public bool Has(Furniture type) => _owned.Contains(type);

    internal void Add(Furniture type) => _owned.Add(type);
}
