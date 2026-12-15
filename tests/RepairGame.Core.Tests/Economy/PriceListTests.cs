using RepairGame.Core.Devices;
using RepairGame.Core.Economy;

namespace RepairGame.Core.Tests.Economy;

public class PriceListTests
{
    public static TheoryData<string, ComponentType> AllParts()
    {
        var data = new TheoryData<string, ComponentType>();
        foreach (var model in DeviceCatalog.All)
            foreach (var type in model.Components)
                data.Add(model.Id, type);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllParts))]
    public void Default_RepairPriceIsHigherThanPartCost(string modelId, ComponentType type)
    {
        var prices = PriceList.Default();
        var model = DeviceCatalog.Get(modelId);

        Assert.True(prices.GetRepairPrice(model, type) > prices.GetPartCost(model, type));
    }

    [Fact]
    public void FlagshipParts_CostMoreThanBudgetParts()
    {
        var prices = PriceList.Default();

        Assert.True(
            prices.GetPartCost(DeviceCatalog.Qelvo4Pro, ComponentType.Screen) >
                       prices.GetPartCost(DeviceCatalog.Qelvo3, ComponentType.Screen));
    }

    [Fact]
    public void QuickFixPrice_IsCheaperThanAnyRepair()
    {
        var prices = PriceList.Default();
        var cheapestRepair = DeviceCatalog.All
            .SelectMany(m => m.Components.Select(t => prices.GetRepairPrice(m, t)))
            .Min();

        Assert.True(prices.QuickFixPrice < cheapestRepair);
    }
}
