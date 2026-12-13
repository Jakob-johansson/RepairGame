using RepairGame.Core.Devices;

namespace RepairGame.Core.Economy;

public class PriceList
{
    private readonly Dictionary<ComponentType, (int PartCost, int RepairPrice)> _prices;

    public PriceList(Dictionary<ComponentType, (int PartCost, int RepairPrice)> prices)
    {
        _prices = prices;
    }

    public static PriceList Default() => new(new()
    {
        [ComponentType.Battery]      = (150, 399),
        [ComponentType.Screen]       = (400, 899),
        [ComponentType.ChargingPort] = (100, 349),
        [ComponentType.Motherboard]  = (900, 1799)
    });

    public int GetPartCost(ComponentType type) => _prices[type].PartCost;

    public int GetRepairPrice(ComponentType type) => _prices[type].RepairPrice;


}