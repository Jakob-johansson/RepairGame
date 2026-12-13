using RepairGame.Core.Devices;
using RepairGame.Core.Economy;

namespace RepairGame.Core.Tests.Economy;

public class PriceListTests
{
    public static TheoryData<ComponentType> AllComponentTypes()
    {
        var data = new TheoryData<ComponentType>();
        foreach (var type in Enum.GetValues<ComponentType>())
            data.Add(type);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllComponentTypes))]
    public void Default_RepairPriceIsHigherThanPartCost(ComponentType type)
    {
        var prices = PriceList.Default();

        Assert.True(prices.GetRepairPrice(type) > prices.GetPartCost(type));
    }
}