using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Days;

public class WorkDay
{
    public const int OpeningTime = 9 * 60;
    public const int ClosingTime = 17 * 60;

    private const int MinArrivalGap = 20;
    private const int MaxArrivalGap = 60;
    private const int MinPatience = 60;
    private const int MaxPatience = 120;

    private readonly Workshop _workshop;
    private readonly RepairJobGenerator _generator;
    private readonly Random _random;
    private readonly List<WaitingCustomer> _queue = new();
    private int _nextArrivalAt;

    public int CurrentTime { get; private set; } = OpeningTime;
    public RepairJob? CurrentJob { get; private set; }
    public IReadOnlyList<WaitingCustomer> Queue => _queue;
    public IReadOnlyList<PartOrder> DeliveredThisMorning { get; }
    public DayReport Report { get; }

    public bool IsClosed => CurrentTime >= ClosingTime;
    public bool IsOver => IsClosed && CurrentJob is null;
    public bool CanTakeNextCustomer => CurrentJob is null && _queue.Count > 0;

    public WorkDay(int dayNumber, Workshop workshop, RepairJobGenerator generator, Random random)
    {
        _workshop = workshop;
        _generator = generator;
        _random = random;
        Report = new DayReport(dayNumber, workshop.Reputation);
        DeliveredThisMorning = workshop.DeliverPendingOrders();

        SpawnCustomer();
    }

    public void Advance(int minutes)
    {
        if (minutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(minutes), "Minutes must be positive.");

        for (var i = 0; i < minutes; i++)
            AdvanceOneMinute();
    }

    public void TakeNextCustomer()
    {
        if (!CanTakeNextCustomer)
            throw new InvalidOperationException("There is no customer to take.");

        CurrentJob = _queue[0].Job;
        _queue.RemoveAt(0);
    }

    public bool TestComponent(ComponentType type) =>
     RequireCurrentJob().Device.TestComponent(type);

    public RepairBench OpenBench() => new(RequireCurrentJob(), _workshop, _random);

    public int GetStock(ComponentType type) =>
        _workshop.Inventory.GetCount(PartKey.For(RequireCurrentJob().Device.Model, type));

    public bool CanReplace(ComponentType type) =>
        CurrentJob is not null && _workshop.CanReplace(CurrentJob, type);

    public void ReplaceComponent(ComponentType type) =>
        _workshop.ReplaceComponent(RequireCurrentJob(), type);

    public PartOrder OrderParts(PartKey part, int quantity)
    {
        var order = _workshop.OrderParts(part, quantity);
        Report.RecordPartsOrdered(order.Cost);
        return order;
    }

    public void CompleteCurrentJob()
    {
        var job = RequireCurrentJob();
        _workshop.CompleteJob(job);
        Report.RecordCompleted(job.Price);
        _workshop.Reputation.RecordHappyCustomer();
        CurrentJob = null;
    }

    public void TurnAwayCurrentJob()
    {
        RequireCurrentJob();
        Report.RecordTurnedAway();
        _workshop.Reputation.RecordTurnedAway();
        CurrentJob = null;
    }

    private void AdvanceOneMinute()
    {
        if (IsOver)
            return;

        CurrentTime++;

        if (IsClosed)
        {
            SendQueueHome();
            return;
        }

        RemoveImpatientCustomers();

        if (CurrentTime >= _nextArrivalAt)
            SpawnCustomer();
    }

    private void SpawnCustomer()
    {
        var job = _generator.Generate(_workshop.PriceMultiplier);

        var basePatience = _random.Next(MinPatience, MaxPatience + 1);
        var patience = (int)Math.Round(basePatience * _workshop.Upgrades.PatienceMultiplier);
        _queue.Add(new WaitingCustomer(job, CurrentTime, patience));

        var gap = _random.Next(MinArrivalGap, MaxArrivalGap + 1) * _workshop.ArrivalGapMultiplier;
        _nextArrivalAt = CurrentTime + (int)Math.Round(gap);
    }

    private void RemoveImpatientCustomers()
    {
        var lost = _queue.RemoveAll(c => c.HasGivenUp(CurrentTime));
        Report.RecordLost(lost);
        _workshop.Reputation.RecordCustomersGaveUp(lost);
    }

    private void SendQueueHome()
    {
        var count = _queue.Count;
        Report.RecordLost(count);
        _workshop.Reputation.RecordCustomersSentHome(count);
        _queue.Clear();
    }

    private RepairJob RequireCurrentJob() =>
        CurrentJob ?? throw new InvalidOperationException("There is no job on the bench.");
}
