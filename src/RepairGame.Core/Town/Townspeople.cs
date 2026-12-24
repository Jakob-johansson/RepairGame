namespace RepairGame.Core.Town;

/// <summary>A place in town where somebody can be met.</summary>
public enum TownPlace
{
    Home,
    Cafe,
    Bar,
    Park,
    BusStop,
    NoticeBoard,
    Market
}

/// <summary>
/// Where people are, every morning and evening of the week. The same person is in the same place every Tuesday,
/// so the player can learn their habits. There is never more than one of them in the same place.
/// </summary>
public static class Townspeople
{
    /// <summary>One week from Monday to Sunday.</summary>
    private sealed record Week(TownPlace[] Mornings, TownPlace[] Evenings);

    private static readonly Dictionary<string, Week> Weeks = new()
    {
        // Has all the time in the world, and shares it with everybody.
        ["Agneta"] = new(
            [TownPlace.Cafe, TownPlace.NoticeBoard, TownPlace.Cafe, TownPlace.Park, TownPlace.NoticeBoard, TownPlace.Cafe, TownPlace.NoticeBoard],
            [TownPlace.NoticeBoard, TownPlace.Cafe, TownPlace.Park, TownPlace.Cafe, TownPlace.Cafe, TownPlace.Park, TownPlace.Cafe]),

        // Takes the bus to work, and sits in the cafe when somebody else has the children.
        ["Lisa"] = new(
            [TownPlace.BusStop, TownPlace.BusStop, TownPlace.BusStop, TownPlace.Cafe, TownPlace.BusStop, TownPlace.Market, TownPlace.Cafe],
            [TownPlace.Cafe, TownPlace.Park, TownPlace.Cafe, TownPlace.BusStop, TownPlace.Park, TownPlace.Cafe, TownPlace.BusStop]),

        // Buys vegetables in the morning, and listens to the radio in the evening.
        ["Mehmet"] = new(
            [TownPlace.Market, TownPlace.Park, TownPlace.Market, TownPlace.Market, TownPlace.Market, TownPlace.NoticeBoard, TownPlace.Home],
            [TownPlace.Bar, TownPlace.Market, TownPlace.Bar, TownPlace.Market, TownPlace.Bar, TownPlace.NoticeBoard, TownPlace.Bar]),

        // Mornings are not for him, except when Thursday night never ended.
        ["Kevin"] = new(
            [TownPlace.Home, TownPlace.Home, TownPlace.Home, TownPlace.Home, TownPlace.Park, TownPlace.Home, TownPlace.Home],
            [TownPlace.Park, TownPlace.Bar, TownPlace.BusStop, TownPlace.Bar, TownPlace.BusStop, TownPlace.Bar, TownPlace.Park]),

        // Behind his counter in the evening, so only the mornings are his own.
        [Bar.OwnerName] = new(
            [TownPlace.Park, TownPlace.Cafe, TownPlace.Park, TownPlace.NoticeBoard, TownPlace.Cafe, TownPlace.Park, TownPlace.Park],
            Enumerable.Repeat(TownPlace.Home, 7).ToArray())
    };

    public static IReadOnlyCollection<string> Names => Weeks.Keys;

    /// <summary>Where somebody is. In the rain everyone without a roof over their head stays at home.</summary>
    public static TownPlace WhereIs(string person, int dayNumber, bool isEvening)
    {
        // Day 1 is a Monday.
        var weekday = (dayNumber - 1) % 7;
        var place = (isEvening ? Weeks[person].Evenings : Weeks[person].Mornings)[weekday];

        return Weather.IsRainy(dayNumber) && IsWithoutRoof(place) ? TownPlace.Home : place;
    }

    /// <summary>Who the player meets here, or null when nobody is around.</summary>
    public static string? FindAt(TownPlace place, int dayNumber, bool isEvening) =>
        Names.FirstOrDefault(p => WhereIs(p, dayNumber, isEvening) == place);

    private static bool IsWithoutRoof(TownPlace place) =>
        place is TownPlace.Park or TownPlace.NoticeBoard or TownPlace.Market;
}
