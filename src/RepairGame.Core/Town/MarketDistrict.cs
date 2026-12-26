using RepairGame.Core.Days;

namespace RepairGame.Core.Town;

/// <summary>The second part of town, at the end of Main Street.</summary>
public static class MarketDistrict
{
    /// <summary>The first Saturday, so there is a flea market to see on the first visit.</summary>
    public const int OpensOnDay = 6;

    public static bool IsRoadOpen(int dayNumber) => dayNumber >= OpensOnDay;
}

/// <summary>Cheap things on Saturdays, sold by people who promise a lot.</summary>
public static class FleaMarket
{
    public static bool IsOpen(WorkDay day) =>
        MarketDistrict.IsRoadOpen(day.DayNumber)
        && TownHours.CanGoOut(day)
        && Calendar.WeekdayOf(day.DayNumber) == DayOfWeek.Saturday;
}

/// <summary>Nilla sells parts over the counter. No waiting for a delivery, but she charges for it.</summary>
public static class PartsDealer
{
    public const string OwnerName = "Nilla";
    public const double Markup = 1.25;

    /// <summary>What she takes for a part from a dead device, compared to a new one.</summary>
    public const double UsedPriceShare = 0.4;

    /// <summary>How many of them don't work. She says it herself.</summary>
    public const double DeadShare = 0.2;

    /// <summary>How big the chance is that she has a used one of a certain part today.</summary>
    public const double UsedChance = 0.4;

    /// <summary>What she pays for an old part, whatever it is.</summary>
    public const int ScrapPrice = 15;

    public static bool IsOpen(WorkDay day) =>
        MarketDistrict.IsRoadOpen(day.DayNumber)
        && TownHours.CanGoOut(day)
        && Calendar.WeekdayOf(day.DayNumber) != DayOfWeek.Sunday;
}
