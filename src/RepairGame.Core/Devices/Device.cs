namespace RepairGame.Core.Devices;

public class Device
{
    private readonly List<Component> _components;

    public string Model { get; }
    public IReadOnlyList<Component> Components => _components;
    public bool IsWorking => _components.All(c => !c.IsBroken);

    public Device(string model, IEnumerable<Component> components)
    {
        Model = model;
        _components = components.ToList();
    }

    public void ReplaceComponent(ComponentType type)
    {
        var component = _components.FirstOrDefault(c => c.Type == type)
            ?? throw new InvalidOperationException($"{Model} has no {type}.");
        component.Replace();
    }
}