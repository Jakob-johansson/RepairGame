using RepairGame.Core.Days;

namespace RepairGame.Core.Shop;

/// <summary>The rent for the shop, collected every Sunday night. A bigger shop costs more.</summary>
public static class Rent
{
    public const int Base = 500;
    public const int LateFee = 100;

    public static bool IsRentDay(int dayNumber) => Calendar.WeekdayOf(dayNumber) == DayOfWeek.Sunday;

    /// <summary>0 on the rent day itself.</summary>
    public static int DaysUntilRent(int dayNumber) => (7 - dayNumber % 7) % 7;

    public static int WeeklyAmount(ShopUpgrades upgrades) =>
        Base
        + (upgrades.Has(UpgradeType.MarketStall) ? 400 : 0)
        + (upgrades.Has(UpgradeType.Expansion) ? 1000 : 0)
        + (upgrades.Has(UpgradeType.GrandShop) ? 2000 : 0);
}

/// <param name="Amount">The rent, plus anything owed from before.</param>
public record RentResult(int Amount, bool IsPaid);
