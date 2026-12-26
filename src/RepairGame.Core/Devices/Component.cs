namespace RepairGame.Core.Devices;

public class Component
{
    public ComponentType Type { get; }
    public bool IsBroken { get; private set; }
    public bool IsDirty { get; private set; }
    public bool IsCorroded { get; private set; }

    /// <summary>It doesn't work, whether it needs a new part or only a brush.</summary>
    public bool IsFaulty => IsBroken || IsCorroded;

    /// <summary>What it needs besides a new part or a brush, or null. The part itself is fine, so the meter doesn't notice.</summary>
    public FaultType? Need { get; internal set; }

    /// <summary>Anything at all that keeps the device from working.</summary>
    public bool HasFault => IsFaulty || IsDirty || Need is not null;

    public bool IsTested { get; private set; }
    public bool IsReplaced { get; private set; }

    /// <summary>A part from another device. Nobody knows if it works before it has been measured.</summary>
    public bool IsUsed { get; internal set; }

    /// <summary>The part is not the one the customer came with, or it has been mended.</summary>
    public bool IsChanged => IsReplaced || IsUsed || IsMended;

    /// <summary>The same part as before, but with a new chip on it.</summary>
    public bool IsMended { get; private set; }

    /// <summary>The meter has shown a number for it. What the number means is up to the player.</summary>
    public bool IsMeasured { get; internal set; }

    /// <summary>A broken screen where the glass has cracked. Everybody can see it, without the meter.</summary>
    public bool IsCracked { get; internal set; }

    public Component(ComponentType type, bool isBroken = false, bool isDirty = false, bool isCorroded = false)
    {
        Type = type;
        IsBroken = isBroken;
        IsDirty = isDirty;
        IsCorroded = isCorroded;
    }

    /// <summary>Recreates a component from a save.</summary>
    internal static Component Restore(
        ComponentType type, bool isBroken, bool isDirty, bool isTested, bool isReplaced, bool isMeasured = false,
        bool isCorroded = false, bool isCracked = false, bool isMended = false,
        FaultType? need = null, bool isUsed = false) =>
        new(type, isBroken, isDirty, isCorroded)
            { IsTested = isTested, IsReplaced = isReplaced, IsMeasured = isMeasured, IsCracked = isCracked, IsMended = isMended, Need = need, IsUsed = isUsed };

    public bool Test()
    {
        IsTested = true;
        return !IsFaulty;
    }

    internal void Clean() => IsDirty = false;

    /// <summary>What the meter said before doesn't count any more.</summary>
    internal void CleanContacts()
    {
        IsCorroded = false;
        IsTested = false;
        IsMeasured = false;
    }

    internal void Break()
    {
        IsBroken = true;
        IsCracked = Type == ComponentType.Screen;
        IsTested = false;
        IsMeasured = false;
        IsReplaced = false;
        IsMended = false;
        IsUsed = false;
    }

    /// <summary>A motherboard that works again after a visit to the soldering station.</summary>
    internal void Mend()
    {
        IsBroken = false;
        IsTested = true;
        IsMended = true;
    }

    /// <summary>Doesn't work right now, because something on it is loose.</summary>
    internal void TakeApart()
    {
        IsBroken = true;
        IsMended = false;
    }

    public void Replace()
    {
        if (IsReplaced)
            throw new InvalidOperationException($"{Type} has already been replaced.");

        IsBroken = false;
        IsCracked = false;
        IsDirty = false;
        IsCorroded = false;
        IsTested = true;
        IsMended = false;
        IsReplaced = true;
        IsUsed = false;

        // A new stick doesn't know where its middle is. Paste has nothing to do with the fan itself.
        if (Type == ComponentType.Stick)
            Need = FaultType.OffCentre;
    }

    internal void ReplaceWithUsed(bool isDead)
    {
        IsReplaced = false;
        Replace();
        IsReplaced = false;
        IsUsed = true;
        IsBroken = isDead;
        IsTested = false;
        IsMeasured = false;
    }
}
