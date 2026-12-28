using RepairGame.Core.Economy;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Shop;

/// <summary>What the player does for the town and gets back from it.</summary>
public partial class Workshop
{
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

    /// <summary>The day the player has invited people for, or 0. See <see cref="LongTable"/>.</summary>
    public int LongTableDay { get; internal set; }

    internal void AddKeepsake(string id)
    {
        if (!_keepsakes.Contains(id))
            _keepsakes.Add(id);
    }

    internal void AddPresent(string id) => _presentsGiven.Add(id);
    internal void AddFoundMemory(string id) => _foundMemories.Add(id);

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

    // --- Errands from the notice board ---

    /// <summary>The errand from the notice board the player is working on, or null.</summary>
    public Errand? ActiveErrand { get; private set; }

    private readonly HashSet<string> _completedErrands = new();
    public IReadOnlySet<string> CompletedErrands => _completedErrands;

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

    // --- Small jobs out in town ---

    private readonly List<TownJob> _townJobs = new();
    private readonly HashSet<string> _completedRequests = new();
    private readonly HashSet<string> _readNotes = new();

    /// <summary>What the player has promised people in town, see <see cref="TownRequests"/>.</summary>
    public IReadOnlyList<TownJob> TownJobs => _townJobs;
    public IReadOnlySet<string> CompletedRequests => _completedRequests;

    /// <summary>The last day a small note was torn off the board, or 0.</summary>
    public int LastNoteDay { get; internal set; }

    /// <summary>What the player has already read on the board, see <see cref="BoardNews"/>.</summary>
    public IReadOnlySet<string> ReadNotes => _readNotes;

    internal void AddTownJob(TownJob job) => _townJobs.Add(job);
    internal void DropTownJob(TownJob job) => _townJobs.Remove(job);

    internal void FinishTownJob(TownJob job)
    {
        _townJobs.Remove(job);
        _completedRequests.Add(job.Request.Id);
    }

    internal void RestoreCompletedRequests(IEnumerable<string> ids) => _completedRequests.UnionWith(ids);

    /// <summary>Notes that are gone are forgotten, so the list never grows.</summary>
    internal void SetReadNotes(IEnumerable<string> keys)
    {
        _readNotes.Clear();
        _readNotes.UnionWith(keys);
    }

    // --- Coffee from the cafe ---

    /// <summary>A thermos from the cafe, for the customers on the next day the shop opens.</summary>
    public bool HasCoffee { get; internal set; }

    public bool CanBuyCoffee => !HasCoffee && Wallet.CanAfford(Cafe.CoffeePrice);

    public void BuyCoffee()
    {
        if (!CanBuyCoffee)
            throw new InvalidOperationException("There is coffee already, or not enough money for it.");

        Wallet.Spend(Cafe.CoffeePrice);
        HasCoffee = true;
    }
}
