namespace RepairGame.Core.Devices;

/// <summary>The spot on the chip below the fan of a console, while the fan is out.</summary>
public enum PasteState
{
    Old,
    Wiped,
    Fresh
}

/// <summary>The rubber ring below the back of a watch. An old one never gets tight again.</summary>
public enum SealState
{
    Old,
    Gone,

    /// <summary>A new one lies in its groove, but has only been pressed down in some places, if any.</summary>
    Loose,
    Pressed
}

public class DeviceAssembly
{
    private readonly HashSet<ComponentType> _disconnected = new();
    private readonly HashSet<ComponentType> _removed = new();

    public bool IsHeated { get; private set; }
    public bool IsOpen { get; private set; }
    public bool IsShieldOn { get; private set; }
    public bool IsClosed => !IsOpen;

    // How far the player has come with putting it together again by hand. Not saved: then the glue has dried.
    public bool IsShieldBack { get; private set; }
    public bool IsGlued { get; private set; }

    /// <summary>The cover of a laptop lies in its place, but without its screws.</summary>
    public bool IsCoverOn { get; private set; }

    /// <summary>Only means something while the fan is out. Not saved either: then it has dried again.</summary>
    public PasteState Paste { get; internal set; }

    /// <summary>Only means something while a watch is open.</summary>
    public SealState Seal { get; internal set; }

    internal DeviceAssembly(bool hasShield = true)
    {
        IsShieldOn = hasShield;
    }

    internal IReadOnlyCollection<ComponentType> Disconnected => _disconnected;
    internal IReadOnlyCollection<ComponentType> Removed => _removed;

    public bool IsInstalled(ComponentType type) => !_removed.Contains(type);

    public bool IsConnected(ComponentType type) => IsInstalled(type) && !_disconnected.Contains(type);

    internal void Heat() => IsHeated = true;

    internal void Open()
    {
        IsOpen = true;
        IsHeated = false;
        Seal = SealState.Old;
    }

    internal void Close()
    {
        IsOpen = false;
        IsShieldBack = IsGlued = IsCoverOn = false;
    }

    internal void RemoveShield() => IsShieldOn = IsShieldBack = IsGlued = false;

    internal void AttachShield() => IsShieldOn = IsShieldBack = true;

    internal void Glue() => IsGlued = true;

    internal void PutCoverOn() => IsCoverOn = true;

    internal void LiftCover() => IsCoverOn = false;

    internal void Disconnect(ComponentType type) => _disconnected.Add(type);

    internal void Connect(ComponentType type) => _disconnected.Remove(type);

    internal void Remove(ComponentType type) => _removed.Add(type);

    internal void Install(ComponentType type) => _removed.Remove(type);
}
