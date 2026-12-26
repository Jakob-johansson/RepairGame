using RepairGame.Core.Devices;

namespace RepairGame.Core.Shop;

public static class RepairServices
{
    public const int ScreenUnlockDay = 3;
    public const int ScreenUnlockReputation = 35;
    public const int CameraUnlockReputation = 45;

    public static bool IsOffered(ComponentType type, int dayNumber, Workshop workshop) => type switch
    {
        ComponentType.Battery or ComponentType.ChargingPort => true,
        ComponentType.Screen => dayNumber >= ScreenUnlockDay
                                || workshop.Reputation.Value >= ScreenUnlockReputation,
        ComponentType.Camera => workshop.Reputation.Value >= CameraUnlockReputation,
        ComponentType.Motherboard => workshop.Upgrades.Has(UpgradeType.MicroSolderingStation),
        ComponentType.Keyboard => workshop.Upgrades.Has(UpgradeType.LaptopBench),
        ComponentType.Fan => workshop.Upgrades.Has(UpgradeType.LaptopBench) || workshop.Upgrades.Has(UpgradeType.ConsoleCorner),
        ComponentType.Stick or ComponentType.CartridgeSlot or ComponentType.DiscDrive or ComponentType.PowerSupply
            => workshop.Upgrades.Has(UpgradeType.ConsoleCorner),
        _ => false
    };

    public static IReadOnlyList<ComponentType> Offered(int dayNumber, Workshop workshop) =>
        Enum.GetValues<ComponentType>()
            .Where(type => IsOffered(type, dayNumber, workshop))
            .ToList();

    /// <summary>Every model that has been released, if the shop has the equipment for it.</summary>
    public static IReadOnlyList<DeviceModel> OfferedModels(Workshop workshop) =>
        DeviceCatalog.All.Where(m => workshop.Knows(m) && CanRepair(m.Category, workshop)).ToList();

    /// <summary>Phones from the start. Everything else needs the right equipment.</summary>
    public static bool CanRepair(DeviceCategory category, Workshop workshop) => category switch
    {
        DeviceCategory.Tablet => workshop.Upgrades.Has(UpgradeType.TabletKit),
        DeviceCategory.Laptop => workshop.Upgrades.Has(UpgradeType.LaptopBench),
        DeviceCategory.Console => workshop.Upgrades.Has(UpgradeType.ConsoleCorner),
        _ => true
    };

    public static string DescribeUnlock(ComponentType type) => type switch
    {
        ComponentType.Screen => $"day {ScreenUnlockDay} or {ScreenUnlockReputation} reputation",
        ComponentType.Camera => $"{CameraUnlockReputation} reputation",
        ComponentType.Motherboard => "the Micro-soldering station upgrade",
        ComponentType.Keyboard => "the Laptop bench upgrade",
        ComponentType.Fan => "the Laptop bench or Console corner upgrade",
        ComponentType.Stick or ComponentType.CartridgeSlot or ComponentType.DiscDrive or ComponentType.PowerSupply => "the Console corner upgrade",
        _ => "always offered"
    };
}
