namespace RepairGame.Core.Devices;

public enum FaultType
{
    Broken,
    Dirty,

    /// <summary>Moisture has left a green crust on the contacts. The part itself is fine, and works again when it's brushed clean.</summary>
    Corroded,

    /// <summary>A stick that pulls to one side, and has to be told where the middle is.</summary>
    OffCentre,

    /// <summary>The paste between the chip and the fan has dried, so the heat stays inside.</summary>
    DryPaste,

    /// <summary>Somebody's disc is in there, and doesn't want to come out.</summary>
    StuckDisc,

    /// <summary>The seal of a watch is worn, or doesn't sit right. Water gets in.</summary>
    Leaking,

    /// <summary>A watch that has been open. The seal sits right, but nobody has tried it in water yet.</summary>
    NotDipped
}

