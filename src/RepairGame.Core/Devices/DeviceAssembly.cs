using System;
using System.Collections.Generic;
namespace RepairGame.Core.Devices;

public class DeviceAssembly
{
    private readonly HashSet<ComponentType> _disconnected = new();
    private readonly HashSet<ComponentType> _removed = new();

    public bool IsHeated { get; private set; }
    public bool IsOpen { get; private set; }
    public bool IsShieldOn { get; private set; }
    public bool IsClosed => !IsOpen;
    public bool IsFullyAssembled => _disconnected.Count == 0 && _removed.Count == 0;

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
    }

    internal void Close() => IsOpen = false;

    internal void RemoveShield() => IsShieldOn = false;

    internal void AttachShield() => IsShieldOn = true;

    internal void Disconnect(ComponentType type) => _disconnected.Add(type);

    internal void Connect(ComponentType type) => _disconnected.Remove(type);

    internal void Remove(ComponentType type) => _removed.Add(type);

    internal void Install(ComponentType type) => _removed.Remove(type);
}
