namespace RepairGame.Core.Devices;

public static class DeviceCatalog
{
    private static readonly ComponentType[] BasicPhoneParts =
    {
        ComponentType.Battery,
        ComponentType.Screen,
        ComponentType.ChargingPort,
        ComponentType.Motherboard
    };

    public static DeviceModel Qelvo3 { get; } =
        new("qelvo-3", "Qelvo 3", DeviceCategory.Phone, PriceTier.Budget, BasicPhoneParts);

    public static DeviceModel PomeloX { get; } =
        new("pomelo-x", "Pomelo X", DeviceCategory.Phone, PriceTier.Mid, BasicPhoneParts);

    public static DeviceModel Qelvo4Pro { get; } =
        new("qelvo-4-pro", "Qelvo 4 Pro", DeviceCategory.Phone, PriceTier.Flagship,
            BasicPhoneParts.Append(ComponentType.Camera).ToArray());

    public static IReadOnlyList<DeviceModel> All { get; } = new[] { Qelvo3, PomeloX, Qelvo4Pro };

    public static DeviceModel Get(string id) => All.Single(m => m.Id == id);

}
