using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Tests.Repairs;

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

    private static Workshop CreateWorkshop(Inventory? inventory = null) =>
        new(new Wallet(10_000), PriceList.Default(), inventory: inventory ?? FullStock());

    private static (WorkDay Day, Workshop Workshop) CreateDay(
        int seed = 1,
        double quickFixChance = 0,
        Workshop? workshop = null)
    {
        workshop ??= CreateWorkshop();
        return (CreateDayFor(workshop, dayNumber: 1, seed, quickFixChance), workshop);
    }

    private static WorkDay CreateDayFor(Workshop workshop, int dayNumber, int seed = 1, double quickFixChance = 0)
    {
        var random = new Random(seed + dayNumber);
        var generator = new RepairJobGenerator(random, PriceList.Default(), quickFixChance);
        var day = new WorkDay(dayNumber, workshop, generator, random);
        day.OpenShop();
        return day;
    }

    private static WaitingCustomer PickupFor(WorkDay day, DroppedOffJob droppedOff) =>
        day.Queue.Single(c => c.Pickup == droppedOff);

    private static void BringToFront(WorkDay day, WaitingCustomer target)
    {
        while (day.NextCustomer != target)
            day.TurnAwayNextCustomer();
    }

    // --- Opening the shop ---

    [Fact]
    public void BeforeOpening_TimeStandsStillAndNobodyComes()
    {
        var random = new Random(1);
        var day = new WorkDay(1, CreateWorkshop(), new RepairJobGenerator(random, PriceList.Default()), random);

        day.Advance(300);

        Assert.False(day.HasOpened);
        Assert.Equal(WorkDay.OpeningTime, day.CurrentTime);
        Assert.Empty(day.Queue);
    }

    [Fact]
    public void OpeningTwice_IsNotAllowed()
    {
        var (day, _) = CreateDay();

        Assert.Throws<InvalidOperationException>(() => day.OpenShop());
    }

    [Fact]
    public void StoryCustomer_ComesFirstAndWaitsAllDay()
    {
        var random = new Random(1);
        var generator = new RepairJobGenerator(random, PriceList.Default());
        var day = new WorkDay(1, CreateWorkshop(), generator, random);
        var storyJob = generator.Generate();

        day.OpenShop(storyJob);
        Assert.Same(storyJob, Assert.Single(day.Queue).Job);

        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime - 1);
        Assert.Same(storyJob, day.NextCustomer?.Job);
    }

    // --- Customers and queue ---

    [Fact]
    public void NewDay_StartsAtOpeningWithOneCustomerWaiting()
    {
        var (day, _) = CreateDay();

        Assert.Equal(WorkDay.OpeningTime, day.CurrentTime);
        Assert.Single(day.Queue);
        Assert.Null(day.QuickFixJob);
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
        day.AcceptDropOff(PickupPromise.Tomorrow);

        // Longest possible gap is 60 min × 1.5 (reputation 0) = 90 min
        day.Advance(91);

        Assert.NotEmpty(day.Queue);
    }

    [Fact]
    public void AtClosing_WaitingCustomersStay_UntilTheirPatienceRunsOut()
    {
        var (day, workshop) = CreateDay();
        while (!day.IsClosed)
            day.Advance(1);

        var waiting = day.Queue.ToList();
        Assert.NotEmpty(waiting);
        Assert.False(day.IsOver);

        var lost = day.Report.LostCustomers;
        var reputation = workshop.Reputation.Value;
        day.AcceptDropOff(PickupPromise.Tomorrow);
        Assert.Equal(lost, day.Report.LostCustomers);
        Assert.Equal(reputation, workshop.Reputation.Value);

        // Everybody else gives up in the end, and nobody new comes in.
        while (!day.IsOver)
        {
            Assert.All(day.Queue, customer => Assert.Contains(customer, waiting));
            day.Advance(1);
        }

        Assert.Equal(lost + waiting.Count - 1, day.Report.LostCustomers);
    }

    [Fact]
    public void StoryCustomer_IsStillThereJustAfterClosing()
    {
        var random = new Random(1);
        var day = new WorkDay(1, CreateWorkshop(), new RepairJobGenerator(random, PriceList.Default(), 0), random);
        day.OpenShop(IngaStory.CreateJob(PriceList.Default(), 1, new HashSet<string>()));

        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime + 1);

        Assert.Equal(IngaStory.CustomerName, day.NextCustomer?.Job.CustomerName);
    }

    [Fact]
    public void Advance_WithZeroMinutes_Throws()
    {
        var (day, _) = CreateDay();

        Assert.Throws<ArgumentOutOfRangeException>(() => day.Advance(0));
    }

    [Fact]
    public void CustomerGivingUp_DecreasesReputation()
    {
        var (day, workshop) = CreateDay();
        var before = workshop.Reputation.Value;

        day.Advance(121);

        Assert.True(workshop.Reputation.Value < before);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void FirstDay_CustomersOnlyBringStarterRepairs(int seed)
    {
        var (day, _) = CreateDay(seed);

        var broken = day.Queue[0].Job.Device.Components.Single(c => c.IsBroken).Type;

        Assert.Contains(broken, new[] { ComponentType.Battery, ComponentType.ChargingPort });
    }

    // --- Drop-off ---

    [Fact]
    public void AcceptDropOff_PutsJobOnRepairShelfAndCustomerLeaves()
    {
        var (day, workshop) = CreateDay();

        var droppedOff = day.AcceptDropOff(PickupPromise.BeforeClosing);

        Assert.Empty(day.Queue);
        Assert.Single(workshop.RepairShelf);
        Assert.Equal(day.DayNumber, droppedOff.PickupDay);
        Assert.Equal(WorkDay.BeforeClosingPickupTime, droppedOff.PickupMinute);
        Assert.Equal(1, day.Report.DroppedOff);
    }

    [Fact]
    public void QuickFix_CannotBeDroppedOff()
    {
        var (day, _) = CreateDay(quickFixChance: 1);

        Assert.False(day.CanAcceptDropOff(PickupPromise.Tomorrow));
        Assert.Throws<InvalidOperationException>(() => day.AcceptDropOff(PickupPromise.Tomorrow));
    }

    [Fact]
    public void InTwoHours_IsNotAvailableLateInTheDay()
    {
        var (day, _) = CreateDay();

        day.Advance(15 * 60 + 30 - WorkDay.OpeningTime);

        Assert.False(day.IsPromiseAvailable(PickupPromise.InTwoHours));
        Assert.True(day.IsPromiseAvailable(PickupPromise.BeforeClosing));
        Assert.True(day.IsPromiseAvailable(PickupPromise.Tomorrow));
    }

    [Fact]
    public void TurnAwayNextCustomer_IsRecordedAndLowersReputation()
    {
        var (day, workshop) = CreateDay();
        var before = workshop.Reputation.Value;

        day.TurnAwayNextCustomer();

        Assert.Equal(1, day.Report.TurnedAway);
        Assert.Equal(before - Reputation.TurnedAwayPenalty, workshop.Reputation.Value);
    }

    // --- Quick fix ---

    [Fact]
    public void AcceptQuickFix_CustomerWaitsAndDeviceIsOnTheBench()
    {
        var (day, _) = CreateDay(quickFixChance: 1);

        day.AcceptQuickFix();

        Assert.NotNull(day.QuickFixJob);
        Assert.Contains(day.QuickFixJob!, day.BenchJobs);
        Assert.Empty(day.Queue);
    }

    [Fact]
    public void QuickFix_CanOnlyBeGivenUpUntilItIsFixed()
    {
        var (day, _) = CreateDay(quickFixChance: 1);
        Assert.False(day.CanCancelQuickFix);

        day.AcceptQuickFix();
        Assert.True(day.CanCancelQuickFix);

        day.OpenBench(day.QuickFixJob!).Clean(ComponentType.ChargingPort);
        Assert.False(day.CanCancelQuickFix);
        Assert.Throws<InvalidOperationException>(day.CancelQuickFix);
    }

    [Fact]
    public void QuickFix_CleanedAndCompleted_PaysAndRaisesReputation()
    {
        var (day, workshop) = CreateDay(quickFixChance: 1);
        day.AcceptQuickFix();
        var job = day.QuickFixJob!;
        day.OpenBench(job).Clean(ComponentType.ChargingPort);
        var balance = workshop.Wallet.Balance;
        var reputation = workshop.Reputation.Value;

        day.CompleteQuickFix();

        Assert.Equal(balance + job.Price, workshop.Wallet.Balance);
        Assert.Equal(reputation + Reputation.HappyCustomerBonus, workshop.Reputation.Value);
        Assert.Null(day.QuickFixJob);
    }

    [Fact]
    public void AfterClosing_DayIsNotOverWhileQuickFixCustomerWaits()
    {
        var (day, _) = CreateDay(quickFixChance: 1);
        day.AcceptQuickFix();

        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);

        // Somebody may have come in just before closing, and they would keep the day going too.
        while (day.CanTurnAwayNextCustomer)
            day.TurnAwayNextCustomer();

        Assert.True(day.IsClosed);
        Assert.False(day.IsOver);

        day.CancelQuickFix();

        Assert.True(day.IsOver);
    }

    // --- Pickup ---

    [Fact]
    public void DroppedOffCustomer_ReturnsAtPromisedTime()
    {
        var (day, _) = CreateDay();
        var droppedOff = day.AcceptDropOff(PickupPromise.InTwoHours);

        day.Advance(WorkDay.TwoHours);

        Assert.Contains(day.Queue, c => c.Pickup == droppedOff);
    }

    [Fact]
    public void HandBackPickup_WhenRepaired_PaysAndRemovesFromShelf()
    {
        var (day, workshop) = CreateDay();
        var droppedOff = day.AcceptDropOff(PickupPromise.InTwoHours);
        TestRepairs.RepairFully(day.OpenBench(droppedOff.Job));
        day.Advance(WorkDay.TwoHours);
        BringToFront(day, PickupFor(day, droppedOff));
        var balance = workshop.Wallet.Balance;

        day.HandBackPickup();

        Assert.Equal(balance + droppedOff.Job.Price, workshop.Wallet.Balance);
        Assert.Empty(workshop.RepairShelf);
    }

    [Fact]
    public void ExplainNotReady_FirstTime_ReschedulesToTomorrowAndLowersReputation()
    {
        var (day, workshop) = CreateDay();
        var droppedOff = day.AcceptDropOff(PickupPromise.InTwoHours);
        day.Advance(WorkDay.TwoHours);
        BringToFront(day, PickupFor(day, droppedOff));
        var reputation = workshop.Reputation.Value;

        day.ExplainNotReady();

        Assert.Equal(1, droppedOff.MissedPickups);
        Assert.Equal(day.DayNumber + 1, droppedOff.PickupDay);
        Assert.Contains(droppedOff, workshop.RepairShelf);
        Assert.Equal(reputation - Reputation.MissedPickupPenalty, workshop.Reputation.Value);
    }

    [Fact]
    public void ExplainNotReady_SecondTime_CustomerTakesDeviceAndLeavesAngry()
    {
        var (day, workshop) = CreateDay();
        var droppedOff = day.AcceptDropOff(PickupPromise.Tomorrow);

        var dayTwo = CreateDayFor(workshop, dayNumber: 2);
        dayTwo.Advance(WorkDay.TomorrowPickupTime - WorkDay.OpeningTime);
        BringToFront(dayTwo, PickupFor(dayTwo, droppedOff));
        dayTwo.ExplainNotReady();

        var dayThree = CreateDayFor(workshop, dayNumber: 3);
        dayThree.Advance(WorkDay.TomorrowPickupTime - WorkDay.OpeningTime);
        BringToFront(dayThree, PickupFor(dayThree, droppedOff));
        var reputation = workshop.Reputation.Value;

        dayThree.ExplainNotReady();

        Assert.DoesNotContain(droppedOff, workshop.RepairShelf);
        Assert.Equal(reputation - Reputation.AngryCustomerPenalty, workshop.Reputation.Value);
    }

    [Fact]
    public void RepairShelfJobs_SurviveToTheNextDay()
    {
        var (day, workshop) = CreateDay();
        var droppedOff = day.AcceptDropOff(PickupPromise.Tomorrow);

        var dayTwo = CreateDayFor(workshop, dayNumber: 2);

        Assert.Contains(droppedOff.Job, dayTwo.BenchJobs);
    }

    [Fact]
    public void OpenBench_ForJobNotInTheShop_Throws()
    {
        var (day, _) = CreateDay();
        var jobStillInQueue = day.Queue[0].Job;

        Assert.Throws<InvalidOperationException>(() => day.OpenBench(jobStillInQueue));
    }

    // --- Stock and orders ---

    [Fact]
    public void NewDay_DeliversPendingOrdersToStorage()
    {
        var workshop = CreateWorkshop(new Inventory());
        var pomeloScreen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);
        workshop.OrderParts(pomeloScreen, 3);

        var (day, _) = CreateDay(workshop: workshop);

        Assert.Single(workshop.Storage);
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
    }
}
