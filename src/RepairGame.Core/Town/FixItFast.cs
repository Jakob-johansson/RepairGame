using RepairGame.Core.Days;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;

namespace RepairGame.Core.Town;

/// <summary>
/// The big chain at the end of Main Street. Cheaper and faster, but not better.
/// A good reputation is what keeps customers from going there.
/// </summary>
public static class FixItFast
{
    /// <summary>The builders arrive, so nobody is surprised two days later.</summary>
    public const int BuildsFromDay = 8;
    public const int OpensOnDay = 10;

    public const DayOfWeek SaleDay = DayOfWeek.Thursday;

    /// <summary>Their price compared to the player's.</summary>
    public const double PriceShare = 0.75;

    public const double HaggleChance = 0.25;
    public const double HaggleChanceOnSale = 0.5;
    public const double RescueChance = 0.12;

    /// <summary>What people pay to have it done properly the second time.</summary>
    public const double RescueBonus = 1.15;

    private const double WorstGap = 0.4;
    private const double SaleGap = 1.2;

    public static bool IsBuilding(int day) => day is >= BuildsFromDay and < OpensOnDay;
    public static bool IsOpen(int day) => day >= OpensOnDay;
    public static bool HasSale(int day) => IsOpen(day) && Calendar.WeekdayOf(day) == SaleDay;

    /// <summary>Viggo sends people over instead of competing for them, once the player has helped him.</summary>
    public static bool HasTruce(Workshop workshop) =>
        workshop.Relationships.GetLastPickupDay(ViggoStory.Name) > 0;

    /// <summary>How much longer it takes between customers. 1 means that the chain makes no difference.</summary>
    public static double ArrivalGapMultiplier(int day, Workshop workshop)
    {
        if (!IsOpen(day) || HasTruce(workshop))
            return 1;

        var lost = 1 + WorstGap * (1 - workshop.Reputation.Value / (double)Reputation.Max);
        return HasSale(day) ? lost * SaleGap : lost;
    }

    /// <summary>What the customer says it costs over there, in whole tens.</summary>
    public static int PriceFor(int price) => (int)Math.Round(price * PriceShare / 10) * 10;

    /// <summary>How likely it is that a customer stays when the player explains why it costs more.</summary>
    public static double ConvinceChance(Reputation reputation) =>
        0.35 + 0.6 * reputation.Value / Reputation.Max;
}
