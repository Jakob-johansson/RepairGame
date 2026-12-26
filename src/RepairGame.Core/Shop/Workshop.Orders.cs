using RepairGame.Core.Accessories;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Shop;

/// <summary>What is ordered, delivered and paid for: parts, accessories and chips.</summary>
public partial class Workshop
{
    public const int BulkThreshold = 5;
    public const double BulkDiscount = 0.85;

    private readonly List<PartOrder> _pendingOrders = new();
    private readonly List<PartOrder> _storage = new();

    public IReadOnlyList<PartOrder> PendingOrders => _pendingOrders;
    public IReadOnlyList<PartOrder> Storage => _storage;

    /// <summary>How many are ordered and arrive tomorrow.</summary>
    public int GetOrdered(PartKey part) => _pendingOrders.Where(o => o.Part == part).Sum(o => o.Quantity);

    /// <summary>How many have arrived, but are still in a box in the storage room.</summary>
    public int GetInBoxes(PartKey part) => _storage.Where(o => o.Part == part).Sum(o => o.Quantity);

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

    public int GetOrderedCost(PartKey part) => _pendingOrders.Where(o => o.Part == part).Sum(o => o.Cost);

    /// <summary>
    /// Takes one part out of what arrives tomorrow. The money back is what was paid minus what the rest of the order costs,
    /// so a big order that gets small loses its discount.
    /// </summary>
    /// <returns>The money that came back.</returns>
    internal int CancelOrderedPart(PartKey part)
    {
        // From the smallest order first, so a discount is kept as long as possible.
        var order = _pendingOrders.Where(o => o.Part == part).MinBy(o => o.Quantity)
            ?? throw new InvalidOperationException($"No {part.DisplayName} is on its way.");

        var left = order.Quantity - 1;
        var refund = left == 0 ? order.Cost : Math.Max(0, order.Cost - GetOrderCost(part, left));
        var index = _pendingOrders.IndexOf(order);
        if (left == 0)
            _pendingOrders.RemoveAt(index);
        else
            _pendingOrders[index] = order with { Quantity = left, Cost = order.Cost - refund };

        if (refund > 0)
            Wallet.Earn(refund);
        return refund;
    }

    // --- Accessories ---

    public int GetAccessoryCost(Accessory type, int quantity) => AccessoryCatalog.Get(type).Cost * quantity;

    public bool CanOrderAccessories(Accessory type, int quantity) =>
        quantity > 0 && Sells(type) && Wallet.CanAfford(GetAccessoryCost(type, quantity));

    /// <summary>Nobody needs USB sticks without the adapter.</summary>
    public bool Sells(Accessory type) => !AccessoryCatalog.Get(type).IsForPhotos || Upgrades.Has(UpgradeType.UsbAdapter);

    internal int OrderAccessories(Accessory type, int quantity)
    {
        if (!CanOrderAccessories(type, quantity))
            throw new InvalidOperationException("That can't be ordered.");

        var cost = GetAccessoryCost(type, quantity);
        Wallet.Spend(cost);
        Accessories.Order(type, quantity);
        return cost;
    }

    /// <returns>The money that came back.</returns>
    internal int CancelOrderedAccessory(Accessory type)
    {
        Accessories.CancelOrdered(type);
        var refund = GetAccessoryCost(type, 1);
        Wallet.Earn(refund);
        return refund;
    }

    internal int SellAccessory(Accessory type)
    {
        var price = AccessoryCatalog.Get(type).Price;
        Accessories.Take(type);
        Wallet.Earn(price);
        return price;
    }

    // --- Chips ---

    public static int GetChipCost(int quantity) => ChipDrawer.Price * quantity;

    public bool CanOrderChips(int quantity) =>
        quantity > 0 && Upgrades.Has(UpgradeType.MicroSolderingStation) && Wallet.CanAfford(GetChipCost(quantity));

    internal int OrderChips(BoardChip chip, int quantity)
    {
        if (!CanOrderChips(quantity))
            throw new InvalidOperationException("That can't be ordered.");

        var cost = GetChipCost(quantity);
        Wallet.Spend(cost);
        Chips.Order(chip, quantity);
        return cost;
    }

    /// <returns>The money that came back.</returns>
    internal int CancelOrderedChip(BoardChip chip)
    {
        Chips.CancelOrdered(chip);
        Wallet.Earn(ChipDrawer.Price);
        return ChipDrawer.Price;
    }

    // --- Parts over the counter at Nilla's ---

    public int GetDealerPrice(PartKey part) =>
        (int)Math.Round(GetPartCost(part.Model, part.Component) * PartsDealer.Markup);

    internal void BuyFromDealer(PartKey part)
    {
        Wallet.Spend(GetDealerPrice(part));
        Inventory.Add(part, 1);
    }

    public int GetUsedPrice(PartKey part) =>
        (int)Math.Round(GetPartCost(part.Model, part.Component) * PartsDealer.UsedPriceShare / 5) * 5;

    internal void BuyUsedFromDealer(PartKey part)
    {
        Wallet.Spend(GetUsedPrice(part));
        Inventory.AddUsed(part);
    }

    // --- Deliveries ---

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
}
