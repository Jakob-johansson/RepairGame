namespace RepairGame.Core.Devices;

public enum FaultType
{
    Broken,
    Dirty,

    /// <summary>Moisture has left a green crust on the contacts. The part itself is fine, and works again when it's brushed clean.</summary>
    Corroded
}

