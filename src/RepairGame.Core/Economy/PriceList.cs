using RepairGame.Core.Devices;

namespace RepairGame.Core.Economy;

public class PriceList
{
    private readonly Dictionary<ComponentType, (int PartCost, int RepairPrice)> _basePrices;
    private readonly Dictionary<PriceTier, double> _tierMultipliers;

    public int QuickFixPrice { get; }
    public const int AppHelpPrice = 129;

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
            [ComponentType.Motherboard] = (900, 1299),
            [ComponentType.Camera] = (250, 599),
            [ComponentType.Keyboard] = (200, 549),
            [ComponentType.Fan] = (120, 429),
            [ComponentType.Stick] = (70, 349),
            [ComponentType.CartridgeSlot] = (90, 379),
            [ComponentType.DiscDrive] = (280, 699),
            [ComponentType.PowerSupply] = (190, 529),
            [ComponentType.Crown] = (60, 329),
            [ComponentType.Sensor] = (160, 449)
        },
        new()
        {
            [PriceTier.Budget] = 0.7,
            [PriceTier.Mid] = 1.0,
            [PriceTier.Flagship] = 1.6
        });

    public int GetPartCost(DeviceModel model, ComponentType type) =>
        Scale(_basePrices[type].PartCost, model);

    public int GetRepairPrice(DeviceModel model, ComponentType type) =>
        Scale(_basePrices[type].RepairPrice, model);

    /// <summary>Bigger devices cost more, both to repair and to buy.</summary>
    public static double SizeMultiplier(DeviceCategory category) => category switch
    {
        DeviceCategory.Tablet => 1.2,
        DeviceCategory.Laptop => 1.3,
        _ => 1.0
    };

    private int Scale(int price, DeviceModel model) =>
        (int)Math.Round(price * _tierMultipliers[model.Tier] * SizeMultiplier(model.Category));
}
