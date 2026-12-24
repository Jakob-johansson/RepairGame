using RepairGame.Core.Days;

namespace RepairGame.Core.Town;

public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter
}

/// <summary>A year is 56 days, two weeks for each season. It follows from the day number, so it never has to be saved.</summary>
public static class Seasons
{
    public const int DaysPerSeason = 14;
    public const int DaysPerYear = DaysPerSeason * 4;

    public static Season Of(int dayNumber) => (Season)((dayNumber - 1) / DaysPerSeason % 4);

    /// <summary>The first year is 1.</summary>
    public static int YearOf(int dayNumber) => (dayNumber - 1) / DaysPerYear + 1;

    /// <summary>From 1 to 56.</summary>
    public static int DayOfYear(int dayNumber) => (dayNumber - 1) % DaysPerYear + 1;

    public static bool IsFirstDay(int dayNumber) => (dayNumber - 1) % DaysPerSeason == 0;

    /// <summary>In summer people are at the beach, and before Christmas everybody needs everything at once.</summary>
    public static double ArrivalGapMultiplier(int dayNumber) => Of(dayNumber) switch
    {
        Season.Summer => 1.1,
        Season.Winter => 0.9,
        _ => 1
    };

    /// <summary>What the player reads on the first morning. Null in the very first spring, when there is enough to read.</summary>
    public static string? Announce(int dayNumber) =>
        !IsFirstDay(dayNumber) || dayNumber == 1 ? null : Of(dayNumber) switch
        {
            Season.Spring => "Spring again! People are cleaning out their drawers.",
            Season.Summer => "It's summer! Expect sand in the ports and phones that sat in the sun.",
            Season.Autumn => "Autumn is here. Rain gets into pockets, and green crust onto contacts.",
            _ => "The first snow! Batteries hate the cold, and screens hate the ice."
        };
}
