using RepairGame.Core.Devices;

namespace RepairGame.Core.Stock;

public class Inventory
{
    private readonly Dictionary<PartKey, int> _stock = new();

    public IReadOnlyDictionary<PartKey, int> Stock => _stock;

    public static Inventory StartingStock()
    {
        var inventory = new Inventory();

        foreach (var model in DeviceCatalog.Phones)
            inventory.AddStarterParts(model);

        return inventory;
    }

    /// <summary>One battery and one port, enough to say yes to the first customers. Consoles have other parts that wear out.</summary>
    internal void AddStarterParts(DeviceModel model)
    {
        foreach (var type in new[] { ComponentType.Battery, ComponentType.ChargingPort, ComponentType.Stick, ComponentType.PowerSupply })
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
