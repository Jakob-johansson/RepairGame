using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Tests.Repairs;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Days;

public class PlanningTests
{
    private const int Today = 10;
    private static readonly PartKey Battery = PartKey.For(DeviceCatalog.Qelvo3, ComponentType.Battery);

    private readonly Workshop _workshop = new(new Wallet(5000), PriceList.Default(), new Reputation(50));

    private WorkDay CreateDay(int number = Today)
    {
        var random = new Random(1);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private static RepairJob CreateJob(ComponentType fault = ComponentType.Battery) =>
        new("Lisa", "It's broken.", Device.CreateWithFault(DeviceCatalog.Qelvo3, fault), 500);

    private WorkDay OpenWithJob()
    {
        var day = CreateDay();
        day.OpenShop(CreateJob());
        return day;
    }

    private static void Close(WorkDay day)
    {
        while (!day.IsOver)
            day.Advance(60);
    }

    // --- Later pickups ---

    [Theory]
    [InlineData(1, 500)]
    [InlineData(2, 500)]
    [InlineData(3, 475)]
    [InlineData(6, 400)]
    public void LaterPickup_IsPromisedForThatMorning_AndLongWaitsCostLess(int daysAhead, int price)
    {
        var day = OpenWithJob();

        var job = day.AcceptDropOffUntil(Today + daysAhead);

        Assert.Equal((Today + daysAhead, WorkDay.TomorrowPickupTime), (job.PickupDay, job.PickupMinute));
        Assert.Equal(price, job.Job.Price);
        Assert.Equal(1, day.Report.DroppedOff);
    }

    [Fact]
    public void MorningPickups_AreSpreadOut_AndStartOverWhenEveryTimeIsTaken()
    {
        var day = CreateDay();
        var times = Enumerable.Range(0, 8)
            .Select(_ => _workshop.DropOff(CreateJob(), Today + 1, day.GetMorningPickupTime(Today + 1)).PickupMinute)
            .ToList();

        Assert.Equal([600, 610, 620, 630, 640, 650, 660, 600], times);
        Assert.Equal(WorkDay.LastMorningPickupTime, times.Max());
        Assert.Equal(WorkDay.TomorrowPickupTime, day.GetMorningPickupTime(Today + 2));
    }

    [Fact]
    public void ADayOff_SpreadsOutThePickupsItMoves()
    {
        var day = CreateDay();
        for (var i = 0; i < 3; i++)
            _workshop.DropOff(CreateJob(), Today + 1, WorkDay.TomorrowPickupTime);

        day.TakeOff(Today + 1);

        Assert.All(_workshop.RepairShelf, d => Assert.Equal(Today + 2, d.PickupDay));
        Assert.Equal([600, 610, 620], _workshop.RepairShelf.Select(d => d.PickupMinute).Order());
    }

    [Fact]
    public void LaterPickup_HasALimit_AndSkipsDaysOff()
    {
        var day = OpenWithJob();
        day.TakeOff(Today + 1);

        Assert.False(day.CanAcceptDropOffUntil(Today));
        Assert.False(day.CanAcceptDropOffUntil(Today + 1));
        Assert.False(day.CanAcceptDropOffUntil(Today + 7));
        Assert.Equal(Today + 2, day.GetPickupTime(PickupPromise.Tomorrow).Day);
        Assert.Throws<InvalidOperationException>(() => day.AcceptDropOffUntil(Today + 1));
    }

    [Fact]
    public void LaterDays_IsNeverEmpty()
    {
        var day = OpenWithJob();
        for (var i = 1; i <= WorkDay.MaxDaysAhead; i++)
            day.TakeOff(Today + i);

        Assert.Equal([Today + 7], day.LaterDays);
        Assert.Equal(400, day.AcceptDropOffUntil(Today + 7).Job.Price);
    }

    // --- Days off ---

    [Fact]
    public void DayOff_KeepsTheShopClosed_AndHasADayAndAnEvening()
    {
        var day = CreateDay();
        day.TakeOff(Today);

        Assert.Throws<InvalidOperationException>(() => day.OpenShop());
        Assert.True(TownHours.IsMorning(day));
        Assert.False(TownHours.IsEvening(day));

        day.RestUntilEvening();

        Assert.True(day.IsOver);
        Assert.False(TownHours.IsMorning(day));
        Assert.True(TownHours.IsEvening(day));
        Assert.False(day.CanRest);
        Assert.False(day.CanCancelDayOff(Today));
    }

    [Fact]
    public void DayOff_MovesPromisesToTheNextOpenDay()
    {
        var pickup = _workshop.DropOff(CreateJob(), Today, 600);
        var overdue = _workshop.DropOff(CreateJob(), Today - 1, 600);
        var later = _workshop.DropOff(CreateJob(), Today + 3, 600);
        _workshop.Bookings.Add(new Booking(CreateJob(), Today, 700, isAccepted: true));
        var day = CreateDay();
        day.TakeOff(Today + 1);

        Assert.Equal(3, day.CountPromised(Today));
        day.TakeOff(Today);

        Assert.Equal((Today + 2, Today + 2, Today + 3), (pickup.PickupDay, overdue.PickupDay, later.PickupDay));
        Assert.Equal(Today + 2, _workshop.Bookings.Accepted.Single().Day);
        Assert.Equal(50 - 3 * Reputation.SentHomePenalty, _workshop.Reputation.Value);
        Assert.Equal(0, pickup.MissedPickups);
    }

    [Fact]
    public void DayOff_WithNothingPromised_CostsNothing()
    {
        CreateDay().TakeOff(Today + 4);

        Assert.Equal(50, _workshop.Reputation.Value);
        Assert.True(CreateDay(Today + 4).IsDayOff);
        Assert.False(CreateDay(Today + 5).IsDayOff);
        Assert.Empty(_workshop.DaysOff.All);
    }

    [Fact]
    public void DayOff_CanBeCancelled_ButNotStartedLate()
    {
        var day = CreateDay();
        day.TakeOff(Today);
        day.CancelDayOff(Today);
        day.OpenShop();

        Assert.False(day.CanTakeOff(Today));
        Assert.False(day.CanTakeOff(Today - 1));
        Assert.False(day.CanTakeOff(Today + 7));
        Assert.False(CreateDay(1).CanTakeOff(1));
    }

    [Fact]
    public void UnfinishedPickup_ComesBackOnAnOpenDay()
    {
        var pickup = _workshop.DropOff(CreateJob(), Today, WorkDay.OpeningTime);
        var day = CreateDay();
        day.TakeOff(Today + 1);
        day.OpenShop();

        day.ExplainNotReady();

        Assert.Equal(Today + 2, pickup.PickupDay);
    }

    [Fact]
    public void Bookings_AvoidDaysOff()
    {
        _workshop.Upgrades.Add(UpgradeType.BookingPage);
        foreach (var day in new[] { 11, 12, 14, 15 })
            _workshop.DaysOff.Add(day);

        CreateDay();

        Assert.All(_workshop.Bookings.Requests, b => Assert.Equal(13, b.Day));
        Assert.NotEmpty(_workshop.Bookings.Requests);
    }

    [Fact]
    public void Inga_IsInTownOnADayOff()
    {
        var seen = new HashSet<string> { IngaStory.FirstVisitDialogue };
        var day = CreateDay();
        Assert.False(IngaStory.IsInTown(day, _workshop, seen));

        day.TakeOff(Today);

        Assert.True(IngaStory.IsInTown(day, _workshop, seen));
    }

    // --- Working late ---

    [Fact]
    public void Evening_IsForRepairsToo()
    {
        var day = OpenWithJob();
        var job = day.AcceptDropOffUntil(Today + 1).Job;
        Close(day);

        TestRepairs.RepairFully(day.OpenBench(job));

        Assert.True(job.Device.IsWorking);
    }

    // --- Notes ---

    [Fact]
    public void MissingParts_AreOnlyTheOnesTheMeterHasFound()
    {
        _workshop.Upgrades.Add(UpgradeType.SmartMeter);
        _workshop.Inventory.Take(Battery);
        var first = CreateJob();
        var second = CreateJob();
        _workshop.DropOff(first, Today, 600);
        _workshop.DropOff(second, Today, 600);
        var day = CreateDay();
        Assert.Empty(day.PartsToNote);

        Test(day, first);
        Test(day, second);

        Assert.Equal(2, day.NoteMissingParts());
        Assert.Equal(2, _workshop.Notes.GetCount(Battery));

        // Pressing the button again changes nothing.
        Assert.Equal(0, day.NoteMissingParts());

        // Neither does it once they are on their way.
        day.OrderNotedParts();
        Assert.Equal(0, day.NoteMissingParts());
    }

    private static void Test(WorkDay day, RepairJob job)
    {
        TestRepairs.TakeApart(day.OpenBench(job)).Measure(ComponentType.Battery);
        Assert.True(job.Device.GetComponent(ComponentType.Battery).IsTested);
    }

    [Fact]
    public void Ordering_CrossesPartsOffTheList()
    {
        var port = PartKey.For(DeviceCatalog.PomeloX, ComponentType.ChargingPort);
        _workshop.Notes.AddPart(Battery, 3);
        _workshop.Notes.AddPart(port);
        var day = CreateDay();

        day.OrderParts(Battery, 1);
        Assert.Equal(2, _workshop.Notes.GetCount(Battery));

        var balance = _workshop.Wallet.Balance;
        var cost = day.NotedPartsCost;
        day.OrderNotedParts();

        Assert.Empty(_workshop.Notes.Parts);
        Assert.Equal(balance - cost, _workshop.Wallet.Balance);
        Assert.Equal(3, _workshop.PendingOrders.Count);
        Assert.False(day.CanOrderNotedParts);
    }

    [Fact]
    public void OrderingTheList_NeedsMoneyForAllOfIt()
    {
        _workshop.Notes.AddPart(Battery, 20);
        _workshop.Wallet.Spend(4990);
        var day = CreateDay();

        Assert.False(day.CanOrderNotedParts);
        Assert.Throws<InvalidOperationException>(day.OrderNotedParts);
        Assert.Empty(_workshop.PendingOrders);
    }

    [Fact]
    public void Nilla_BuysOldParts()
    {
        _workshop.ScrapParts = 3;
        var day = CreateDay();

        Assert.Equal(3 * PartsDealer.ScrapPrice, day.SellScrap());

        Assert.Equal(5045, _workshop.Wallet.Balance);
        Assert.Equal(45, day.Report.Earned);
        Assert.False(day.CanSellScrap);
    }

    [Fact]
    public void Texts_AreTrimmedAndLimited()
    {
        var notes = _workshop.Notes;
        Assert.False(notes.CanAddText("  "));

        notes.AddText("  " + new string('a', 60));
        Assert.Equal(ShopNotes.MaxTextLength, notes.Texts[0].Length);

        while (notes.CanAddText("x"))
            notes.AddText("x");
        Assert.Equal(ShopNotes.MaxTexts, notes.Texts.Count);
        Assert.Throws<InvalidOperationException>(() => notes.AddText("x"));
    }

    [Fact]
    public void Plans_AreSaved()
    {
        var day = CreateDay();
        day.TakeOff(Today);
        day.TakeOff(Today + 3);
        day.RestUntilEvening();
        _workshop.Notes.AddPart(Battery, 2);
        _workshop.Notes.AddText("Ask Nilla about screws");
        _workshop.ScrapParts = 4;

        var save = SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(
            SaveGameMapper.Capture(_workshop, Today - 1, 0) with { Day = day.Capture() }));
        var workshop = SaveGameMapper.RestoreWorkshop(save, PriceList.Default());
        var random = new Random(1);
        var loaded = new WorkDay(save.Day!, Today, workshop, new RepairJobGenerator(random, PriceList.Default()), random);

        Assert.True(loaded is { IsDayOff: true, IsOver: true, HasOpened: false });
        Assert.Equal([Today, Today + 3], workshop.DaysOff.All);
        Assert.Equal(2, workshop.Notes.GetCount(Battery));
        Assert.Equal(["Ask Nilla about screws"], workshop.Notes.Texts);
        Assert.Equal(4, workshop.ScrapParts);
    }

    [Theory]
    [InlineData(10, "Today")]
    [InlineData(11, "Tomorrow")]
    [InlineData(12, "Friday")]
    [InlineData(17, "Next Wednesday")]
    public void Days_AreDescribedInWords(int day, string expected) => Assert.Equal(expected, Calendar.Describe(day, 10));
}
