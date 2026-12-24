using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Days;

public class WorkDay
{
    public const int OpeningTime = 9 * 60;
    public const int ClosingTime = 17 * 60;
    public const int BeforeClosingPickupTime = ClosingTime - 30;
    public const int TomorrowPickupTime = OpeningTime + 60;
    public const int TwoHours = 120;

    private const int MinArrivalGap = 20;
    private const int MaxArrivalGap = 60;
    private const int MinPatience = 60;
    private const int MaxPatience = 120;

    private readonly Workshop _workshop;
    private readonly RepairJobGenerator _generator;
    private readonly Random _random;
    private readonly List<WaitingCustomer> _queue = new();
    private int _nextArrivalAt;

    public int DayNumber { get; }
    public int CurrentTime { get; private set; } = OpeningTime;
    public RepairJob? QuickFixJob { get; private set; }
    public IReadOnlyList<WaitingCustomer> Queue => _queue;
    public WaitingCustomer? NextCustomer => _queue.Count > 0 ? _queue[0] : null;
    public IReadOnlyList<PartOrder> DeliveredThisMorning { get; }
    public DayReport Report { get; }

    /// <summary>False in the morning. Time stands still and nobody comes in until the player opens up.</summary>
    public bool HasOpened { get; private set; }

    public bool IsClosed => CurrentTime >= ClosingTime;
    public bool IsOver => IsClosed && QuickFixJob is null;

    public IReadOnlyList<RepairJob> BenchJobs =>
        (QuickFixJob is { } quickFix ? new[] { quickFix } : Array.Empty<RepairJob>())
            .Concat(_workshop.RepairShelf.Select(d => d.Job))
            .ToList();

    public WorkDay(int dayNumber, Workshop workshop, RepairJobGenerator generator, Random random)
    {
        DayNumber = dayNumber;
        _workshop = workshop;
        _generator = generator;
        _random = random;
        Report = new DayReport(dayNumber, workshop.Reputation);
        DeliveredThisMorning = workshop.DeliverPendingOrders();
    }

    /// <summary>Opens the shop and lets the first customers in.</summary>
    /// <param name="storyJob">A story customer who comes first, and waits all day if needed.</param>
    public void OpenShop(RepairJob? storyJob = null)
    {
        if (HasOpened)
            throw new InvalidOperationException("The shop has already opened today.");

        HasOpened = true;

        if (storyJob is not null)
            _queue.Add(new WaitingCustomer(storyJob, CurrentTime, ClosingTime - OpeningTime));

        SpawnDuePickups();

        // A story customer gets the shop to themselves for a while.
        if (storyJob is null)
            SpawnCustomer();
        else
            ScheduleNextArrival();
    }

    public void Advance(int minutes)
    {
        if (minutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(minutes), "Minutes must be positive.");

        for (var i = 0; i < minutes; i++)
            AdvanceOneMinute();
    }

    // --- Counter: new customers ---

    public bool CanAcceptQuickFix =>
        QuickFixJob is null && NextCustomer is { IsPickup: false } customer && customer.Job.IsQuickFix;

    public void AcceptQuickFix()
    {
        if (!CanAcceptQuickFix)
            throw new InvalidOperationException("The next customer has no quick fix, or the counter is busy.");

        QuickFixJob = Dequeue().Job;
    }

    public bool IsPromiseAvailable(PickupPromise promise) => promise switch
    {
        PickupPromise.InTwoHours => CurrentTime + TwoHours <= BeforeClosingPickupTime,
        PickupPromise.BeforeClosing => CurrentTime < BeforeClosingPickupTime,
        PickupPromise.Tomorrow => true,
        _ => false
    };

    public (int Day, int Minute) GetPickupTime(PickupPromise promise) => promise switch
    {
        PickupPromise.InTwoHours => (DayNumber, CurrentTime + TwoHours),
        PickupPromise.BeforeClosing => (DayNumber, BeforeClosingPickupTime),
        _ => (DayNumber + 1, TomorrowPickupTime)
    };

    public bool CanAcceptDropOff(PickupPromise promise) =>
        NextCustomer is { IsPickup: false } customer
        && !customer.Job.IsQuickFix
        && IsPromiseAvailable(promise);

    public DroppedOffJob AcceptDropOff(PickupPromise promise)
    {
        if (!CanAcceptDropOff(promise))
            throw new InvalidOperationException("Cannot accept that drop-off.");

        var job = Dequeue().Job;
        var (day, minute) = GetPickupTime(promise);
        Report.RecordDroppedOff();

        return _workshop.DropOff(job, day, minute);
    }

    public bool CanTurnAwayNextCustomer => NextCustomer is { IsPickup: false };

    public void TurnAwayNextCustomer()
    {
        if (!CanTurnAwayNextCustomer)
            throw new InvalidOperationException("There is no new customer to turn away.");

        Dequeue();
        Report.RecordTurnedAway();
        _workshop.Reputation.RecordTurnedAway();
    }

    // --- Counter: quick fix in progress ---

    public bool CanCompleteQuickFix => QuickFixJob?.Device.IsWorking == true;

    public void CompleteQuickFix()
    {
        var job = QuickFixJob ?? throw new InvalidOperationException("No quick fix in progress.");

        _workshop.CompleteJob(job);
        Report.RecordCompleted(job.Price);
        _workshop.Reputation.RecordHappyCustomer();
        QuickFixJob = null;
    }

    public void CancelQuickFix()
    {
        if (QuickFixJob is null)
            throw new InvalidOperationException("No quick fix in progress.");

        QuickFixJob = null;
        Report.RecordTurnedAway();
        _workshop.Reputation.RecordTurnedAway();
    }

    // --- Counter: pickups ---

    public bool CanHandBackPickup => NextCustomer?.Pickup is { } pickup && pickup.Job.Device.IsWorking;

    public bool CanExplainNotReady => NextCustomer?.Pickup is { } pickup && !pickup.Job.Device.IsWorking;

    public void HandBackPickup()
    {
        if (!CanHandBackPickup)
            throw new InvalidOperationException("There is no finished device to hand back.");

        var pickup = Dequeue().Pickup!;
        _workshop.CompletePickup(pickup);
        _workshop.Relationships.RecordPickup(pickup.Job.CustomerName, DayNumber);
        Report.RecordCompleted(pickup.Job.Price);
        _workshop.Reputation.RecordHappyCustomer();
    }

    public void ExplainNotReady()
    {
        if (!CanExplainNotReady)
            throw new InvalidOperationException("There is no unfinished pickup to explain.");

        var pickup = Dequeue().Pickup!;
        Report.RecordMissedPickup();

        if (pickup.MissedPickups == 0)
        {
            pickup.RecordMissedPickup();
            pickup.Reschedule(DayNumber + 1, TomorrowPickupTime);
            _workshop.Reputation.RecordMissedPickup();
        }
        else
        {
            _workshop.CancelDropOff(pickup);
            _workshop.Reputation.RecordAngryCustomer();
        }
    }

    // --- Bench and parts ---

    public RepairBench OpenBench(RepairJob job)
    {
        if (!BenchJobs.Contains(job))
            throw new InvalidOperationException("That device is not in the shop.");

        return new RepairBench(job, _workshop, _random);
    }

    public PartOrder OrderParts(PartKey part, int quantity)
    {
        var order = _workshop.OrderParts(part, quantity);
        Report.RecordPartsOrdered(order.Cost);
        return order;
    }

    // --- Time ---

    private void AdvanceOneMinute()
    {
        if (!HasOpened || IsOver)
            return;

        CurrentTime++;

        if (IsClosed)
        {
            SendQueueHome();
            return;
        }

        RemoveImpatientCustomers();
        SpawnDuePickups();

        if (CurrentTime >= _nextArrivalAt)
            SpawnCustomer();
    }

    private void SpawnCustomer()
    {
        var job = _generator.Generate(_workshop.PriceMultiplier, RepairServices.Offered(DayNumber, _workshop));
        _queue.Add(new WaitingCustomer(job, CurrentTime, RollPatience()));
        ScheduleNextArrival();
    }

    private void ScheduleNextArrival()
    {
        var gap = _random.Next(MinArrivalGap, MaxArrivalGap + 1) * _workshop.ArrivalGapMultiplier;
        _nextArrivalAt = CurrentTime + (int)Math.Round(gap);
    }

    private void SpawnDuePickups()
    {
        foreach (var pickup in _workshop.RepairShelf)
        {
            if (!pickup.IsDue(DayNumber, CurrentTime) || _queue.Any(c => c.Pickup == pickup))
                continue;

            _queue.Add(new WaitingCustomer(pickup.Job, CurrentTime, RollPatience(), pickup));
        }
    }

    private int RollPatience()
    {
        var basePatience = _random.Next(MinPatience, MaxPatience + 1);
        return (int)Math.Round(basePatience * _workshop.Upgrades.PatienceMultiplier);
    }

    private void RemoveImpatientCustomers()
    {
        var leaving = _queue.Where(c => c.HasGivenUp(CurrentTime)).ToList();
        SendAway(leaving);
        _workshop.Reputation.RecordCustomersGaveUp(leaving.Count);
    }

    private void SendQueueHome()
    {
        var leaving = _queue.ToList();
        SendAway(leaving);
        _workshop.Reputation.RecordCustomersSentHome(leaving.Count);
    }

    private void SendAway(List<WaitingCustomer> leaving)
    {
        foreach (var customer in leaving)
        {
            _queue.Remove(customer);
            customer.Pickup?.Reschedule(DayNumber + 1, TomorrowPickupTime);
        }

        Report.RecordLost(leaving.Count);
    }

    private WaitingCustomer Dequeue()
    {
        var customer = _queue[0];
        _queue.RemoveAt(0);
        return customer;
    }
}
