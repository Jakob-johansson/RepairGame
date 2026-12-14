namespace RepairGame.Core.Devices;

public record DeviceModel(
    string Id,
    string Name,
    DeviceCategory Category,
    PriceTier Tier,
    IReadOnlyList<ComponentType> Components);
