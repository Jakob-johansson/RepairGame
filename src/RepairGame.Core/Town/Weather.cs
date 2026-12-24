namespace RepairGame.Core.Town;

/// <summary>Sun or rain. It follows from the day number, so it never has to be saved.</summary>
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

    private const double RainChance = 0.25;

    public static bool IsRainy(int dayNumber) =>
        dayNumber == FirstRainyDay
        || dayNumber >= ChangingFromDay && new Random(dayNumber * 7919).NextDouble() < RainChance;
}
