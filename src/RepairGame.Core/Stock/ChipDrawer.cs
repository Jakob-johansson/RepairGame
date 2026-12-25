using RepairGame.Core.Devices;

namespace RepairGame.Core.Stock;

/// <summary>The small drawers at the soldering station, and what is on its way there. Chips are so small that they come with the mail.</summary>
public class ChipDrawer
{
    /// <summary>What one chip costs, no matter which.</summary>
    public const int Price = 150;

    /// <summary>How many of each are included when the station is bought.</summary>
    public const int StartingCount = 2;

    private readonly Dictionary<BoardChip, int> _stock = new();
    private readonly Dictionary<BoardChip, int> _ordered = new();

    public int OrderedCount => _ordered.Values.Sum();

    public int GetCount(BoardChip chip) => _stock.GetValueOrDefault(chip);
    public int GetOrdered(BoardChip chip) => _ordered.GetValueOrDefault(chip);
    public bool Has(BoardChip chip) => GetCount(chip) > 0;

    internal void Add(BoardChip chip, int quantity) => _stock[chip] = GetCount(chip) + quantity;

    internal void AddStarterChips()
    {
        foreach (var chip in Enum.GetValues<BoardChip>())
            Add(chip, StartingCount);
    }

    internal void Take(BoardChip chip)
    {
        if (!Has(chip))
            throw new InvalidOperationException($"There is no {chip} chip in the drawer.");

        _stock[chip]--;
    }

    internal void Order(BoardChip chip, int quantity) => _ordered[chip] = GetOrdered(chip) + quantity;

    internal void CancelOrdered(BoardChip chip)
    {
        if (GetOrdered(chip) == 0)
            throw new InvalidOperationException($"No {chip} chip is on its way.");

        _ordered[chip]--;
    }

    internal void Deliver()
    {
        foreach (var (chip, quantity) in _ordered)
            Add(chip, quantity);

        _ordered.Clear();
    }
}
