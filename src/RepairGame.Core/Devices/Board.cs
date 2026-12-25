namespace RepairGame.Core.Devices;

/// <summary>What a motherboard looks like up close. Only made for boards that have been to the soldering station.</summary>
public class Board
{
    public const int LegsPerChip = 6;

    /// <summary>How many mistakes a board survives. After the last one it is scrap.</summary>
    public const int MostDamage = 3;

    private readonly Dictionary<BoardChip, ChipSpot> _spots;

    /// <summary>The chip that is broken, or null when they all work.</summary>
    public BoardChip? Faulty { get; private set; }

    /// <summary>The broken chip has black marks around it, so nobody has to measure to find it.</summary>
    public bool LooksBurnt { get; private set; }

    /// <summary>Burnt pads, blisters and torn copper so far.</summary>
    public int Damage { get; internal set; }

    /// <summary>Nobody can mend this one any more.</summary>
    public bool IsRuined => Damage >= MostDamage;

    /// <summary>Every chip works, and is soldered to the board.</summary>
    public bool IsWorking => !IsRuined && Faulty is null && _spots.Values.All(s => s.IsFastened);

    internal Board(BoardChip? faulty, bool looksBurnt = false)
    {
        Faulty = faulty;
        LooksBurnt = looksBurnt;
        _spots = Enum.GetValues<BoardChip>().ToDictionary(chip => chip, _ => new ChipSpot());
    }

    /// <summary>Recreates a board from a save.</summary>
    internal Board(BoardChip? faulty, bool looksBurnt, IEnumerable<(BoardChip Chip, ChipSpot Spot)> spots) : this(faulty, looksBurnt)
    {
        foreach (var (chip, spot) in spots)
            _spots[chip] = spot;
    }

    public ChipSpot Get(BoardChip chip) => _spots[chip];

    internal void PutNewChip(BoardChip chip, bool isTurned)
    {
        _spots[chip].PutNew(isTurned);
        if (Faulty == chip)
            Faulty = null;
    }

    /// <summary>A new chip got power the wrong way, so it's the bad one now.</summary>
    internal void FryChip(BoardChip chip)
    {
        _spots[chip].Fry();
        Faulty = chip;
        LooksBurnt = true;
    }
}

/// <summary>The place of one chip, and which of its legs are soldered to the board.</summary>
public class ChipSpot
{
    private readonly bool[] _isSoldered;
    private readonly bool[] _isBurnt = new bool[Board.LegsPerChip];

    public bool IsEmpty { get; private set; }
    public bool IsNew { get; private set; }

    /// <summary>Its mark is in the wrong corner. It fits like that too, but it won't survive it.</summary>
    public bool IsTurned { get; private set; }

    /// <summary>How hot the board is around the chip. At 1 it blisters. It cools down by itself, so it isn't saved.</summary>
    public float Heat { get; internal set; }

    public bool IsFastened => !IsEmpty && _isSoldered.All(s => s);

    /// <summary>The chip lies there, but nothing holds it.</summary>
    public bool IsLoose => !IsEmpty && !_isSoldered.Any(s => s);

    internal IReadOnlyList<bool> SolderedLegs => _isSoldered;

    internal ChipSpot() => _isSoldered = Enumerable.Repeat(true, Board.LegsPerChip).ToArray();

    internal IReadOnlyList<bool> BurntLegs => _isBurnt;

    internal ChipSpot(bool isEmpty, bool isNew, IEnumerable<bool> solderedLegs, bool isTurned = false, IEnumerable<bool>? burntLegs = null)
    {
        IsTurned = isTurned;
        burntLegs?.ToArray().CopyTo(_isBurnt, 0);
        IsEmpty = isEmpty;
        IsNew = isNew;
        _isSoldered = solderedLegs.ToArray();
    }

    public bool IsSoldered(int leg) => _isSoldered[leg];

    /// <summary>The pad below the leg is black. It still works.</summary>
    public bool IsBurnt(int leg) => _isBurnt[leg];

    internal void Burn(int leg) => _isBurnt[leg] = true;

    internal void SetSoldered(int leg, bool isSoldered) => _isSoldered[leg] = isSoldered;

    internal void LiftOff()
    {
        IsEmpty = true;
        IsNew = false;
        Array.Clear(_isSoldered);
    }

    internal void PutNew(bool isTurned)
    {
        IsEmpty = false;
        IsNew = true;
        IsTurned = isTurned;
    }

    internal void Turn() => IsTurned = !IsTurned;

    internal void Fry() => IsNew = false;
}
