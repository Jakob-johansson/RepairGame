using RepairGame.Core.Accessories;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Saving;

/// <summary>Quitting in the middle of a day and coming back must not change anything.</summary>
public class SavedDayTests
{
    private readonly Workshop _workshop = new(new Wallet(50_000), PriceList.Default(), new Reputation(60));

    private static WorkDay StartDay(Workshop workshop, int dayNumber, int seed)
    {
        var random = new Random(seed);
        return new WorkDay(dayNumber, workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private static string ToJson(Workshop workshop, WorkDay day) => SaveGameSerializer.ToJson(
        SaveGameMapper.Capture(workshop, day.DayNumber - 1, 0) with { Day = day.Capture() });

    private static (Workshop Workshop, WorkDay Day) Load(string json, int seed = 1)
    {
        var save = SaveGameSerializer.FromJson(json);
        var workshop = SaveGameMapper.RestoreWorkshop(save, PriceList.Default());
        var random = new Random(seed);
        var generator = new RepairJobGenerator(random, PriceList.Default());
        return (workshop, new WorkDay(save.Day!, save.CompletedDays + 1, workshop, generator, random));
    }

    private (Workshop Workshop, WorkDay Day) SaveAndLoad(WorkDay day) => Load(ToJson(_workshop, day));

    private static RepairJob CreateJob(ComponentType type, FaultType fault = FaultType.Broken) =>
        new("Lisa", "It's broken.", Device.CreateWithFault(DeviceCatalog.Qelvo3, type, fault), 500);

    [Fact]
    public void AnyMomentOfAnyDay_IsTheSameAfterLoading()
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var workshop = new Workshop(new Wallet(50_000), PriceList.Default(), new Reputation(60));
            workshop.Upgrades.Add(UpgradeType.BookingPage);
            for (var i = 0; i < 2; i++)
            {
                var phone = workshop.AddOwnPhone(new Device(DeviceCatalog.Qelvo3, DeviceCatalog.Qelvo3.Components.Select(c => new Component(c))), "Fine", 100);
                phone.IsInWindow = true;
            }

            var choices = new Random(seed);
            var day = StartDay(workshop, 8 + seed % 14, seed);
            day.OpenShop();

            while (!day.IsOver)
            {
                day.Advance(choices.Next(1, 40));
                PlayRandomly(day, choices);

                var before = ToJson(workshop, day);
                var (loadedWorkshop, loadedDay) = Load(before);
                Assert.Equal(before, ToJson(loadedWorkshop, loadedDay));

                // Continue from the loaded game, so mistakes add up and get noticed.
                (workshop, day) = (loadedWorkshop, loadedDay);
            }

            _ = (day.SuneOffers, day.FleaMarketOffers, day.Quiz);
            if (day.Quiz is not null)
                day.AnswerQuiz(1);

            var evening = ToJson(workshop, day);
            var (eveningWorkshop, loadedEvening) = Load(evening);
            Assert.Equal(evening, ToJson(eveningWorkshop, loadedEvening));
        }
    }

    private static void PlayRandomly(WorkDay day, Random choices)
    {
        if (day.CanCompleteQuickFix)
            day.CompleteQuickFix();
        else if (day.QuickFixJob is { } job)
            day.OpenBench(job).Use(Tool.Brush, job.FirstFault!.Value);

        if (day.IsHaggling && choices.Next(2) == 0)
            day.MatchRivalPrice();
        if (day.CanAcceptQuickFix)
            day.AcceptQuickFix();
        else if (day.CanAcceptDropOff(PickupPromise.InTwoHours) && choices.Next(2) == 0)
            day.AcceptDropOff(PickupPromise.InTwoHours);
        else if (day.CanSuggest(Accessory.Case) && choices.Next(2) == 0)
            day.Suggest(Accessory.Case);
        else if (day.CanExplainNotReady)
            day.ExplainNotReady();
    }

    [Fact]
    public void Morning_IsNotDeliveredOrPaidTwice()
    {
        _workshop.OrderParts(new(DeviceCatalog.Qelvo3.Id, ComponentType.Battery), 2);
        var day = StartDay(_workshop, 2, 1);

        var (workshop, loaded) = SaveAndLoad(day);

        Assert.False(loaded.HasOpened);
        Assert.Single(workshop.Storage);
        Assert.Single(loaded.DeliveredThisMorning);
        Assert.Equal(_workshop.Wallet.Balance, workshop.Wallet.Balance);
    }

    [Fact]
    public void QuickFixThatIsDone_CanStillBeHandedBack()
    {
        var day = StartDay(_workshop, 2, 1);
        day.OpenShop(CreateJob(ComponentType.ChargingPort, FaultType.Dirty));
        day.AcceptQuickFix();
        day.OpenBench(day.QuickFixJob!).Use(Tool.Brush, ComponentType.ChargingPort);

        var (workshop, loaded) = SaveAndLoad(day);

        Assert.True(loaded.QuickFixJob!.IsQuickFix);
        Assert.Equal(Accessory.Cable, Upsell.BestFor(loaded.QuickFixJob, false));
        loaded.CompleteQuickFix();
        Assert.Equal(_workshop.Wallet.Balance + 500, workshop.Wallet.Balance);
    }

    [Fact]
    public void HalfOpenedPhone_StaysHalfOpened()
    {
        var day = StartDay(_workshop, 2, 1);
        day.OpenShop(CreateJob(ComponentType.Battery));
        var job = day.AcceptDropOff(PickupPromise.Tomorrow).Job;
        var bench = day.OpenBench(job);
        bench.Use(Tool.HeatGun, null);
        bench.Use(Tool.PryTool, null);
        Assert.True(job.Device.Assembly.IsOpen);

        var loaded = SaveAndLoad(day).Day;

        Assert.True(loaded.BenchJobs.Single().Device.Assembly.IsOpen);
    }

    [Fact]
    public void PickupInTheQueue_IsTheSameJobAsOnTheShelf()
    {
        var day = StartDay(_workshop, 2, 1);
        day.OpenShop(CreateJob(ComponentType.Battery));
        day.AcceptDropOff(PickupPromise.InTwoHours).Job.Device.ReplaceComponent(ComponentType.Battery);
        while (day.Queue.All(c => !c.IsPickup))
            day.Advance(1);
        while (day.CanTurnAwayNextCustomer)
            day.TurnAwayNextCustomer();

        var (workshop, loaded) = SaveAndLoad(day);

        Assert.Same(workshop.RepairShelf[0], loaded.NextCustomer!.Pickup);
        loaded.HandBackPickup();
        Assert.Empty(workshop.RepairShelf);
        Assert.Equal(1, loaded.Report.CompletedJobs);
    }

    [Fact]
    public void LastTalkedTo_IsRememberedByPlaceInTheQueue()
    {
        var day = StartDay(_workshop, 2, 1);
        day.OpenShop(CreateJob(ComponentType.Battery));

        Assert.Equal(0, day.Capture(day.NextCustomer).LastTalkedTo);
        Assert.Null(day.Capture().LastTalkedTo);

        // Somebody who has left the queue can't be talked to again anyway.
        var gone = day.NextCustomer;
        day.TurnAwayNextCustomer();
        Assert.Null(day.Capture(gone).LastTalkedTo);
    }

    [Fact]
    public void SaveMadeWhileSleeping_HasNoDay()
    {
        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 3, 0));

        Assert.Null(SaveGameSerializer.FromJson(json).Day);
    }

    [Fact]
    public void CatThatWasPettedToday_IsStillDone()
    {
        _workshop.Balder.Pet(5);

        var loaded = SaveAndLoad(StartDay(_workshop, 5, 1)).Workshop;
        Assert.False(loaded.Balder.CanPet(5));
        Assert.True(loaded.Golfen.CanPet(5));
    }
}
