namespace RepairGame.Core.Devices;

public class Component
{
    public ComponentType Type { get; }
    public bool IsBroken { get; private set; }

    public Component(ComponentType type, bool isBroken = false)
    {
        Type = type;
        IsBroken = isBroken;
    }

    public void Replace() => IsBroken = false;
}