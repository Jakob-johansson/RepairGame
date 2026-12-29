using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Town;

/// <summary>A day that isn't quite like the others. It changes who comes in and what is wrong, but never what the player has to do.</summary>
/// <param name="News">What the player reads in the morning.</param>
/// <param name="Memory">One sentence for the diary.</param>
/// <param name="Gap">Below 1 is more customers, above 1 is fewer.</param>
/// <param name="Pay">What people pay compared with an ordinary day.</param>
/// <param name="Part">What many of them have broken.</param>
/// <param name="AppHelp">How often they need help with their apps, or null for the usual.</param>
/// <param name="Season">Only then. Null is all year.</param>
/// <param name="IsOutdoors">Only when it's dry.</param>
public record TownDay(
    string Id, string News, string Memory, double Gap = 1, double Patience = 1, double Pay = 1,
    DeviceCategory? Category = null, ComponentType? Part = null, PriceTier? Tier = null, double? AppHelp = null, Season? Season = null,
    bool IsOutdoors = false, bool IsSchoolDay = false)
{
    /// <summary>Many of today's customers have the same kind of device, or the same thing broken.</summary>
    public bool HasFocus => Category is not null || Part is not null || Tier is not null;

    public bool Fits(DeviceModel model) =>
        (Category is null || model.Category == Category)
        && (Tier is null || model.Tier == Tier)
        && (Part is not { } part || model.Components.Contains(part));
}

/// <summary>
/// About two days a week something happens in town. It follows from the day number, so it never has to be saved,
/// and it can be known the day before.
/// </summary>
public static class TownDays
{
    public const int FromDay = 11;

    /// <summary>How many of the customers have to do with it. The others have ordinary lives.</summary>
    public const double FocusChance = 0.6;

    public static IReadOnlyList<TownDay> All { get; } =
    [
        new("photo_day", "It's photo day at the school. Nine hundred selfies, and at least ten drops.", "Photo day at the school.",
            Part: ComponentType.Screen, IsSchoolDay: true),
        new("bus_tour", "A bus full of tourists has stopped on Main Street. They have an hour, and no patience.", "A whole bus came through the door.",
            Gap: 0.7, Patience: 0.8, Pay: 1.1),
        new("update_day", "A big update came during the night. Nobody can find anything any more.", "The day of the big update.", AppHelp: 0.6),
        new("thunder", "It thundered all night. Everything that was plugged in is coming to see you.", "Everybody's chargers met the thunder.",
            Part: ComponentType.ChargingPort),
        new("pay_day", "It's pay day. People finally fix the thing they've been living with.", "Pay day. Everybody was generous.", Gap: 0.9, Pay: 1.1),
        new("power_cut", "The power is out on half of the street. People are at home, looking for candles.", "The power was out on half of the street.",
            Gap: 1.35, Patience: 1.5, Part: ComponentType.Battery),
        new("class_trip", "Class 3B is on a trip today, and your window is on the list.", "Class 3B looked at me through the window for an hour.",
            Gap: 1.1, Patience: 1.3, IsSchoolDay: true),
        new("football", "The big match is on tonight. Whatever isn't charged has to be charged before that.", "The big match. We lost, with style.",
            Gap: 0.85, Part: ComponentType.Battery),
        new("dog_show", "There is a dog show in the park. A phone tastes like the person who owns it, apparently.", "The dog show. So many teeth marks.",
            Part: ComponentType.Screen, Gap: 0.95, IsOutdoors: true),
        new("old_treasures", "The newspaper wrote that old phones last longest. Everybody has looked in their drawer.", "Everybody brought their oldest phone.",
            Tier: PriceTier.Budget, Gap: 0.9),
        new("fancy_party", "There is a wedding in the big house on the hill. The guests have expensive phones, and thin pockets.", "Half a wedding came by.",
            Tier: PriceTier.Flagship, Pay: 1.1),
        new("exam_week", "It's exam week. Every laptop in town is trying to die.", "Exam week. I have never been thanked so much.",
            Category: DeviceCategory.Laptop, Patience: 0.9, IsSchoolDay: true),
        new("game_weekend", "The new Frog Racer is out. Every console in town has been carried out of its cupboard.", "Frog Racer day. I heard the music in my sleep.",
            Category: DeviceCategory.Console, Gap: 0.9),
        new("cooking_show", "They cooked from tablets on TV yesterday. Today, so has everybody else.", "There was flour in everything.",
            Category: DeviceCategory.Tablet),
        new("beach_day", "The first really hot day. Everybody is at the lake, and so are their phones.", "The hottest day. Sand everywhere.",
            Gap: 1.2, Patience: 1.2, Season: Season.Summer, IsOutdoors: true),
        new("concert", "There is a concert by the lake tonight. Thirty thousand photos of somebody's back.", "The concert by the lake.",
            Gap: 0.85, Part: ComponentType.Battery, Season: Season.Summer, IsOutdoors: true),
        new("fog", "You can't see across the street. The ones who find you will be glad to be indoors.", "Fog. People stayed, just to stay.",
            Gap: 1.25, Patience: 1.6, Season: Season.Autumn, IsOutdoors: true),
        new("ice_rink", "They have opened the ice rink. Knees, elbows and screens.", "The ice rink opened.",
            Gap: 0.9, Part: ComponentType.Screen, Season: Season.Winter)
    ];

    /// <summary>What happens today, or null on an ordinary day. Without the tools for it, it's an ordinary day too.</summary>
    public static TownDay? On(int dayNumber, Workshop workshop) =>
        Find(dayNumber) is { } town && (town.Category is not { } category || RepairServices.CanRepair(category, workshop)) ? town : null;

    // A new order every year, and nothing comes twice in the same one. What doesn't fit today waits for its turn.
    private static TownDay? Find(int dayNumber)
    {
        if (!IsEventDay(dayNumber))
            return null;

        var waiting = All.ToArray();
        new Random(Seasons.YearOf(dayNumber) * 6151).Shuffle(waiting);
        var left = waiting.ToList();
        for (var day = dayNumber - Seasons.DayOfYear(dayNumber) + 1; ; day++)
        {
            if (!IsEventDay(day))
                continue;
            var town = left.FirstOrDefault(e => FitsDay(e, day));
            if (day == dayNumber || town is null)
                return town;
            left.Remove(town);
        }
    }

    private static bool IsEventDay(int dayNumber) =>
        dayNumber >= FromDay && DaysOf(WeekOf(dayNumber)).Contains(dayNumber);

    private static bool FitsDay(TownDay town, int dayNumber) =>
        (town.Season is null || town.Season == Seasons.Of(dayNumber))
        && !(town.IsOutdoors && (Weather.IsRainy(dayNumber) || Weather.IsSnowy(dayNumber)))
        && !(town.IsSchoolDay && Calendar.WeekdayOf(dayNumber) == DayOfWeek.Saturday);

    private static int WeekOf(int dayNumber) => (dayNumber - 1) / 7;

    // One day from Monday to Wednesday and one from Thursday to Saturday, so there is never a whole week without anything.
    // Never on a Sunday, when the rent is enough to think about.
    private static IEnumerable<int> DaysOf(int week)
    {
        var random = new Random(week * 7717 + 3);
        foreach (var firstDay in new[] { week * 7 + 1, week * 7 + 4 })
        {
            var days = Enumerable.Range(firstDay, 3).Where(d => !HasItsOwnNews(d)).ToArray();
            yield return days[random.Next(days.Length)];
        }
    }

    private static bool HasItsOwnNews(int dayNumber) =>
        Seasons.IsFirstDay(dayNumber) || Seasons.DayOfYear(dayNumber) is Seasons.DaysPerYear or ChristmasMarket.FirstDayOfYear;
}
