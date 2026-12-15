namespace RepairGame.Core.Devices;

public class Component
{
    public ComponentType Type { get; }
    public bool IsBroken { get; private set; }
    public bool IsDirty { get; private set; }
    public bool IsTested { get; private set; }
    public bool IsReplaced { get; private set; }

    public Component(ComponentType type, bool isBroken = false, bool isDirty = false)
    {
        Type = type;
        IsBroken = isBroken;
        IsDirty = isDirty;
    }

    public bool Test()
    {
        IsTested = true;
        return !IsBroken;
    }

    internal void Clean() => IsDirty = false;

    internal void Break()
    {
        IsBroken = true;
        IsTested = false;
        IsReplaced = false;
    }

    public void Replace()
    {
        if (IsReplaced)
            throw new InvalidOperationException($"{Type} has already been replaced.");

        IsBroken = false;
        IsDirty = false;
        IsTested = true;
        IsReplaced = true;
    }
}
