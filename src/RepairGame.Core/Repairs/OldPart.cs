namespace RepairGame.Core.Repairs;

/// <summary>What happens to a part when a new one takes its place.</summary>
public enum OldPart
{
    /// <summary>Goes in the box that Nilla buys.</summary>
    Scrap,

    /// <summary>A broken motherboard, that can be soldered later.</summary>
    Kept,

    /// <summary>A motherboard without any bad chip. It can be used again.</summary>
    Spare
}
