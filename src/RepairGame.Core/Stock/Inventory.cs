using RepairGame.Core.Devices;

namespace RepairGame.Core.Stock;

public class Inventory
{
    private readonly Dictionary<PartKey, int> _stock = new();

    public IReadOnlyDictionary<PartKey, int> Stock => _stock;

    // Parts from dead devices are in a box of their own.
    private readonly Dictionary<PartKey, int> _used = new();
    public IReadOnlyDictionary<PartKey, int> Used => _used;
    public int GetUsedCount(PartKey part) => _used.GetValueOrDefault(part);
    internal void AddUsed(PartKey part, int quantity = 1) => _used[part] = GetUsedCount(part) + quantity;

    internal void TakeUsed(PartKey part)
    {
        if (GetUsedCount(part) == 0)
            throw new InvalidOperationException($"No used {part.DisplayName} in the box.");
        _used[part]--;
    }

    public static Inventory StartingStock()
    {
        var inventory = new Inventory();

        foreach (var model in DeviceCatalog.Phones)
            inventory.AddStarterParts(model);

        return inventory;
    }

    /// <summary>One battery and one port, enough to say yes to the first customers. Consoles and watches have other parts that wear out.</summary>
    internal void AddStarterParts(DeviceModel model)
    {
        foreach (var type in new[] { ComponentType.Battery, ComponentType.ChargingPort, ComponentType.Stick, ComponentType.PowerSupply, ComponentType.Crown })
            if (model.Components.Contains(type))
                Add(PartKey.For(model, type), 1);
    }

    public int GetCount(PartKey part) => _stock.GetValueOrDefault(part);

    public bool Has(PartKey part) => GetCount(part) > 0;

    public void Add(PartKey part, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

        if (!part.Model.Components.Contains(part.Component))
            throw new ArgumentException($"{part.Model.Name} has no {part.Component}.", nameof(part));

        _stock[part] = GetCount(part) + quantity;
    }

    public void Take(PartKey part)
    {
        if (!Has(part))
            throw new InvalidOperationException($"No {part.DisplayName} in stock.");
        _stock[part]--;
    }
}
