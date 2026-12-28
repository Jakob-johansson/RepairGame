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

    /// <summary>Something that happens in town today.</summary>
    Town,
    Upgrade,
    Radio,

    /// <summary>What the cats did in the night.</summary>
    Cats,

    /// <summary>A new note on the notice board.</summary>
    Board,

    /// <summary>Nothing has happened, and that is all there is to say.</summary>
    Quiet
}

/// <summary>One thing the player wakes up to.</summary>
public record NewsItem(NewsKind Kind, string Text);

/// <summary>The first thing the player reads in the morning: the most important news, then deliveries and bookings.</summary>
public static class MorningNews
{
    public const string FleaMarketNews = "The flea market is open on the square, until you open the shop and again tonight.";

    private const int MostParts = 3;
    private const int MostNames = 4;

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
        var built = workshop.BuiltLastNight is { } id ? TownProjects.Get(id).News : null;
        var town = day.IsDayOff ? null : day.Event?.News;
        var upgrades = DescribeUpgrades(day.DayNumber, workshop);
        var board = BoardNews.Announce(day, workshop, seen);
        var cats = CatLife.LastNight(workshop, day.DayNumber);
        var isQuiet = headline is null && surprise is null && release is null && built is null && town is null && upgrades is null
            && day.LateOrder is null && day.LateTownJobs.Count == 0 && board is null && day.ArrivedAds.Count == 0 && day.DoneByApprentice.Count == 0 && cats is null;
        var news = new List<NewsItem>();
        Add(NewsKind.Headline, headline);
        Add(NewsKind.Town, built);
        Add(NewsKind.Town, town);
        Add(NewsKind.Town, FleaMarket.IsOpen(day) && day.DayNumber > MarketDistrict.OpensOnDay ? FleaMarketNews : null);
        Add(NewsKind.NewModel, release);
        Add(NewsKind.Upgrade, upgrades);
        Add(NewsKind.Surprise, surprise);
        Add(NewsKind.Order, day.LateOrder);
        foreach (var late in day.LateTownJobs)
            Add(NewsKind.Order, late);
        Add(NewsKind.Board, board);
        foreach (var text in DescribeMail(day.ArrivedAds))
            Add(NewsKind.Mail, text);
        Add(NewsKind.Delivery, DescribeApprentice(day));
        if (day.DeliveredThisMorning.Count > 0)
            Add(NewsKind.Delivery, DescribeDeliveries(day));
        else if (isQuiet)
            Add(NewsKind.Quiet, "No deliveries today.");
        Add(NewsKind.Scanner, DescribeFinds(day.ScannerFinds.Count));
        Add(NewsKind.Booking, DescribeRequests(workshop));
        Add(NewsKind.Cats, cats);
        Add(NewsKind.Radio, RadioStory.Program(day.DayNumber, workshop, seen));
        return news;

        void Add(NewsKind kind, string? text)
        {
            if (text is not null)
                news.Add(new NewsItem(kind, text));
        }
    }

    // What the player already has, or can't get to yet, isn't news.
    private static string? DescribeUpgrades(int dayNumber, Workshop workshop)
    {
        var names = UpgradeCatalog.All
            .Where(u => u.FirstDay == dayNumber && u.FirstDay > 1 && !workshop.Upgrades.Has(u.Type)
                && (u.Requires is not { } first || workshop.Upgrades.Has(first)))
            .Select(u => u.Name.ToLowerInvariant()).ToList();
        return names.Count == 0 ? null : $"The builders have something new for you: {string.Join(" and ", names)}. See the computer.";
    }

    private static string? DescribeApprentice(WorkDay day) => day.DoneByApprentice.Count == 0 ? null
        : $"{Apprentice.Name} was here before school. Done: {string.Join(" and ", day.DoneByApprentice.Select(j => $"{j.CustomerName}'s {j.Device.Model.Name}"))}. "
            + $"(-{day.DoneByApprentice.Count * Apprentice.PayPerJob} kr)";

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
        : day.DayNumber == MarketDistrict.OpensOnDay ? "The road to the market square is open, and it's flea market day. It's there until you open the shop, and again tonight."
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
        var parts = day.DeliveredThisMorning.GroupBy(o => o.Part).ToList();
        if (parts.Count <= MostParts)
            return $"Delivery in the storage room: {string.Join(", ", parts.Select(g => $"{g.Sum(o => o.Quantity)}x {g.Key.DisplayName}"))}.";

        // The delivery note in the storage room has the whole list.
        var models = parts.Select(g => g.Key.Model.Name).Distinct().ToList();
        return $"{parts.Count} boxes in the storage room, with parts for {(models.Count > MostNames ? $"{models.Count} different models" : $"the {JoinNames(models)}")}.";
    }

    // Everything that is as promised fits in one sentence. What isn't gets one of its own.
    private static IEnumerable<string> DescribeMail(IReadOnlyList<UsedAd> ads)
    {
        var honest = ads.Where(a => !a.IsScam).ToList();
        if (honest.Count > MostNames)
            yield return $"{honest.Count} used devices came in the mail. They're waiting at your bench.";
        else if (honest.Count > 1)
            yield return $"The {JoinNames(honest.Select(a => a.Model.Name).ToList())} came in the mail. They're waiting at your bench.";

        foreach (var ad in honest.Count > 1 ? ads.Where(a => a.IsScam) : ads)
            yield return ad.Arrival;
    }

    private static string JoinNames(IReadOnlyList<string> names) =>
        names.Count == 1 ? names[0] : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]}";

    private static string? DescribeRequests(Workshop workshop) => workshop.Bookings.Requests.Count() switch
    {
        0 => null,
        1 => "Somebody wants to book a time. See the computer.",
        var count => $"{count} people want to book a time. See the computer."
    };
}
