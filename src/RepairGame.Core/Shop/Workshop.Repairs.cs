using RepairGame.Core.Apps;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Shop;

/// <summary>The devices people leave, what the player learns from them, and what happens to the old parts.</summary>
public partial class Workshop
{
    private readonly List<DroppedOffJob> _repairShelf = new();

    public IReadOnlyList<DroppedOffJob> RepairShelf => _repairShelf;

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

    /// <summary>Swaps the part for a new one from the shelf, or for one from the box of used parts.</summary>
    /// <param name="isDead">Only for used parts: this one doesn't work either.</param>
    /// <returns>What happened to the old one.</returns>
    public OldPart ReplaceComponent(RepairJob job, ComponentType type, bool isUsed = false, bool isDead = false)
    {
        var component = job.Device.GetComponent(type);
        if (component.IsReplaced)
            throw new InvalidOperationException($"{type} has already been replaced.");

        var part = PartKey.For(job.Device.Model, type);
        if (isUsed)
            Inventory.TakeUsed(part);
        else
            Inventory.Take(part);

        // Swapping a part that worked teaches nobody anything, and neither does a second try with the same one.
        if (!component.IsBroken)
            job.WastedParts++;
        else if (!component.IsUsed)
            LearnFrom(type);

        if (isUsed)
        {
            component.ReplaceWithUsed(isDead);
            ScrapParts++;
            return OldPart.Scrap;
        }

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
}
