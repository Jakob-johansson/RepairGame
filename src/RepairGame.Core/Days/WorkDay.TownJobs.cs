using RepairGame.Core.Jobs;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Days;

/// <summary>The small jobs out in town, see <see cref="TownRequests"/>.</summary>
public partial class WorkDay
{
    private TownOffer? _streetOffer;
    private TownOffer? _boardNote;
    private bool _hasMadeStreetOffer;
    private bool _hasMadeBoardNote;

    /// <summary>What happened to promises that ran out of time last night.</summary>
    public IReadOnlyList<string> LateTownJobs { get; private set; } = [];

    /// <summary>Somebody in the street with a phone in their hand, or null. The same one all day, until the player says yes.</summary>
    public TownOffer? StreetOffer
    {
        get
        {
            if (!_hasMadeStreetOffer)
            {
                _hasMadeStreetOffer = true;
                _streetOffer = TownRequests.CreateStreetOffer(_workshop, _workshop.Prices, DayNumber, TooBusyForHelp(BusyCustomers()));
            }

            return _streetOffer;
        }
    }

    /// <summary>The small note on the board, or null when the player has torn it off.</summary>
    public TownOffer? BoardNote
    {
        get
        {
            if (!_hasMadeBoardNote)
            {
                _hasMadeBoardNote = true;
                _boardNote = TownRequests.CreateNote(_workshop, _workshop.Prices, DayNumber, TooBusyForHelp(BusyInTown()));
            }

            return _boardNote;
        }
    }

    // A promise lasts for days, and the young ones are in the shop one evening a week. They can't wait somewhere else then.
    private HashSet<string> TooBusyForHelp(IEnumerable<string> busy) =>
        (YouthWorkshop.IsOpen(_workshop) ? busy.Concat(YouthWorkshop.Members) : busy).ToHashSet();

    public bool CanTakeTownJob => _workshop.TownJobs.Count < TownRequests.MostAtOnce;

    public TownJob TakeStreetJob()
    {
        var job = Accept(StreetOffer);
        _streetOffer = null;
        return job;
    }

    /// <summary>Tears the note off the board. There is a new one in a day or two.</summary>
    public TownJob TakeBoardNote()
    {
        var job = Accept(BoardNote);
        _boardNote = null;
        _workshop.LastNoteDay = DayNumber;
        return job;
    }

    private TownJob Accept(TownOffer? offer)
    {
        if (offer is null || !CanTakeTownJob)
            throw new InvalidOperationException("Nobody is asking for help, or there is too much to do already.");

        var job = TownRequests.Accept(offer, DayNumber);
        _workshop.AddTownJob(job);
        return job;
    }

    /// <summary>Everybody who waits for the player at this place right now.</summary>
    public IReadOnlyList<TownJob> WaitingAt(MeetingPlace place) => place.IsAnybodyThere(this)
        ? _workshop.TownJobs.Where(j => j.WhereIs(DayNumber) == place).ToList() : [];

    /// <summary>What somebody has lost here, and the player has promised to look for.</summary>
    public IReadOnlyList<TownJob> LostAt(MeetingPlace place) =>
        _workshop.TownJobs.Where(j => j is { IsLost: true, IsPickedUp: false } && j.Request.MeetAt == place).ToList();

    /// <summary>The phone changes hands, or the lost thing is found.</summary>
    public void PickUp(TownJob job)
    {
        if (job.IsPickedUp || !_workshop.TownJobs.Contains(job))
            throw new InvalidOperationException("There is nothing to pick up.");

        job.IsPickedUp = true;
    }

    /// <returns>What the player was paid.</returns>
    public int GiveBack(TownJob job)
    {
        if (!job.IsReady || !_workshop.TownJobs.Contains(job))
            throw new InvalidOperationException("It isn't ready to be given back.");

        var pay = CollectPay(job);
        if (job.IsLost)
        {
            _workshop.Reputation.RecordGoodDeed(TownRequests.FinderReputation);
            return pay;
        }

        _workshop.Customers.Record(job.Job, job.Job.IsCleanJob ? VisitEnd.CleanJob : VisitEnd.Repaired, DayNumber);
        _workshop.Reputation.RecordHappyCustomer();
        if (job.Job.HasUsedParts)
            _workshop.Reputation.RecordUsedPart();
        return pay;
    }

    private int CollectPay(TownJob job)
    {
        var pay = job.Pay;
        job.Job.Complete();
        _workshop.Wallet.Earn(pay);
        _workshop.FinishTownJob(job);
        if (job.IsLost)
            Report.RecordOrder(pay);
        else
            Report.RecordCompleted(pay, job.Job.IsCleanJob);
        return pay;
    }

    // Everybody needs their phone back some day. A promise nobody started on costs nothing.
    private void CollectLateTownJobs() => LateTownJobs = _workshop.TownJobs.Where(j => DayNumber > j.DueDay).ToList().Select(CollectLate).ToList();

    private string CollectLate(TownJob job)
    {
        if (job.IsReady)
            return $"{job.Person} got tired of waiting and came by for the {job.Model.Name}: +{CollectPay(job)} kr.";

        _workshop.DropTownJob(job);
        if (job.IsLost)
            return $"{job.Person} found the {job.Model.Name}. It was in the other jacket.";
        if (!job.IsPickedUp)
            return $"{job.Person} couldn't wait any longer, and asked somebody else about the {job.Model.Name}.";

        _workshop.Reputation.RecordCustomersSentHome(1);
        return $"{job.Person} came by for the {job.Model.Name}. It wasn't done, so they took it home as it was.";
    }

    private readonly Dictionary<(string Person, bool IsEvening), int> _chats = new();

    /// <summary>The next thing somebody in town has to say, see <see cref="StreetTalk"/>. Null when they are done for now.</summary>
    public string? ChatWith(string person)
    {
        var key = (person, TownHours.IsEvening(this));
        var said = _chats.GetValueOrDefault(key);
        _chats[key] = said + 1;
        return StreetTalk.Lines(person, _workshop, this).ElementAtOrDefault(said);
    }

    /// <summary>People who stand somewhere because of the player, so they can't be out for a walk as well.</summary>
    public IReadOnlySet<string> BusyInTown()
    {
        var names = _workshop.TownJobs.Select(j => j.Person).ToHashSet();
        if (_streetOffer is { } offer)
            names.Add(offer.Person);
        if (_boardNote is { } note)
            names.Add(note.Person);
        if (YouthWorkshop.IsEvening(this, _workshop))
            names.UnionWith(YouthWorkshop.Members);
        return names;
    }
}
