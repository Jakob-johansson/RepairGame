using RepairGame.Core.Days;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

public enum NewsKind
{
    Headline,
    NewModel,
    Surprise,
    Order,
    Mail,
    Delivery,
    Booking,
    Scanner,
    Rent,

    /// <summary>Nothing has happened, and that is all there is to say.</summary>
    Quiet
}

/// <summary>One thing the player wakes up to.</summary>
public record NewsItem(NewsKind Kind, string Text);

/// <summary>The first thing the player reads in the morning: the most important news, then deliveries and bookings.</summary>
public static class MorningNews
{
    /// <summary>Everything in one text, for the messages in the phone.</summary>
    public static string Describe(WorkDay day, Workshop workshop, IReadOnlySet<string> seen, string? surprise = null) =>
        Describe(List(day, workshop, seen, surprise), day.DayNumber);

    public static string Describe(IEnumerable<NewsItem> news, int dayNumber) =>
        string.Join(" ", news.Select(n => n.Text).Prepend(dayNumber == 1 ? "Your first morning in the flat above Dad's shop." : "Good morning!"));

    /// <summary>One thing at a time, the most important first. Empty on the first day.</summary>
    public static IReadOnlyList<NewsItem> List(WorkDay day, Workshop workshop, IReadOnlySet<string> seen, string? surprise = null)
    {
        if (day.DayNumber == 1)
            return [];

        // An empty storage room is only worth mentioning when nothing else has happened.
        var headline = FindHeadline(day, workshop, seen);
        var release = day.NewModel is { } model ? $"The new {model.Name} is out, and somebody has already dropped one. The first spare parts are in your drawer." : null;
        var isQuiet = headline is null && surprise is null && release is null && day.LateOrder is null && day.ArrivedAds.Count == 0;
        var news = new List<NewsItem>();
        Add(NewsKind.Headline, headline);
        Add(NewsKind.NewModel, release);
        Add(NewsKind.Surprise, surprise);
        Add(NewsKind.Order, day.LateOrder);
        foreach (var ad in day.ArrivedAds)
            Add(NewsKind.Mail, ad.Arrival);
        if (day.DeliveredThisMorning.Count > 0)
            Add(NewsKind.Delivery, DescribeDeliveries(day));
        else if (isQuiet)
            Add(NewsKind.Quiet, "No deliveries today.");
        Add(NewsKind.Scanner, DescribeFinds(day.ScannerFinds.Count));
        Add(NewsKind.Booking, DescribeRequests(workshop));
        return news;

        void Add(NewsKind kind, string? text)
        {
            if (text is not null)
                news.Add(new NewsItem(kind, text));
        }
    }

    private static string? DescribeFinds(int count) => count switch
    {
        0 => null,
        1 => "The scanner found a cheap ad on Rummage.",
        _ => $"The scanner found {count} cheap ads on Rummage."
    };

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
