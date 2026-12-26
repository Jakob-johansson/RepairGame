using RepairGame.Core.Accessories;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Repairs;

public class WatchTests
{
    private static readonly DeviceModel Watch = DeviceCatalog.QelvoDot;

    private readonly Workshop _workshop = new(new Wallet(20000), PriceList.Default(), new Reputation(80));

    private HandsOnRepair Open(ComponentType fault, FaultType type = FaultType.Broken, int seed = 1)
    {
        foreach (var part in Watch.Components)
            _workshop.Inventory.Add(PartKey.For(Watch, part), 3);
        return new HandsOnRepair(new RepairJob("Ines", "", Device.CreateWithFault(Watch, fault, type), 400), _workshop, new Random(seed));
    }

    private static void NewSeal(HandsOnRepair repair)
    {
        Assert.Equal(RepairOutcome.Done, repair.LiftSeal().Outcome);
        Assert.Equal(RepairOutcome.Done, repair.LaySeal().Outcome);
        Assert.Equal(RepairOutcome.Done, repair.PressSeal().Outcome);
    }

    private static void CloseUp(HandsOnRepair repair)
    {
        Assert.Equal(RepairOutcome.Done, repair.PutCoverOn().Outcome);
        Assert.Equal(RepairOutcome.Done, repair.Close().Outcome);
    }

    [Theory]
    [InlineData(ComponentType.Battery)]
    [InlineData(ComponentType.Screen)]
    [InlineData(ComponentType.Crown)]
    [InlineData(ComponentType.Sensor)]
    public void EveryPart_CanBeSwapped_AndTheWaterHasTheLastWord(ComponentType fault)
    {
        var repair = Open(fault);
        Assert.Equal(RepairOutcome.Done, repair.RemoveCover().Outcome);
        repair.TakeOut(ComponentType.Battery);
        repair.TakeOut(fault);
        Assert.Equal(RepairOutcome.Done, repair.Fit(fault).Outcome);
        if (fault != ComponentType.Battery)
            Assert.Equal(RepairOutcome.Done, repair.PutBack(ComponentType.Battery).Outcome);
        NewSeal(repair);
        CloseUp(repair);

        Assert.False(repair.Job.IsDone); // nobody knows yet if it's tight
        Assert.Contains("works", repair.Dip().Message);
        Assert.True(repair.Job.IsDone);
        Assert.True(repair.Job.IsCleanJob);
    }

    [Fact]
    public void AWatchThatLeaks_OnlyNeedsASeal_AndTheMeterFindsNothing()
    {
        var repair = Open(ComponentType.Sensor, FaultType.Leaking);
        _workshop.Upgrades.Add(UpgradeType.SmartMeter);
        Assert.False(repair.Job.IsQuickFix);
        Assert.True(repair.Job.IsTricky);
        Assert.Equal(CustomerWish.Water, CustomerWishes.Of(repair.Job));
        Assert.Contains("Bubbles", repair.Dip().Message);

        repair.RemoveCover();
        Assert.All(Watch.Components, type => Assert.Contains("fine", repair.Measure(type).Message));
        NewSeal(repair);
        CloseUp(repair);
        Assert.Contains("works", repair.Dip().Message);
        Assert.Equal(3, _workshop.Inventory.GetCount(PartKey.For(Watch, ComponentType.Crown)));
    }

    [Fact]
    public void TheSeal_HasToBeNew_AndPressedDown()
    {
        var repair = Open(ComponentType.Battery);
        repair.RemoveCover();
        repair.TakeOut(ComponentType.Battery);
        repair.Fit(ComponentType.Battery);
        Assert.Contains("old seal", repair.PutCoverOn().Message);
        Assert.Contains("old seal", repair.LaySeal().Message);
        repair.LiftSeal();
        Assert.Contains("bucket", repair.PutCoverOn().Message);
        repair.LaySeal();
        CloseUp(repair); // forgot to press it down
        Assert.Contains("Bubbles", repair.Dip().Message);
        Assert.False(repair.Job.IsDone);

        // Once it has been open again, that seal is used up too.
        repair.RemoveCover();
        NewSeal(repair);
        CloseUp(repair);
        repair.Dip();
        Assert.True(repair.Job.IsDone);
    }

    [Fact]
    public void AnOpenWatch_IsNeverDipped() =>
        Assert.Equal(RepairOutcome.NotPossible, Opened(ComponentType.Crown).Dip().Outcome);

    private HandsOnRepair Opened(ComponentType fault, int seed = 1)
    {
        var repair = Open(fault, seed: seed);
        repair.RemoveCover();
        return repair;
    }

    [Fact]
    public void TheBatteryLiesOnTopOfTheScreen()
    {
        var repair = Opened(ComponentType.Screen);
        Assert.Contains("on top of it", repair.TakeOut(ComponentType.Screen).Message);
        repair.TakeOut(ComponentType.Battery);
        repair.TakeOut(ComponentType.Screen);
        Assert.Contains("below the battery", repair.PutBack(ComponentType.Battery).Message);
        Assert.Contains("below the battery", repair.Fit(ComponentType.Battery).Message);
    }

    [Fact]
    public void ACarelessHand_FriesTheSensor()
    {
        var results = Enumerable.Range(0, 60).Select(seed => Opened(ComponentType.Crown, seed)).Select(r => (Repair: r, Result: r.TakeOut(ComponentType.Crown))).ToList();
        var fried = results.Where(r => r.Result.Outcome == RepairOutcome.Damaged).ToList();
        Assert.InRange(fried.Count, 5, 30);
        Assert.All(fried, r => Assert.True(r.Repair.Job.Device.GetComponent(ComponentType.Sensor).IsBroken));

        // The back itself lies beside the watch, so it can always be lifted away.
        Assert.All(Enumerable.Range(0, 60), seed => Assert.Equal(RepairOutcome.Done, Opened(ComponentType.Sensor, seed).TakeOut(ComponentType.Sensor).Outcome));
    }

    [Fact]
    public void ACrownWithFlourInIt_IsBrushedAtTheCounter()
    {
        var repair = Open(ComponentType.Crown, FaultType.Dirty);
        Assert.True(repair.Job.IsQuickFix);
        repair.Clean(ComponentType.Crown);
        Assert.True(repair.Job.IsDone);
    }

    [Fact]
    public void TheKit_BringsTheFirstWatches_WithTheirParts()
    {
        Assert.DoesNotContain(RepairServices.OfferedModels(_workshop), m => m.IsWatch);
        _workshop.Today = 10;
        _workshop.BuyUpgrade(UpgradeType.WatchKit);
        Assert.Equal([DeviceCatalog.QelvoDot, DeviceCatalog.PomeloWink], RepairServices.OfferedModels(_workshop).Where(m => m.IsWatch));
        Assert.True(_workshop.Inventory.Has(PartKey.For(Watch, ComponentType.Battery)));
        Assert.True(_workshop.Inventory.Has(PartKey.For(Watch, ComponentType.Crown)));
        Assert.True(RepairServices.IsOffered(ComponentType.Sensor, 10, _workshop));
    }

    [Fact]
    public void Customers_ComeWithEveryKindOfWatchTrouble_AndTheirHintsFit()
    {
        var generator = new RepairJobGenerator(new Random(3), PriceList.Default()) { VagueChance = 0.4, AppHelpChance = 0.5, GuessChance = 0.5 };
        var jobs = Enumerable.Range(0, 600).Select(_ => generator.Generate(offeredModels: [Watch], canNeedAppHelp: true)).ToList();

        Assert.All(jobs, j => Assert.Null(j.AppHelp));
        Assert.Equal(Watch.Components.Order(), jobs.Select(j => j.FirstFault!.Value).Distinct().Order());
        Assert.Contains(jobs, j => j.Device.Components.Any(c => c.Need == FaultType.Leaking));
        Assert.Contains(jobs, j => j.Device.GetComponent(ComponentType.Crown).IsDirty);
        Assert.All(jobs, j => Assert.True(AccessoryCatalog.Fits(Upsell.BestFor(j), Watch)));
    }

    [Fact]
    public void AWatchThatWaitsForItsBath_IsSaved()
    {
        var repair = Open(ComponentType.Crown);
        repair.RemoveCover();
        repair.TakeOut(ComponentType.Battery);
        repair.TakeOut(ComponentType.Crown);
        repair.Fit(ComponentType.Crown);
        repair.PutBack(ComponentType.Battery);
        NewSeal(repair);
        CloseUp(repair);

        _workshop.DropOff(repair.Job, 2, 600);
        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 1, 0, []));
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());
        var job = loaded.RepairShelf.Single().Job;

        Assert.False(job.IsDone);
        new HandsOnRepair(job, loaded, new Random(1)).Dip();
        Assert.True(job.IsDone);
    }
}
