using RepairGame.Core.Apps;
using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Home;
using RepairGame.Core.Jobs;
using RepairGame.Core.Player;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;

namespace RepairGame.Core.Shop;

/// <summary>
/// Everything the player owns and has done. The other files have the parts and orders, the repairs, the used phones and the town.
/// </summary>
public partial class Workshop
{
    private readonly PriceList _priceList;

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

    /// <summary>The colours, the sign and the posters in the shop.</summary>
    public ShopLook Look { get; } = new();

    /// <summary>The phone from the forgotten box that the player is working on, or null. See <see cref="ForgottenBox"/>.</summary>
    public RepairJob? ForgottenJob { get; internal set; }

    public CustomerBook Customers { get; } = new();
    public Diary Diary { get; } = new();

    internal PriceList Prices => _priceList;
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

    // --- Rent ---

    /// <summary>Rent the player couldn't pay. The landlord allows no upgrades until it's settled.</summary>
    public int RentDebt { get; internal set; }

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

    /// <summary>The player has it, or has been told about it. The rest is only "????" in the list.</summary>
    public bool IsUpgradeKnown(Upgrade upgrade) =>
        Upgrades.Has(upgrade.Type) || IsUpgradeOut(upgrade) && (upgrade.Requires is not { } first || Upgrades.Has(first));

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
        if (type == UpgradeType.UsbAdapter)
            Accessories.AddStarterSticks();
        if (type == UpgradeType.TabletKit)
            Inventory.AddStarterParts(DeviceCatalog.PomeloSlate);
        if (type == UpgradeType.LaptopBench)
            Inventory.AddStarterParts(DeviceCatalog.LumoBook);
        if (type == UpgradeType.ConsoleCorner)
            AddFirstModels(DeviceCategory.Console);
        if (type == UpgradeType.WatchKit)
            AddFirstModels(DeviceCategory.Watch);
    }

    private void AddFirstModels(DeviceCategory category)
    {
        foreach (var model in DeviceCatalog.All.Where(m => m.Category == category && m.FirstDay == 1))
        {
            Learn(model.Id); // saves from before there were any
            Inventory.AddStarterParts(model);
        }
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

    // --- The flat ---

    public bool CanBuyFurniture(Furniture type) => !Home.Has(type) && Wallet.CanAfford(FurnitureCatalog.Get(type).Cost);

    public void BuyFurniture(Furniture type)
    {
        if (!CanBuyFurniture(type))
            throw new InvalidOperationException("It's already there, or not enough money for it.");

        Wallet.Spend(FurnitureCatalog.Get(type).Cost);
        Home.Add(type);
    }

    // --- The look of the shop ---

    public bool CanBuyDecor(DecorItem item) => !Look.Has(item) && Wallet.CanAfford(item.Cost);

    /// <summary>Buys it and puts it up at once.</summary>
    public void BuyDecor(DecorItem item, DecorSpot spot)
    {
        if (!CanBuyDecor(item))
            throw new InvalidOperationException("It's already bought, or not enough money for it.");

        Look.Add(item);
        Look.Use(spot, item);
        Wallet.Spend(item.Cost);
    }
}
