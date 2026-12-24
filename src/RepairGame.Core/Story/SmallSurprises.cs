using RepairGame.Core.Accessories;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <summary>Some mornings somebody has left something outside the door. Only people who like the player do that.</summary>
public static class SmallSurprises
{
    public const int FromDay = 9;
    public const int NeededFriendship = 4;
    private const int DaysBetween = 6;

    private sealed record Surprise(string Person, string Text, Action<Workshop> Give);

    private static readonly Surprise[] All =
    [
        new(Cafe.OwnerName, "There's a thermos outside the door. \"For the queue. Bring back the thermos. E.\"", w => w.HasCoffee = true),
        new("Mehmet", "There's a small box outside the door: a battery, and a note. \"I had two. M.\"",
            w => w.Inventory.Add(PartKey.For(DeviceCatalog.Phones[0], ComponentType.Battery), 1)),
        new("Agneta", "There's a jar outside the door. \"Jam. For your bread, not for the phones. Agneta.\"", w => w.Reputation.RecordGoodDeed(1)),
        new("Kevin", "There's a phone cable outside the door, tied in a bow. \"found this. didnt steal it. K\"",
            w => w.Inventory.Add(PartKey.For(DeviceCatalog.Phones[0], ComponentType.ChargingPort), 1)),
        new("Lisa", "There's a drawing under the door: you, and a phone with legs. \"From my son. He says it's you on the left.\"",
            w => w.Reputation.RecordGoodDeed(1)),
        new(PartsDealer.OwnerName, "There's a paper bag outside the door with 100 kr in it. \"I counted wrong last time. N.\"", w => w.Wallet.Earn(100))
    ];

    /// <summary>
    /// Gives the player this morning's surprise, if there is one. It follows from the day and the friendships,
    /// so loading the same morning again gives the same thing.
    /// </summary>
    /// <returns>What the player finds, or null.</returns>
    public static string? Find(Workshop workshop, int dayNumber)
    {
        if (dayNumber < FromDay || dayNumber % DaysBetween != 3)
            return null;

        var friends = All.Where(s => workshop.Relationships.GetFriendship(s.Person) >= NeededFriendship).ToList();
        if (friends.Count == 0)
            return null;

        var surprise = friends[dayNumber / DaysBetween % friends.Count];
        surprise.Give(workshop);
        workshop.Diary.Remember($"{surprise.Person} left something outside the door.");
        return surprise.Text;
    }
}
