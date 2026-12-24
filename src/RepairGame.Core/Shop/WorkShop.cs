using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;

namespace RepairGame.Core.Shop;

public class Workshop
{
    public const int BulkThreshold = 5;
    public const double BulkDiscount = 0.85;

    private readonly PriceList _priceList;
    private readonly List<PartOrder> _pendingOrders = new();
    private readonly List<PartOrder> _storage = new();
    private readonly List<DroppedOffJob> _repairShelf = new();

    public Wallet Wallet { get; }
    public Reputation Reputation { get; }
    public Inventory Inventory { get; }
    public ShopUpgrades Upgrades { get; } = new();
    public Relationships Relationships { get; } = new();
    public IReadOnlyList<PartOrder> PendingOrders => _pendingOrders;
    public IReadOnlyList<PartOrder> Storage => _storage;
    public IReadOnlyList<DroppedOffJob> RepairShelf => _repairShelf;

    public double PriceMultiplier => Reputation.PriceMultiplier * Upgrades.PriceMultiplier;
    public double ArrivalGapMultiplier => Reputation.ArrivalGapMultiplier * Upgrades.ArrivalGapMultiplier;

    public Workshop(
        Wallet wallet,
        PriceList priceList,
        Reputation? reputation = null,
        Inventory? inventory = null)
    {
        Wallet = wallet;
        _priceList = priceList;
        Reputation = reputation ?? new Reputation();
        Inventory = inventory ?? Inventory.StartingStock();
    }

    // --- Parts and ordering ---

    public int GetPartCost(DeviceModel model, ComponentType type) =>
        (int)Math.Round(_priceList.GetPartCost(model, type) * Upgrades.PartCostMultiplier);

    public int GetPartCost(PartKey part) => GetPartCost(part.Model, part.Component);

    public int GetOrderCost(PartKey part, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

        var total = GetPartCost(part) * quantity;

        return quantity >= BulkThreshold
            ? (int)Math.Round(total * BulkDiscount)
            : total;
    }

    public bool CanOrder(PartKey part, int quantity) =>
        quantity > 0 && Wallet.CanAfford(GetOrderCost(part, quantity));

    public PartOrder OrderParts(PartKey part, int quantity)
    {
        var cost = GetOrderCost(part, quantity);

        if (!Wallet.CanAfford(cost))
            throw new InvalidOperationException("Not enough money for that order.");

        Wallet.Spend(cost);

        var order = new PartOrder(part, quantity, cost);
        _pendingOrders.Add(order);
        return order;
    }

    public IReadOnlyList<PartOrder> DeliverPendingOrders()
    {
      var delivered = _pendingOrders.ToList();

        _storage.AddRange(delivered);
        _pendingOrders.Clear();
        return delivered;
    }

    /// <summary>Puts back orders from a save. They were paid for when they were placed.</summary>
    internal void RestoreOrders(IEnumerable<PartOrder> pending, IEnumerable<PartOrder> storage)
    {
        _pendingOrders.AddRange(pending);
        _storage.AddRange(storage);
    }

    public void UnpackBox(PartOrder box)
    {
        if (!_storage.Remove(box))
            throw new InvalidOperationException("That box is not in storage");

        Inventory.Add(box.Part, box.Quantity);
    }

    public void UnpackAll()
    {
        foreach (var box in _storage.ToList())
            UnpackBox(box);
    }


    // --- Repairs ---

    public bool CanReplace(RepairJob job, ComponentType type) =>
        !job.Device.GetComponent(type).IsReplaced
        && Inventory.Has(PartKey.For(job.Device.Model, type));

    public void ReplaceComponent(RepairJob job, ComponentType type)
    {
        if (job.Device.GetComponent(type).IsReplaced)
            throw new InvalidOperationException($"{type} has already been replaced.");

        Inventory.Take(PartKey.For(job.Device.Model, type));
        job.Device.ReplaceComponent(type);
    }

    public void CompleteJob(RepairJob job)
    {
        job.Complete();
        Wallet.Earn(job.Price);
    }

    // --- Repair shelf ---

    internal DroppedOffJob DropOff(RepairJob job, int pickupDay, int pickupMinute)
    {
        var droppedOff = new DroppedOffJob(job, pickupDay, pickupMinute);
        _repairShelf.Add(droppedOff);
        return droppedOff;
    }

    internal void CompletePickup(DroppedOffJob droppedOff)
    {
        if (!_repairShelf.Contains(droppedOff))
            throw new InvalidOperationException("That device is not on the repair shelf.");

        CompleteJob(droppedOff.Job);
        _repairShelf.Remove(droppedOff);
    }

    internal void CancelDropOff(DroppedOffJob droppedOff) => _repairShelf.Remove(droppedOff);

    // --- Upgrades ---

    public bool CanBuy(UpgradeType type)
    {
        var upgrade = UpgradeCatalog.Get(type);

        return !Upgrades.Has(type)
            && Reputation.Value >= upgrade.RequiredReputation
            && Wallet.CanAfford(upgrade.Cost);
    }

    public void BuyUpgrade(UpgradeType type)
    {
        var upgrade = UpgradeCatalog.Get(type);

        if (!CanBuy(type))
            throw new InvalidOperationException($"Cannot buy {upgrade.Name}.");

        Wallet.Spend(upgrade.Cost);
        Upgrades.Add(type);
    }
}
