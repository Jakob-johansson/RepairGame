using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Shop;

public class UpgradeTests
{
    private static Workshop CreateWorkshop(int balance = 10_000, int reputation = 100) =>
        new(new Wallet(balance), PriceList.Default(), new Reputation(reputation));

    public static TheoryData<UpgradeType> AllUpgradeTypes()
    {
        var data = new TheoryData<UpgradeType>();
        foreach (var type in Enum.GetValues<UpgradeType>())
            data.Add(type);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllUpgradeTypes))]
    public void Catalog_HasExactlyOneEntryPerUpgradeType(UpgradeType type)
    {
        Assert.Single(UpgradeCatalog.All, u => u.Type == type);
    }

    [Fact]
    public void BuyUpgrade_SpendsMoneyAndOwnsUpgrade()
    {
        var workshop = CreateWorkshop();
        var chairs = UpgradeCatalog.Get(UpgradeType.WaitingChairs);

        workshop.BuyUpgrade(UpgradeType.WaitingChairs);

        Assert.True(workshop.Upgrades.Has(UpgradeType.WaitingChairs));
        Assert.Equal(10_000 - chairs.Cost, workshop.Wallet.Balance);
    }

    [Fact]
    public void BuyUpgrade_Twice_Throws()
    {
        var workshop = CreateWorkshop();
        workshop.BuyUpgrade(UpgradeType.WaitingChairs);

        Assert.False(workshop.CanBuy(UpgradeType.WaitingChairs));
        Assert.Throws<InvalidOperationException>(() => workshop.BuyUpgrade(UpgradeType.WaitingChairs));
    }

    [Fact]
    public void BuyUpgrade_WithTooLowReputation_Throws()
    {
        var workshop = CreateWorkshop(reputation: 30);

        Assert.False(workshop.CanBuy(UpgradeType.ShopSign));
        Assert.Throws<InvalidOperationException>(() => workshop.BuyUpgrade(UpgradeType.ShopSign));
    }

    [Fact]
    public void BuyUpgrade_WithoutEnoughMoney_ThrowsAndKeepsBalance()
    {
        var workshop = CreateWorkshop(balance: 100);

        Assert.Throws<InvalidOperationException>(() => workshop.BuyUpgrade(UpgradeType.WaitingChairs));
        Assert.Equal(100, workshop.Wallet.Balance);
    }

    [Fact]
    public void BulkSupplier_MakesPartsCheaper()
    {
        var workshop = CreateWorkshop();
        var before = workshop.GetPartCost(DeviceCatalog.PomeloX, ComponentType.Battery);

        workshop.BuyUpgrade(UpgradeType.BulkSupplier);

        Assert.Equal(
            (int)Math.Round(before * 0.8),
            workshop.GetPartCost(DeviceCatalog.PomeloX, ComponentType.Battery));
    }

    [Fact]
    public void Renovation_RaisesPriceMultiplier()
    {
        var workshop = CreateWorkshop();
        var before = workshop.PriceMultiplier;

        workshop.BuyUpgrade(UpgradeType.Renovation);

        Assert.Equal(before * 1.1, workshop.PriceMultiplier, precision: 6);
    }

    [Fact]
    public void ShopSign_ShortensArrivalGap()
    {
        var workshop = CreateWorkshop();
        var before = workshop.ArrivalGapMultiplier;

        workshop.BuyUpgrade(UpgradeType.ShopSign);

        Assert.True(workshop.ArrivalGapMultiplier < before);
    }

    [Fact]
    public void WaitingChairs_MakeCustomersMorePatient()
    {
        var workshop = CreateWorkshop();
        workshop.BuyUpgrade(UpgradeType.WaitingChairs);
        var random = new Random(1);
        var generator = new RepairJobGenerator(random, PriceList.Default());

        var day = new WorkDay(1, workshop, generator, random);
        day.OpenShop();

        // Base patience is 60–120 min, so with chairs it must be at least 78
        Assert.True(day.Queue[0].Patience >= 78);
    }
}
