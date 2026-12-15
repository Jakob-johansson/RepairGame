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
        _ => false
    };

    public static IReadOnlyList<ComponentType> Offered(int dayNumber, Workshop workshop) =>
        Enum.GetValues<ComponentType>()
            .Where(type => IsOffered(type, dayNumber, workshop))
            .ToList();

    public static string DescribeUnlock(ComponentType type) => type switch
    {
        ComponentType.Screen => $"day {ScreenUnlockDay} or {ScreenUnlockReputation} reputation",
        ComponentType.Camera => $"{CameraUnlockReputation} reputation",
        ComponentType.Motherboard => "the Micro-soldering station upgrade",
        _ => "always offered"
    };
}
