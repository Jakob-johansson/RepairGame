namespace RepairGame.Core.Devices;

public class Device
{
    private readonly List<Component> _components;

    public DeviceModel Model { get; }
    public DeviceAssembly Assembly { get; } = new();
    public IReadOnlyList<Component> Components => _components;
    public bool IsWorking => _components.All(c => !c.IsBroken && !c.IsDirty) && Assembly.IsClosed;

    public Device(DeviceModel model, IEnumerable<Component> components)
    {
        Model = model;
        _components = components.ToList();

        var unknown = _components.FirstOrDefault(c => !model.Components.Contains(c.Type));
        if (unknown is not null)
            throw new ArgumentException($"{model.Name} has no {unknown.Type}.", nameof(components));
    }

    public static Device CreateWithFault(
       DeviceModel model,
       ComponentType faultyComponent,
       FaultType fault = FaultType.Broken)
    {
        if (!model.Components.Contains(faultyComponent))
            throw new ArgumentException($"{model.Name} has no {faultyComponent}.", nameof(faultyComponent));

        var components = model.Components.Select(type => new Component(
            type,
            isBroken: type == faultyComponent && fault == FaultType.Broken,
            isDirty: type == faultyComponent && fault == FaultType.Dirty));

        return new Device(model, components);
    }

    public bool TestComponent(ComponentType type) => GetComponent(type).Test();

    public void ReplaceComponent(ComponentType type) => GetComponent(type).Replace();

    public Component GetComponent(ComponentType type) =>
        _components.FirstOrDefault(c => c.Type == type)
            ?? throw new InvalidOperationException($"{Model.Name} has no {type}.");
}
