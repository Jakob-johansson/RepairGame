namespace RepairGame.Core.Accessories;

/// <summary>What hangs on the hooks, and what is on its way.</summary>
public class AccessoryShelf
{
    /// <summary>Dad left a few of each.</summary>
    public const int StartingCount = 2;

    /// <summary>Comes with the USB adapter.</summary>
    public const int StarterSticks = 3;

    private readonly Dictionary<Accessory, int> _stock = new();
    private readonly Dictionary<Accessory, int> _ordered = new();

    public IReadOnlyDictionary<Accessory, int> Ordered => _ordered;

    public static AccessoryShelf StartingStock()
    {
        var shelf = new AccessoryShelf();
        foreach (var accessory in AccessoryCatalog.OnTheShelf)
            shelf._stock[accessory.Type] = StartingCount;

        return shelf;
    }

    internal static AccessoryShelf Restore(
        IEnumerable<KeyValuePair<Accessory, int>> stock,
        IEnumerable<KeyValuePair<Accessory, int>> ordered)
    {
        var shelf = new AccessoryShelf();
        foreach (var (type, count) in stock)
            shelf._stock[type] = count;
        foreach (var (type, count) in ordered)
            shelf._ordered[type] = count;

        return shelf;
    }

    public int GetCount(Accessory type) => _stock.GetValueOrDefault(type);
    public int GetOrdered(Accessory type) => _ordered.GetValueOrDefault(type);
    public bool Has(Accessory type) => GetCount(type) > 0;

    internal void AddStarterSticks() => _stock[Accessory.UsbStick] = GetCount(Accessory.UsbStick) + StarterSticks;

    internal void Order(Accessory type, int quantity) => _ordered[type] = GetOrdered(type) + quantity;

    internal void CancelOrdered(Accessory type)
    {
        if (GetOrdered(type) == 0)
            throw new InvalidOperationException($"No {type} is on its way.");

        _ordered[type]--;
    }

    /// <summary>Accessories go straight onto the hooks. Only parts come in boxes.</summary>
    internal void Deliver()
    {
        foreach (var (type, quantity) in _ordered)
            _stock[type] = GetCount(type) + quantity;

        _ordered.Clear();
    }

    internal void Take(Accessory type)
    {
        if (!Has(type))
            throw new InvalidOperationException($"No {type} on the hooks.");

        _stock[type]--;
    }
}
