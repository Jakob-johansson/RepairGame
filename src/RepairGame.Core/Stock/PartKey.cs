using RepairGame.Core.Devices;

namespace RepairGame.Core.Stock;

public record PartKey(string ModelId, ComponentType Component)
{
    public static PartKey For(DeviceModel model, ComponentType component) =>
        new(model.Id, component);

    public DeviceModel Model => DeviceCatalog.Get(ModelId);

    // The names on a box of parts start with a capital letter.
    private static string ShortNameOf(ComponentType type) => type is ComponentType.CartridgeSlot or ComponentType.DiscDrive or ComponentType.PowerSupply
        ? char.ToUpperInvariant(type.Name()[0]) + type.Name()[1..]
        : type.ToString();

    public string DisplayName => $"{Model.Name} {ShortNameOf(Component)}";
}
