using RepairGame.Core.Devices;

namespace RepairGame.Core.Economy;

public class PriceList
{
    private readonly Dictionary<ComponentType, (int PartCost, int RepairPrice)> _basePrices;
    private readonly Dictionary<PriceTier, double> _tierMultipliers;

    public int QuickFixPrice { get; }

    public PriceList(
        Dictionary<ComponentType, (int PartCost, int RepairPrice)> basePrices,
        Dictionary<PriceTier, double> tierMultipliers,
        int quickFixPrice = 149)
    {
        _basePrices = basePrices;
        _tierMultipliers = tierMultipliers;
        QuickFixPrice = quickFixPrice;
    }

    public static PriceList Default() => new(
        new()
        {
            [ComponentType.Battery] = (150, 399),
            [ComponentType.Screen] = (400, 899),
            [ComponentType.ChargingPort] = (100, 349),
            [ComponentType.Motherboard] = (900, 1799),
            [ComponentType.Camera] = (250, 599)
        },
        new()
        {
            [PriceTier.Budget] = 0.7,
            [PriceTier.Mid] = 1.0,
            [PriceTier.Flagship] = 1.6
        });

    public int GetPartCost(DeviceModel model, ComponentType type) =>
        Scale(_basePrices[type].PartCost, model.Tier);

    public int GetRepairPrice(DeviceModel model, ComponentType type) =>
        Scale(_basePrices[type].RepairPrice, model.Tier);

    private int Scale(int price, PriceTier tier) =>
        (int)Math.Round(price * _tierMultipliers[tier]);
}
