using RepairGame.Core.Apps;
using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Home;
using RepairGame.Core.Jobs;
using RepairGame.Core.Player;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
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

    /// <summary>The person behind the counter. A new look is saved with everything else.</summary>
    public PlayerProfile Player { get; set; } = new();

    public Wallet Wallet { get; }
    public Reputation Reputation { get; }
    public Inventory Inventory { get; }
    public ShopUpgrades Upgrades { get; } = new();
    public Relationships Relationships { get; } = new();
    public Cat Golfen { get; } = new("Golfen");
    public Cat Balder { get; } = new("Balder");
    public BookingCalendar Bookings { get; } = new();
    public DaysOff DaysOff { get; } = new();
    public ShopNotes Notes { get; } = new();
    /// <summary>For the soldering station.</summary>
    public ChipDrawer Chips { get; } = new();

    /// <summary>What the player has downloaded to their own phone.</summary>
    public OwnApps Apps { get; } = new();

    public AccessoryShelf Accessories { get; internal set; } = AccessoryShelf.StartingStock();

    /// <summary>What the player has bought for the flat upstairs.</summary>
    public HomeInterior Home { get; } = new();

    /// <summary>The phone from the forgotten box that the player is working on, or null. See <see cref="ForgottenBox"/>.</summary>
    public RepairJob? ForgottenJob { get; internal set; }

    public CustomerBook Customers { get; } = new();
    public Diary Diary { get; } = new();

    // --- Keepsakes, presents and evenings ---

    private readonly List<string> _keepsakes = new();
    private readonly HashSet<string> _foundMemories = new();
    private readonly HashSet<string> _presentsGiven = new();

    /// <summary>Ids of the things on the shelf in the flat, in the order they came.</summary>
    public IReadOnlyList<string> Keepsakes => _keepsakes;

    /// <summary>The memories on old phones that have been given back or erased.</summary>
    public IReadOnlySet<string> FoundMemories => _foundMemories;
    public IReadOnlySet<string> PresentsGiven => _presentsGiven;

    /// <summary>The last evening with the youth workshop, or 0, and how many there have been.</summary>
    public int LastYouthDay { get; internal set; }
    public int YouthEvenings { get; internal set; }

    internal void AddKeepsake(string id)
    {
        if (!_keepsakes.Contains(id))
            _keepsakes.Add(id);
    }

    // --- The jar for the town, and the customers' own stories ---

    private readonly Dictionary<string, int> _collected = new();
    private readonly List<string> _builtProjects = new();
    private readonly HashSet<string> _finishedVisits = new();

    /// <summary>What is in the jar for something the town wants. See <see cref="Town.TownProjects"/>.</summary>
    public int GetCollected(string projectId) => _collected.GetValueOrDefault(projectId);
    public IReadOnlyDictionary<string, int> Collected => _collected;
    public IReadOnlyList<string> BuiltProjects => _builtProjects;

    /// <summary>What was finished last night, or null. Only this morning's news needs it.</summary>
    public string? BuiltLastNight { get; internal set; }

    internal void Collect(string projectId, int amount) => _collected[projectId] = GetCollected(projectId) + amount;

    internal void FinishProject(string projectId)
    {
        _collected.Remove(projectId);
        _builtProjects.Add(projectId);
    }

    /// <summary>Visits from <see cref="CustomerStories"/> where the customer has got the device back.</summary>
    public IReadOnlySet<string> FinishedVisits => _finishedVisits;
    public int LastStoryDay { get; internal set; }

    internal void FinishVisit(StoryVisit visit)
    {
        _finishedVisits.Add(visit.Id);
        if (visit.Keepsake is { } keepsake)
            AddKeepsake(keepsake);
    }

    internal void RestoreVisits(IEnumerable<string> ids) => _finishedVisits.UnionWith(ids);

    internal void AddPresent(string id) => _presentsGiven.Add(id);
    internal void AddFoundMemory(string id) => _foundMemories.Add(id);

    /// <summary>A thermos from the cafe, for the customers on the next day the shop opens.</summary>
    public bool HasCoffee { get; internal set; }

    /// <summary>The day the player has invited people for, or 0. See <see cref="LongTable"/>.</summary>
    public int LongTableDay { get; internal set; }

    public IReadOnlyList<PartOrder> PendingOrders => _pendingOrders;
    public IReadOnlyList<PartOrder> Storage => _storage;

    /// <summary>How many are ordered and arrive tomorrow.</summary>
    public int GetOrdered(PartKey part) => _pendingOrders.Where(o => o.Part == part).Sum(o => o.Quantity);

    /// <summary>How many have arrived, but are still in a box in the storage room.</summary>
    public int GetInBoxes(PartKey part) => _storage.Where(o => o.Part == part).Sum(o => o.Quantity);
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

    /// <summary>Old parts that have been swapped out. Nilla buys them.</summary>
    public int ScrapParts { get; internal set; }

    internal int SellScrap()
    {
        var price = ScrapParts * PartsDealer.ScrapPrice;
        ScrapParts = 0;
        Wallet.Earn(price);
        return price;
    }

    private readonly List<OldBoard> _oldBoards = new();

    /// <summary>Broken motherboards that were swapped out. They wait at the soldering station.</summary>
    public IReadOnlyList<OldBoard> OldBoards => _oldBoards;

    internal void AddOldBoard(OldBoard board) => _oldBoards.Add(board);

    /// <summary>The old board works again, so it's as good as a new one.</summary>
    internal void MoveToDrawer(OldBoard board)
    {
        _oldBoards.Remove(board);
        Inventory.Add(PartKey.For(board.Model, ComponentType.Motherboard), 1);
    }

    /// <summary>Not every board is worth a chip. Nilla takes it with the other old parts.</summary>
    public void Scrap(OldBoard board)
    {
        if (_oldBoards.Remove(board))
            ScrapParts++;
    }

    /// <summary>Swaps the part for a new one from the shelf.</summary>
    /// <returns>What happened to the old one.</returns>
    public OldPart ReplaceComponent(RepairJob job, ComponentType type)
    {
        if (job.Device.GetComponent(type).IsReplaced)
            throw new InvalidOperationException($"{type} has already been replaced.");

        Inventory.Take(PartKey.For(job.Device.Model, type));

        // Swapping a part that worked teaches nobody anything.
        if (job.Device.GetComponent(type).IsBroken)
            LearnFrom(type);
        else
            job.WastedParts++;

        var oldBoard = type == ComponentType.Motherboard ? new OldBoard(job.Device.Model, BoardRepair.GetBoard(job)) : null;
        job.Device.ReplaceComponent(type);

        // Nobody can mend a board that died at the station.
        if (oldBoard is null || oldBoard.Board.IsRuined)
        {
            ScrapParts++;
            return OldPart.Scrap;
        }

        _oldBoards.Add(oldBoard);
        if (!oldBoard.Board.IsWorking)
            return OldPart.Kept;

        // There was nothing wrong with its chips. At most the contacts needed a brush.
        MoveToDrawer(oldBoard);
        return OldPart.Spare;
    }

    private readonly Dictionary<ComponentType, int> _experience = new();

    internal void LearnFrom(ComponentType type) => _experience[type] = GetExperience(type) + 1;

    /// <summary>How many broken parts of this kind the player has swapped, or mended at the soldering station.</summary>
    public int GetExperience(ComponentType type) => _experience.GetValueOrDefault(type);

    internal IReadOnlyDictionary<ComponentType, int> Experience => _experience;

    internal void RestoreExperience(IEnumerable<SavedExperience> saved)
    {
        foreach (var (type, repairs) in saved)
            _experience[type] = repairs;
    }

    private readonly HashSet<ComponentType> _cleaned = new();

    /// <summary>The player has seen green contacts on this kind of part, and knows what to do.</summary>
    public bool HasCleaned(ComponentType type) => _cleaned.Contains(type);
    internal IReadOnlySet<ComponentType> Cleaned => _cleaned;
    internal void RecordCleaned(ComponentType type) => _cleaned.Add(type);

    /// <summary>How many times the player has to solve a problem before they see right away which app it is.</summary>
    public const int AppHelpToLearn = 3;

    private readonly Dictionary<AppProblem, int> _appExperience = new();

    public int GetAppExperience(AppProblem problem) => _appExperience.GetValueOrDefault(problem);

    /// <summary>Thanks to experience, or the scanner.</summary>
    public bool SpotsAppProblem(AppProblem problem) =>
        GetAppExperience(problem) >= AppHelpToLearn || Upgrades.Has(UpgradeType.AppScanner);

    internal IReadOnlyDictionary<AppProblem, int> AppExperience => _appExperience;

    internal void RecordAppHelp(AppProblem problem) => _appExperience[problem] = GetAppExperience(problem) + 1;

    internal void RestoreAppExperience(IEnumerable<SavedAppExperience> saved)
    {
        foreach (var (problem, times) in saved)
            _appExperience[problem] = times;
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

    private readonly List<UsedAd> _boughtAds = new();

    /// <summary>Paid for on the computer, and in the mailbox tomorrow.</summary>
    public IReadOnlyList<UsedAd> BoughtAds => _boughtAds;

    internal void AddBoughtAd(UsedAd ad) => _boughtAds.Add(ad);

    internal List<UsedAd> TakeBoughtAds()
    {
        var arrived = _boughtAds.ToList();
        _boughtAds.Clear();
        return arrived;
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

    // --- The flat ---

    public bool CanBuyFurniture(Furniture type) => !Home.Has(type) && Wallet.CanAfford(FurnitureCatalog.Get(type).Cost);

    public void BuyFurniture(Furniture type)
    {
        if (!CanBuyFurniture(type))
            throw new InvalidOperationException("It's already there, or not enough money for it.");

        Wallet.Spend(FurnitureCatalog.Get(type).Cost);
        Home.Add(type);
    }

    // --- What was left on old phones ---

    public bool CanGiveBack(OwnPhone phone) =>
        _ownPhones.Contains(phone) && phone is { MemoryId: not null, IsInWindow: false, Device.IsWorking: true };

    /// <summary>The owner gets the phone and everything on it. It's worth more to them than to anybody else.</summary>
    /// <returns>What they say.</returns>
    public string GiveBack(OwnPhone phone)
    {
        var memory = TakeMemory(phone);
        _ownPhones.Remove(phone);
        Reputation.RecordGoodDeed(PhoneMemories.ReputationBonus);
        Diary.Remember($"Found something on an old phone, and gave it back to {memory.Owner}.");
        if (memory.Keepsake is { } keepsake)
            AddKeepsake(keepsake);
        return memory.Thanks;
    }

    /// <summary>Empties the phone, so it can be sold like any other.</summary>
    public void EraseMemory(OwnPhone phone) => TakeMemory(phone);

    private PhoneMemory TakeMemory(OwnPhone phone)
    {
        if (!CanGiveBack(phone))
            throw new InvalidOperationException("There is nothing on that phone, or it doesn't start.");

        var memory = PhoneMemories.Find(phone.MemoryId)!;
        phone.MemoryId = null;
        _foundMemories.Add(memory.Id);
        return memory;
    }

    // --- The big orders ---

    private readonly HashSet<string> _completedOrders = new();

    public ActiveOrder? ActiveOrder { get; internal set; }

    /// <summary>The day an order was last handed over or collected, or 0.</summary>
    public int LastOrderDay { get; internal set; }
    public IReadOnlySet<string> CompletedOrders => _completedOrders;

    internal int PayForOrder(WeeklyOrder order) => WeeklyOrders.PayFor(order, _priceList, PriceMultiplier);

    internal ActiveOrder StartOrder(WeeklyOrder order, int day, Random random) =>
        ActiveOrder = WeeklyOrders.Create(order, day, _priceList, PriceMultiplier, random);

    internal int FinishOrder(int day, bool isComplete = true)
    {
        var active = ActiveOrder!;
        var pay = active.Jobs.Where(j => j.IsDone).Sum(j => j.Price);
        if (pay > 0)
            Wallet.Earn(pay);
        if (isComplete)
            _completedOrders.Add(active.Order.Id);

        ActiveOrder = null;
        LastOrderDay = day;
        return pay;
    }

    internal void RestoreCompletedOrders(IEnumerable<string> ids) => _completedOrders.UnionWith(ids);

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

    /// <summary>The day it is in the shop, or 0 before the first one.</summary>
    public int Today { get; internal set; }

    /// <summary>Some things are only offered when the shop has been open for a while.</summary>
    public bool IsUpgradeOut(Upgrade upgrade) => Today == 0 || Today >= upgrade.FirstDay;

    public bool CanBuy(UpgradeType type)
    {
        var upgrade = UpgradeCatalog.Get(type);

        return !Upgrades.Has(type)
            && IsUpgradeOut(upgrade)
            && RentDebt == 0
            && (upgrade.Requires is not { } first || Upgrades.Has(first))
            && Reputation.Value >= upgrade.RequiredReputation
            && Wallet.CanAfford(upgrade.Cost);
    }

    // --- New models ---

    private readonly HashSet<string> _knownModels = DeviceCatalog.All.Where(m => m.FirstDay == 1).Select(m => m.Id).ToHashSet();

    internal IReadOnlySet<string> KnownModels => _knownModels;
    internal void Learn(string modelId) => _knownModels.Add(modelId);

    /// <summary>False until the model has been released and the shop has got its first parts.</summary>
    public bool Knows(DeviceModel model) => _knownModels.Contains(model.Id);

    /// <summary>
    /// At most one new model a morning, and never one the shop has no tools for.
    /// The first battery and port are included, so nobody has to be turned away the same day.
    /// </summary>
    internal DeviceModel? ReleaseNewModel(int dayNumber)
    {
        var model = DeviceCatalog.All
            .Where(m => !Knows(m) && m.FirstDay <= dayNumber && RepairServices.CanRepair(m.Category, this))
            .MinBy(m => m.FirstDay);
        if (model is null)
            return null;

        Learn(model.Id);
        Inventory.AddStarterParts(model);
        return model;
    }

    // --- Apps on the player's phone ---

    public bool CanInstall(OwnApp app) => !Apps.Has(app) && Wallet.CanAfford(AppShop.Get(app).Price);

    /// <summary>Downloads an app. It is there at once, and stays.</summary>
    public void Install(OwnApp app)
    {
        if (!CanInstall(app))
            throw new InvalidOperationException($"{app} can't be downloaded.");

        if (AppShop.Get(app).Price is > 0 and var price)
            Wallet.Spend(price);
        Apps.Add(app);
    }

    public void BuyUpgrade(UpgradeType type)
    {
        var upgrade = UpgradeCatalog.Get(type);

        if (!CanBuy(type))
            throw new InvalidOperationException($"Cannot buy {upgrade.Name}.");

        Wallet.Spend(upgrade.Cost);
        Upgrades.Add(type);
        Diary.Remember($"Bought: {upgrade.Name}.");

        if (type == UpgradeType.MicroSolderingStation)
            Chips.AddStarterChips();
        if (type == UpgradeType.TabletKit)
            Inventory.AddStarterParts(DeviceCatalog.PomeloSlate);
        if (type == UpgradeType.LaptopBench)
            Inventory.AddStarterParts(DeviceCatalog.LumoBook);
        if (type == UpgradeType.ConsoleCorner)
        {
            foreach (var model in DeviceCatalog.All.Where(m => m.Category == DeviceCategory.Console && m.FirstDay == 1))
            {
                Learn(model.Id); // saves from before there were consoles
                Inventory.AddStarterParts(model);
            }
        }
    }
}
