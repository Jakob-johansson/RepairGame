namespace RepairGame.Core.Town;

/// <summary>Sun, rain or snow. It follows from the day number, so it never has to be saved.</summary>
public static class Weather
{
    /// <summary>A Thursday, so the first rain falls on an evening when Sune is open.</summary>
    public const int FirstRainyDay = 4;

    /// <summary>Fewer people go out in the rain...</summary>
    public const double ArrivalGapMultiplier = 1.2;

    /// <summary>...but those who do are in no hurry to leave.</summary>
    public const double PatienceMultiplier = 1.2;

    /// <summary>The first weekend is always dry, so the market square makes a good first impression.</summary>
    private const int ChangingFromDay = 8;

    private static double ChanceOf(Season season) => season switch
    {
        Season.Spring => 0.25,
        Season.Summer => 0.15,
        Season.Autumn => 0.45,
        _ => 0.5
    };

    public static bool IsRainy(int dayNumber) => IsWet(dayNumber) && Seasons.Of(dayNumber) != Season.Winter;

    /// <summary>In winter it snows instead. Nobody stays at home because of that. It always snows on the last day of the year.</summary>
    public static bool IsSnowy(int dayNumber) =>
        Seasons.Of(dayNumber) == Season.Winter && (IsWet(dayNumber) || Seasons.DayOfYear(dayNumber) == Seasons.DaysPerYear);

    private static bool IsWet(int dayNumber) =>
        dayNumber == FirstRainyDay
        || dayNumber >= ChangingFromDay && new Random(dayNumber * 7919).NextDouble() < ChanceOf(Seasons.Of(dayNumber));
}
