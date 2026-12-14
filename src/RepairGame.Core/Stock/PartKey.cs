using RepairGame.Core.Devices;

namespace RepairGame.Core.Stock;

public record PartKey(string ModelId, ComponentType Component)
{
    public static PartKey For(DeviceModel model, ComponentType component) =>
        new(model.Id, component);

    public DeviceModel Model => DeviceCatalog.Get(ModelId);

    public string DisplayName => $"{Model.Name} {Component}";
}
