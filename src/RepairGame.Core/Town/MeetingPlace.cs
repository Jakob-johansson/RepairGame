using RepairGame.Core.Days;

namespace RepairGame.Core.Town;

/// <summary>Where somebody in town waits for the player.</summary>
public enum MeetingPlace
{
    Mailbox,
    Cafe,
    Park,
    Market,
    Bar
}

public static class MeetingPlaces
{
    /// <summary>The first day the player can get there.</summary>
    public static int OpensOnDay(this MeetingPlace place) => place switch
    {
        MeetingPlace.Cafe => Cafe.OpensOnDay,
        MeetingPlace.Park => Park.OpensOnDay,
        MeetingPlace.Market => MarketDistrict.OpensOnDay,
        MeetingPlace.Bar => Bar.OpensOnDay,
        _ => 1
    };

    /// <summary>Nobody waits in the rain. They sit in the cafe instead, where the player can see them from the street.</summary>
    public static MeetingPlace InWeather(this MeetingPlace place, int dayNumber) =>
        Weather.IsRainy(dayNumber) && place is not MeetingPlace.Bar ? MeetingPlace.Cafe : place;

    /// <summary>The bar is only open in the evening. Everywhere else they are there before and after work.</summary>
    public static bool IsAnybodyThere(this MeetingPlace place, WorkDay day) =>
        TownHours.CanGoOut(day) && (place != MeetingPlace.Bar || TownHours.IsEvening(day));

    public static string Describe(this MeetingPlace place) => place switch
    {
        MeetingPlace.Cafe => "In the cafe",
        MeetingPlace.Park => "By the lake",
        MeetingPlace.Market => "On the market square",
        MeetingPlace.Bar => "In the bar, evenings",
        _ => "By the mailbox"
    };

    /// <summary>For something that lies there.</summary>
    public static string DescribeSearch(this MeetingPlace place) => place switch
    {
        MeetingPlace.Park => "Somewhere by the lake",
        MeetingPlace.Market => "Somewhere on the square",
        _ => "Somewhere on Main Street"
    };
}
