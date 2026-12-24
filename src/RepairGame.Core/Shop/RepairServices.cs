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
        ComponentType.Keyboard or ComponentType.Fan => workshop.Upgrades.Has(UpgradeType.LaptopBench),
        _ => false
    };

    public static IReadOnlyList<ComponentType> Offered(int dayNumber, Workshop workshop) =>
        Enum.GetValues<ComponentType>()
            .Where(type => IsOffered(type, dayNumber, workshop))
            .ToList();

    /// <summary>Phones from the start. Tablets and laptops need the right equipment.</summary>
    public static IReadOnlyList<DeviceModel> OfferedModels(Workshop workshop) =>
        DeviceCatalog.All
            .Where(m => m.Category switch
            {
                DeviceCategory.Tablet => workshop.Upgrades.Has(UpgradeType.TabletKit),
                DeviceCategory.Laptop => workshop.Upgrades.Has(UpgradeType.LaptopBench),
                _ => true
            })
            .ToList();

    public static string DescribeUnlock(ComponentType type) => type switch
    {
        ComponentType.Screen => $"day {ScreenUnlockDay} or {ScreenUnlockReputation} reputation",
        ComponentType.Camera => $"{CameraUnlockReputation} reputation",
        ComponentType.Motherboard => "the Micro-soldering station upgrade",
        ComponentType.Keyboard or ComponentType.Fan => "the Laptop bench upgrade",
        _ => "always offered"
    };
}
