using RepairGame.Core.Days;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <summary>The first thing the player reads in the morning: the most important news, then deliveries and bookings.</summary>
public static class MorningNews
{
    public static string Describe(WorkDay day, Workshop workshop, IReadOnlySet<string> seen, string? surprise = null)
    {
        if (day.DayNumber == 1)
            return "Your first morning in the flat above Dad's shop.";

        // An empty storage room is only worth mentioning when nothing else has happened.
        var headline = FindHeadline(day, workshop, seen);
        var isQuiet = headline is null && surprise is null && day.LateOrder is null && day.ArrivedAds.Count == 0;
        var mail = day.ArrivedAds.Count > 0 ? string.Join(" ", day.ArrivedAds.Select(a => a.Arrival)) : null;
        var deliveries = day.DeliveredThisMorning.Count > 0 || isQuiet ? DescribeDeliveries(day) : null;
        var parts = new[] { "Good morning!", headline, surprise, day.LateOrder, mail, deliveries, DescribeRequests(workshop) };
        return string.Join(" ", parts.Where(p => p is not null));
    }

    // Only one, or nobody would read it. The first that fits wins.
    private static string? FindHeadline(WorkDay day, Workshop workshop, IReadOnlySet<string> seen) =>
        LongTable.IsPlannedFor(workshop, day.DayNumber, seen) ? "Tonight is the night. After closing, people are coming to the shop."
        : day.DayNumber == UsedAdGenerator.FirstDay ? "Rummage is open to everybody now: ads for used phones, on the computer. Read them all the way through."
        : day.DayNumber == MarketDistrict.OpensOnDay ? "The road to the market square is open."
        : day.DayNumber == FixItFast.BuildsFromDay ? "Somebody is hammering at the end of the street."
        : day.DayNumber == FixItFast.OpensOnDay ? "A trumpet woke you up. FixItFast opens today, at the end of the street."
        : Seasons.Announce(day.DayNumber) is { } season ? season
        : Seasons.DayOfYear(day.DayNumber) == Seasons.DaysPerYear ? "The last day of the year. Tonight everybody will be out in the street."
        : Seasons.DayOfYear(day.DayNumber) == ChristmasMarket.FirstDayOfYear ? "The Christmas market opens on the square today."
        : day.IsDayOff ? "It's your day off. The sign stays on CLOSED."
        : FixItFast.HasSale(day.DayNumber) && !FixItFast.HasTruce(workshop) ? "It's Fast Thursday at FixItFast, so more people will compare prices."
        : Weather.IsRainy(day.DayNumber) ? "It's raining, so it will be a slow day."
        : Rent.IsRentDay(day.DayNumber) ? $"The rent is due tonight: {workshop.RentDebt + Rent.WeeklyAmount(workshop.Upgrades)} kr."
        : null;

    private static string DescribeDeliveries(WorkDay day)
    {
        if (day.DeliveredThisMorning.Count == 0)
            return "No deliveries today.";

        var items = day.DeliveredThisMorning
            .GroupBy(o => o.Part)
            .Select(g => $"{g.Sum(o => o.Quantity)}x {g.Key.DisplayName}");

        return $"Delivery in the storage room: {string.Join(", ", items)}.";
    }

    private static string? DescribeRequests(Workshop workshop) => workshop.Bookings.Requests.Count() switch
    {
        0 => null,
        1 => "Somebody wants to book a time. See the computer.",
        var count => $"{count} people want to book a time. See the computer."
    };
}
