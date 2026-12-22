using RepairGame.Core.Devices;

namespace RepairGame.Core.Stock;

public class Inventory
{
    private readonly Dictionary<PartKey, int> _stock = new();

    public IReadOnlyDictionary<PartKey, int> Stock => _stock;

    public static Inventory StartingStock()
    {
        var inventory = new Inventory();

        foreach (var model in DeviceCatalog.All)
        {
            foreach  (var type in new[] { ComponentType.Battery, ComponentType.ChargingPort })
            {
                if (model.Components.Contains(type))
                    inventory.Add(PartKey.For(model, type), 1);
            }
        }

        return inventory;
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
