using RepairGame.Core.Days;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Days;

public class WorkDayTests
{
    private static WorkDay CreateDay(int seed = 1)
    {
        var random = new Random(seed);
        var prices = PriceList.Default();
        var workshop = new Workshop(new Wallet(10_000), prices);
        var generator = new RepairJobGenerator(random, prices);
        return new WorkDay(1, workshop, generator, random);
    }

    [Fact]
    public void NewDay_StartsAtOpeningWithOneCustomerWaiting()
    {
        var day = CreateDay();

        Assert.Equal(WorkDay.OpeningTime, day.CurrentTime);
        Assert.Single(day.Queue);
        Assert.Null(day.CurrentJob);
    }

    [Fact]
    public void TakeNextCustomer_MovesCustomerToBench()
    {
        var day = CreateDay();
        var firstInLine = day.Queue[0].Job;

        day.TakeNextCustomer();

        Assert.Same(firstInLine, day.CurrentJob);
        Assert.Empty(day.Queue);
    }

    [Fact]
    public void TakeNextCustomer_WithEmptyQueue_Throws()
    {
        var day = CreateDay();
        day.TakeNextCustomer();

        Assert.Throws<InvalidOperationException>(() => day.TakeNextCustomer());
    }

    [Fact]
    public void WaitingTooLong_MakesCustomerLeave()
    {
        var day = CreateDay();
        var firstCustomer = day.Queue[0];

        day.Advance(121);

        Assert.DoesNotContain(firstCustomer, day.Queue);
        Assert.True(day.Report.LostCustomers >= 1);
    }

    [Fact]
    public void Advance_OverTime_BringsNewCustomers()
    {
        var day = CreateDay();
        day.TakeNextCustomer();

        day.Advance(61);

        Assert.NotEmpty(day.Queue);
    }

    [Fact]
    public void AtClosing_QueueIsSentHome()
    {
        var day = CreateDay();

        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);

        Assert.True(day.IsClosed);
        Assert.Empty(day.Queue);
        Assert.True(day.IsOver);
    }

    [Fact]
    public void AfterClosing_DayIsNotOverUntilBenchIsEmpty()
    {
        var day = CreateDay();
        day.TakeNextCustomer();

        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);

        Assert.True(day.IsClosed);
        Assert.False(day.IsOver);

        day.TurnAwayCurrentJob();

        Assert.True(day.IsOver);
    }

    [Fact]
    public void CompletingJob_IsRecordedInReport()
    {
        var day = CreateDay();
        day.TakeNextCustomer();
        var job = day.CurrentJob!;
        var brokenType = job.Device.Components.Single(c => c.IsBroken).Type;

        day.ReplaceComponent(brokenType);
        day.CompleteCurrentJob();

        Assert.Equal(job.Price, day.Report.Earned);
        Assert.Equal(day.GetPartCost(brokenType), day.Report.PartsCost);
        Assert.Equal(job.Price - day.GetPartCost(brokenType), day.Report.Profit);
        Assert.Equal(1, day.Report.CompletedJobs);
        Assert.Null(day.CurrentJob);
    }

    [Fact]
    public void TurningAway_IsRecordedInReport()
    {
        var day = CreateDay();
        day.TakeNextCustomer();

        day.TurnAwayCurrentJob();

        Assert.Equal(1, day.Report.TurnedAway);
        Assert.Null(day.CurrentJob);
    }

    [Fact]
    public void Advance_WithZeroMinutes_Throws()
    {
        var day = CreateDay();

        Assert.Throws<ArgumentOutOfRangeException>(() => day.Advance(0));
    }
}