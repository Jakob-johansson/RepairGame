using RepairGame.Core.Jobs;

namespace RepairGame.Core.Town;

/// <summary>
/// People who are only out and about, so the town isn't empty. What they say is in
/// <see cref="StreetTalk"/>, and now and then one of them needs help: see <see cref="TownRequests"/>. Everybody gets one place for the whole morning and one for the whole evening, so nobody is in two
/// places at once. Those with habits in <see cref="Townspeople"/> are not here, and whoever is busy with something else is <c>away</c>.
/// </summary>
public static class Passersby
{
    private const int CafeGuests = 2;
    private const int BarGuests = 2;
    private const int WalkersInRain = 2;

    private enum Spot { Cafe, Bar, WithDog, MainStreet, Market, Home }

    // Yasmin has a story of her own, and Bengt and Sonja have stalls at the Christmas market.
    private static readonly string[] StallOwners = ["Bengt", "Sonja"];

    /// <summary>The ones who can need help in town.</summary>
    internal static readonly string[] Names = RepairJobGenerator.CustomerNames.Except(Townspeople.Names).Except(StallOwners).Except(["Yasmin"]).ToArray();

    public static IReadOnlyList<string> InCafe(int dayNumber, bool isEvening, IReadOnlySet<string>? away = null) =>
        At(Spot.Cafe, dayNumber, isEvening, away);

    public static IReadOnlyList<string> InBar(int dayNumber, IReadOnlySet<string>? away = null) =>
        At(Spot.Bar, dayNumber, isEvening: true, away);

    public static IReadOnlyList<string> OnMainStreet(int dayNumber, bool isEvening, IReadOnlySet<string>? away = null) =>
        At(Spot.MainStreet, dayNumber, isEvening, away);

    public static IReadOnlyList<string> AtMarket(int dayNumber, bool isEvening, IReadOnlySet<string>? away = null) =>
        At(Spot.Market, dayNumber, isEvening, away);

    /// <summary>Somebody walks the dog along the lake, when it isn't raining.</summary>
    public static string? WithDog(int dayNumber, bool isEvening, IReadOnlySet<string>? away = null) =>
        At(Spot.WithDog, dayNumber, isEvening, away).FirstOrDefault();

    // Those who are away are left out last. Otherwise somebody else would move to another place when they leave.
    private static List<string> At(Spot spot, int dayNumber, bool isEvening, IReadOnlySet<string>? away) =>
        Shuffled(dayNumber, isEvening).Zip(Spots(dayNumber, isEvening))
            .Where(p => p.Second == spot && away?.Contains(p.First) != true)
            .Select(p => p.First)
            .ToList();

    /// <summary>One place for each person, in the order they are shuffled. A place that is closed gets nobody.</summary>
    private static IEnumerable<Spot> Spots(int dayNumber, bool isEvening)
    {
        var isRainy = Weather.IsRainy(dayNumber);
        var hasMarket = MarketDistrict.IsRoadOpen(dayNumber);

        if (dayNumber >= Cafe.OpensOnDay)
            for (var i = 0; i < CafeGuests; i++)
                yield return Spot.Cafe;
        if (isEvening && dayNumber >= Bar.OpensOnDay)
            for (var i = 0; i < BarGuests; i++)
                yield return Spot.Bar;
        if (!isRainy && dayNumber >= Park.OpensOnDay)
            yield return Spot.WithDog;

        // Everybody else is outside, three of five in the main street. In the rain only a few of them are.
        for (var i = 0; ; i++)
            yield return isRainy && i > WalkersInRain ? Spot.Home : hasMarket && i % 5 is (2 or 4) ? Spot.Market : Spot.MainStreet;
    }

    // The same people all morning, and others in the evening.
    private static string[] Shuffled(int dayNumber, bool isEvening)
    {
        var names = ChristmasMarket.IsSeason(dayNumber) ? Names : [.. Names, .. StallOwners];
        var shuffled = names.ToArray();
        new Random(dayNumber * 2 + (isEvening ? 1 : 0)).Shuffle(shuffled);
        return shuffled;
    }
}
