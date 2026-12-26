namespace RepairGame.Core.Devices;

public class Device
{
    private readonly List<Component> _components;

    public DeviceModel Model { get; }
    public DeviceAssembly Assembly { get; }
    /// <summary>The motherboard up close, or null when it has never been to the soldering station.</summary>
    public Board? Board { get; internal set; }

    public IReadOnlyList<Component> Components => _components;
    public bool IsWorking => _components.All(c => !c.HasFault) && Assembly.IsClosed;

    public Device(DeviceModel model, IEnumerable<Component> components)
    {
        Model = model;
        Assembly = new DeviceAssembly(hasShield: !model.IsScrewed);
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
            isDirty: type == faultyComponent && fault == FaultType.Dirty,
            isCorroded: type == faultyComponent && fault == FaultType.Corroded)
        {
            Need = type == faultyComponent && fault is (FaultType.OffCentre or FaultType.DryPaste or FaultType.StuckDisc) ? fault : null
        });

        return new Device(model, components);
    }

    /// <summary>For used devices, where one or two parts can be broken.</summary>
    public static Device CreateBroken(DeviceModel model, ComponentType first, ComponentType? second) =>
        new(model, model.Components.Select(type => new Component(type, isBroken: type == first || type == second)));

    /// <summary>For customers with nothing wrong inside the phone.</summary>
    public static Device CreateWorking(DeviceModel model) => new(model, model.Components.Select(type => new Component(type)));

    public void ReplaceComponent(ComponentType type)
    {
        GetComponent(type).Replace();
        if (type == ComponentType.Motherboard)
            Board = null; // a new one, where every chip works
    }

    public Component GetComponent(ComponentType type) =>
        _components.FirstOrDefault(c => c.Type == type)
            ?? throw new InvalidOperationException($"{Model.Name} has no {type}.");
}
