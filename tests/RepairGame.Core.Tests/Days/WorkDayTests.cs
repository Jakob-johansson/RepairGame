using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Days;

public class WorkDayTests
{
    private static Inventory FullStock()
    {
        var inventory = new Inventory();
        foreach (var model in DeviceCatalog.All)
            foreach (var type in model.Components)
                inventory.Add(PartKey.For(model, type), 10);
        return inventory;
    }

    private static (WorkDay Day, Workshop Workshop) CreateDay(int seed = 1, Workshop? workshop = null)
    {
        var random = new Random(seed);
        var prices = PriceList.Default();
        workshop ??= new Workshop(new Wallet(10_000), prices, inventory: FullStock());
        var generator = new RepairJobGenerator(random, prices);
        return (new WorkDay(1, workshop, generator, random), workshop);
    }

    private static void RepairCurrentJob(WorkDay day)
    {
        var brokenType = day.CurrentJob!.Device.Components.Single(c => c.IsBroken).Type;
        day.ReplaceComponent(brokenType);
    }

    // --- Customers and queue ---

    [Fact]
    public void NewDay_StartsAtOpeningWithOneCustomerWaiting()
    {
        var (day, _) = CreateDay();

        Assert.Equal(WorkDay.OpeningTime, day.CurrentTime);
        Assert.Single(day.Queue);
        Assert.Null(day.CurrentJob);
    }

    [Fact]
    public void TakeNextCustomer_MovesCustomerToBench()
    {
        var (day, _) = CreateDay();
        var firstInLine = day.Queue[0].Job;

        day.TakeNextCustomer();

        Assert.Same(firstInLine, day.CurrentJob);
        Assert.Empty(day.Queue);
    }

    [Fact]
    public void TakeNextCustomer_WithEmptyQueue_Throws()
    {
        var (day, _) = CreateDay();
        day.TakeNextCustomer();

        Assert.Throws<InvalidOperationException>(() => day.TakeNextCustomer());
    }

    [Fact]
    public void WaitingTooLong_MakesCustomerLeave()
    {
        var (day, _) = CreateDay();
        var firstCustomer = day.Queue[0];

        day.Advance(121);

        Assert.DoesNotContain(firstCustomer, day.Queue);
        Assert.True(day.Report.LostCustomers >= 1);
    }

    [Fact]
    public void Advance_OverTime_BringsNewCustomers()
    {
        var (day, _) = CreateDay();
        day.TakeNextCustomer();

        // Longest possible gap is 60 min × 1.5 (reputation 0) = 90 min
        day.Advance(91);

        Assert.NotEmpty(day.Queue);
    }

    [Fact]
    public void AtClosing_QueueIsSentHome()
    {
        var (day, _) = CreateDay();

        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);

        Assert.True(day.IsClosed);
        Assert.Empty(day.Queue);
        Assert.True(day.IsOver);
    }

    [Fact]
    public void AfterClosing_DayIsNotOverUntilBenchIsEmpty()
    {
        var (day, _) = CreateDay();
        day.TakeNextCustomer();

        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);

        Assert.True(day.IsClosed);
        Assert.False(day.IsOver);

        day.TurnAwayCurrentJob();

        Assert.True(day.IsOver);
    }

    [Fact]
    public void Advance_WithZeroMinutes_Throws()
    {
        var (day, _) = CreateDay();

        Assert.Throws<ArgumentOutOfRangeException>(() => day.Advance(0));
    }

    // --- Stock and orders ---

    [Fact]
    public void NewDay_DeliversPendingOrders()
    {
        var workshop = new Workshop(new Wallet(10_000), PriceList.Default(), inventory: new Inventory());
        var pomeloScreen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);
        workshop.OrderParts(pomeloScreen, 3);

        var (day, _) = CreateDay(workshop: workshop);

        Assert.Single(workshop.Storage);
        Assert.Equal(0, workshop.Inventory.GetCount(pomeloScreen));
        Assert.Single(day.DeliveredThisMorning);
        Assert.Empty(workshop.PendingOrders);
    }

    [Fact]
    public void OrderingParts_IsRecordedInReport()
    {
        var (day, workshop) = CreateDay();
        var pomeloBattery = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Battery);
        var cost = workshop.GetOrderCost(pomeloBattery, 2);

        day.OrderParts(pomeloBattery, 2);

        Assert.Equal(cost, day.Report.PartsCost);
        Assert.Equal(-cost, day.Report.Profit);
    }

    // --- Report and reputation ---

    [Fact]
    public void CompletingJob_IsRecordedInReport()
    {
        var (day, _) = CreateDay();
        day.TakeNextCustomer();
        var job = day.CurrentJob!;

        RepairCurrentJob(day);
        day.CompleteCurrentJob();

        Assert.Equal(job.Price, day.Report.Earned);
        Assert.Equal(job.Price, day.Report.Profit);
        Assert.Equal(1, day.Report.CompletedJobs);
        Assert.Null(day.CurrentJob);
    }

    [Fact]
    public void TurningAway_IsRecordedInReport()
    {
        var (day, _) = CreateDay();
        day.TakeNextCustomer();

        day.TurnAwayCurrentJob();

        Assert.Equal(1, day.Report.TurnedAway);
        Assert.Null(day.CurrentJob);
    }

    [Fact]
    public void CompletingJob_IncreasesReputation()
    {
        var (day, workshop) = CreateDay();
        var before = workshop.Reputation.Value;
        day.TakeNextCustomer();
        RepairCurrentJob(day);

        day.CompleteCurrentJob();

        Assert.Equal(before + Reputation.HappyCustomerBonus, workshop.Reputation.Value);
        Assert.Equal(Reputation.HappyCustomerBonus, day.Report.ReputationChange);
    }

    [Fact]
    public void TurningAway_DecreasesReputation()
    {
        var (day, workshop) = CreateDay();
        var before = workshop.Reputation.Value;
        day.TakeNextCustomer();

        day.TurnAwayCurrentJob();

        Assert.Equal(before - Reputation.TurnedAwayPenalty, workshop.Reputation.Value);
    }

    [Fact]
    public void CustomerGivingUp_DecreasesReputation()
    {
        var (day, workshop) = CreateDay();
        var before = workshop.Reputation.Value;

        day.Advance(121);

        Assert.True(workshop.Reputation.Value < before);
    }
}
