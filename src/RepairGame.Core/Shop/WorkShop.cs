using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Shop;

public class Workshop
{
    public const int BulkThreshold = 5;
    public const double BulkDiscount = 0.85;

    private readonly PriceList _priceList;
    private readonly List<PartOrder> _pendingOrders = new();
    private readonly List<PartOrder> _storage = new();
    private readonly List<DroppedOffJob> _repairShelf = new();
    private readonly List<OwnPhone> _ownPhones = new();

    public Wallet Wallet { get; }
    public Reputation Reputation { get; }
    public Inventory Inventory { get; }
    public ShopUpgrades Upgrades { get; } = new();
    public Relationships Relationships { get; } = new();
    public Biscuit Biscuit { get; } = new();
    public BookingCalendar Bookings { get; } = new();
    public DaysOff DaysOff { get; } = new();
    public ShopNotes Notes { get; } = new();
    public AccessoryShelf Accessories { get; internal set; } = AccessoryShelf.StartingStock();

    /// <summary>A thermos from the cafe, for the customers on the next day the shop opens.</summary>
    public bool HasCoffee { get; internal set; }

    /// <summary>The day the player has invited people for, or 0. See <see cref="LongTable"/>.</summary>
    public int LongTableDay { get; internal set; }
    public IReadOnlyList<PartOrder> PendingOrders => _pendingOrders;
    public IReadOnlyList<PartOrder> Storage => _storage;
    public IReadOnlyList<DroppedOffJob> RepairShelf => _repairShelf;

    /// <summary>Phones bought to repair and sell, both broken ones and those for sale.</summary>
    public IReadOnlyList<OwnPhone> OwnPhones => _ownPhones;

    /// <summary>How many phones can be for sale at once: in the window, the display case and the market stall.</summary>
    public int WindowSpots =>
        3 + (Upgrades.Has(UpgradeType.Expansion) ? 2 : 0) + (Upgrades.Has(UpgradeType.MarketStall) ? 3 : 0);

    /// <summary>Rent the player couldn't pay. The landlord allows no upgrades until it's settled.</summary>
    public int RentDebt { get; internal set; }

    /// <summary>The errand from the notice board the player is working on, or null.</summary>
    public Errand? ActiveErrand { get; private set; }

    private readonly HashSet<string> _completedErrands = new();
    public IReadOnlySet<string> CompletedErrands => _completedErrands;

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

    // --- Accessories ---

    public int GetAccessoryCost(Accessory type, int quantity) => AccessoryCatalog.Get(type).Cost * quantity;

    public bool CanOrderAccessories(Accessory type, int quantity) =>
        quantity > 0 && Wallet.CanAfford(GetAccessoryCost(type, quantity));

    internal int OrderAccessories(Accessory type, int quantity)
    {
        if (!CanOrderAccessories(type, quantity))
            throw new InvalidOperationException("That can't be ordered.");

        var cost = GetAccessoryCost(type, quantity);
        Wallet.Spend(cost);
        Accessories.Order(type, quantity);
        return cost;
    }

    internal int SellAccessory(Accessory type)
    {
        var price = AccessoryCatalog.Get(type).Price;
        Accessories.Take(type);
        Wallet.Earn(price);
        return price;
    }

    // --- Parts over the counter at Nilla's ---

    public int GetDealerPrice(PartKey part) =>
        (int)Math.Round(GetPartCost(part.Model, part.Component) * PartsDealer.Markup);

    internal void BuyFromDealer(PartKey part)
    {
        Wallet.Spend(GetDealerPrice(part));
        Inventory.Add(part, 1);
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

    /// <summary>How many new parts fit on the tray at the bench.</summary>
    public const int TraySize = 3;

    private readonly List<PartKey> _tray = new();

    /// <summary>New parts the player has fetched from the shelf. Only these can be put into a device.</summary>
    public IReadOnlyList<PartKey> Tray => _tray;

    /// <summary>Old parts that have been swapped out. Nilla buys them.</summary>
    public int ScrapParts { get; internal set; }

    public bool CanFetch(PartKey part) => _tray.Count < TraySize && Inventory.Has(part);

    public void Fetch(PartKey part)
    {
        if (!CanFetch(part))
            throw new InvalidOperationException("The tray is full, or there is no such part on the shelf.");

        Inventory.Take(part);
        _tray.Add(part);
    }

    /// <summary>Puts a part from the tray back on the shelf.</summary>
    public void PutBack(PartKey part)
    {
        if (!_tray.Remove(part))
            throw new InvalidOperationException("That part is not on the tray.");

        Inventory.Add(part, 1);
    }

    internal void RestoreTray(IEnumerable<PartKey> parts) => _tray.AddRange(parts);

    internal int SellScrap()
    {
        var price = ScrapParts * PartsDealer.ScrapPrice;
        ScrapParts = 0;
        Wallet.Earn(price);
        return price;
    }

    public bool CanReplace(RepairJob job, ComponentType type) =>
        !job.Device.GetComponent(type).IsReplaced
        && _tray.Contains(PartKey.For(job.Device.Model, type));

    public void ReplaceComponent(RepairJob job, ComponentType type)
    {
        if (job.Device.GetComponent(type).IsReplaced)
            throw new InvalidOperationException($"{type} has already been replaced.");

        if (!_tray.Remove(PartKey.For(job.Device.Model, type)))
            throw new InvalidOperationException($"There is no new {type} on the tray.");

        job.Device.ReplaceComponent(type);
        ScrapParts++;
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

    // --- Refurbished phones ---

    public OwnPhone BuyPhone(PhoneOffer offer)
    {
        if (!Wallet.CanAfford(offer.Price))
            throw new InvalidOperationException("Not enough money for that phone.");

        Wallet.Spend(offer.Price);
        return AddOwnPhone(offer.Device, offer.Clue, offer.Price);
    }

    internal OwnPhone AddOwnPhone(Device device, string clue, int boughtFor)
    {
        var phone = new OwnPhone(device, clue, boughtFor);
        _ownPhones.Add(phone);
        return phone;
    }

    public bool CanPutInWindow(OwnPhone phone) =>
        !phone.IsInWindow
        && phone.Device.IsWorking
        && _ownPhones.Contains(phone)
        && _ownPhones.Count(p => p.IsInWindow) < WindowSpots;

    public void PutInWindow(OwnPhone phone, AskingPrice asking = AskingPrice.Fair)
    {
        if (!CanPutInWindow(phone))
            throw new InvalidOperationException("That phone can't go in the window.");

        phone.IsInWindow = true;
        phone.Asking = asking;
    }

    public bool HasSteepPrices => _ownPhones.Any(p => p.IsInWindow && p.Asking == AskingPrice.Steep);

    /// <summary>For when nobody wants to pay that much. Customers who are already here pay what the note said.</summary>
    public void LowerSteepPrices()
    {
        foreach (var phone in _ownPhones.Where(p => p.IsInWindow && p.Asking == AskingPrice.Steep))
            phone.Asking = AskingPrice.Fair;
    }

    internal void SellPhone(OwnPhone phone, int price)
    {
        if (!_ownPhones.Remove(phone))
            throw new InvalidOperationException("That phone is not in the shop.");

        Wallet.Earn(price);
    }

    // --- Errands from the notice board ---

    public void TakeErrand(Errand errand)
    {
        if (ActiveErrand is not null || _completedErrands.Contains(errand.Id))
            throw new InvalidOperationException("That errand can't be taken.");

        ActiveErrand = errand;
    }

    internal void CompleteErrand()
    {
        _completedErrands.Add(ActiveErrand!.Id);
        ActiveErrand = null;
    }

    internal void RestoreErrands(string? active, IEnumerable<string> completed)
    {
        ActiveErrand = Errands.Find(active);
        _completedErrands.UnionWith(completed);
    }

    // --- Coffee from the cafe ---

    public bool CanBuyCoffee => !HasCoffee && Wallet.CanAfford(Cafe.CoffeePrice);

    public void BuyCoffee()
    {
        if (!CanBuyCoffee)
            throw new InvalidOperationException("There is coffee already, or not enough money for it.");

        Wallet.Spend(Cafe.CoffeePrice);
        HasCoffee = true;
    }

    // --- Rent ---

    /// <summary>Takes the rent if there is enough money for all of it. Otherwise it's owed, with a fee.</summary>
    public RentResult CollectRent()
    {
        var amount = RentDebt + Rent.WeeklyAmount(Upgrades);

        if (!Wallet.CanAfford(amount))
        {
            RentDebt = amount + Rent.LateFee;
            return new RentResult(amount, IsPaid: false);
        }

        Wallet.Spend(amount);
        RentDebt = 0;
        return new RentResult(amount, IsPaid: true);
    }

    public bool CanPayRentDebt => RentDebt > 0 && Wallet.CanAfford(RentDebt);

    public void PayRentDebt()
    {
        if (!CanPayRentDebt)
            throw new InvalidOperationException("There is no debt, or not enough money for it.");

        Wallet.Spend(RentDebt);
        RentDebt = 0;
    }

    // --- Upgrades ---

    public bool CanBuy(UpgradeType type)
    {
        var upgrade = UpgradeCatalog.Get(type);

        return !Upgrades.Has(type)
            && RentDebt == 0
            && (upgrade.Requires is not { } first || Upgrades.Has(first))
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

        if (type == UpgradeType.TabletKit)
            Inventory.AddStarterParts(DeviceCatalog.PomeloSlate);
        if (type == UpgradeType.LaptopBench)
            Inventory.AddStarterParts(DeviceCatalog.LumoBook);
    }
}
