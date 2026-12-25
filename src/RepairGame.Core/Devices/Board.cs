namespace RepairGame.Core.Devices;

/// <summary>What a motherboard looks like up close. Only made for boards that have been to the soldering station.</summary>
public class Board
{
    public const int LegsPerChip = 6;

    private readonly Dictionary<BoardChip, ChipSpot> _spots;

    /// <summary>The chip that is broken, or null when they all work.</summary>
    public BoardChip? Faulty { get; private set; }

    /// <summary>The broken chip has black marks around it, so nobody has to measure to find it.</summary>
    public bool LooksBurnt { get; }

    /// <summary>Every chip works, and is soldered to the board.</summary>
    public bool IsWorking => Faulty is null && _spots.Values.All(s => s.IsFastened);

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

    internal void PutNewChip(BoardChip chip)
    {
        _spots[chip].PutNew();
        if (Faulty == chip)
            Faulty = null;
    }
}

/// <summary>The place of one chip, and which of its legs are soldered to the board.</summary>
public class ChipSpot
{
    private readonly bool[] _isSoldered;

    public bool IsEmpty { get; private set; }
    public bool IsNew { get; private set; }

    public bool IsFastened => !IsEmpty && _isSoldered.All(s => s);

    /// <summary>The chip lies there, but nothing holds it.</summary>
    public bool IsLoose => !IsEmpty && !_isSoldered.Any(s => s);

    internal IReadOnlyList<bool> SolderedLegs => _isSoldered;

    internal ChipSpot() => _isSoldered = Enumerable.Repeat(true, Board.LegsPerChip).ToArray();

    internal ChipSpot(bool isEmpty, bool isNew, IEnumerable<bool> solderedLegs)
    {
        IsEmpty = isEmpty;
        IsNew = isNew;
        _isSoldered = solderedLegs.ToArray();
    }

    public bool IsSoldered(int leg) => _isSoldered[leg];

    internal void SetSoldered(int leg, bool isSoldered) => _isSoldered[leg] = isSoldered;

    internal void LiftOff()
    {
        IsEmpty = true;
        IsNew = false;
    }

    internal void PutNew()
    {
        IsEmpty = false;
        IsNew = true;
    }
}
