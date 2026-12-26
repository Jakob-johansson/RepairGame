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

public class ConsoleTests
{
    private static readonly DeviceModel Handheld = DeviceCatalog.QelvoPip;
    private static readonly DeviceModel TvConsole = DeviceCatalog.PomeloHearth;

    private readonly Workshop _workshop = new(new Wallet(20000), PriceList.Default(), new Reputation(80));

    private HandsOnRepair Open(DeviceModel model, ComponentType fault, FaultType type = FaultType.Broken)
    {
        foreach (var part in model.Components)
            _workshop.Inventory.Add(PartKey.For(model, part), 3);
        return new HandsOnRepair(new RepairJob("Hugo", "", Device.CreateWithFault(model, fault, type), 400), _workshop, new Random(1));
    }

    private static void PastePea(HandsOnRepair repair)
    {
        Assert.Equal(RepairOutcome.Done, repair.WipePaste().Outcome);
        Assert.Equal(RepairOutcome.Done, repair.SpreadPaste(0.6).Outcome);
    }

    private static RepairResult CloseUp(HandsOnRepair repair)
    {
        Assert.Equal(RepairOutcome.Done, repair.PutCoverOn().Outcome);
        return repair.Close();
    }

    [Theory]
    [InlineData(ComponentType.Battery)]
    [InlineData(ComponentType.Screen)]
    [InlineData(ComponentType.Motherboard)]
    [InlineData(ComponentType.CartridgeSlot)]
    [InlineData(ComponentType.Stick)]
    public void EveryPartOfAHandheld_CanBeSwapped(ComponentType fault)
    {
        var repair = Open(Handheld, fault);
        repair.RemoveCover();
        repair.TakeOut(ComponentType.Battery);
        repair.TakeOut(fault);
        Assert.Equal(RepairOutcome.Done, repair.Fit(fault).Outcome);
        if (fault != ComponentType.Battery)
            repair.PutBack(ComponentType.Battery);
        CloseUp(repair);

        // Only a new stick has something left to do.
        Assert.Equal(fault != ComponentType.Stick, repair.Job.Device.IsWorking);
        if (fault == ComponentType.Stick)
            Assert.Contains("works", repair.CentreStick().Message);
        Assert.True(repair.Job.IsDone);
        Assert.True(repair.Job.IsCleanJob);
    }

    [Theory]
    [InlineData(ComponentType.PowerSupply)]
    [InlineData(ComponentType.Fan)]
    [InlineData(ComponentType.Motherboard)]
    [InlineData(ComponentType.DiscDrive)]
    public void EveryPartOfATvConsole_CanBeSwapped(ComponentType fault)
    {
        var repair = Open(TvConsole, fault);
        repair.RemoveCover();
        repair.TakeOut(ComponentType.PowerSupply);
        var needsPaste = fault is ComponentType.Fan or ComponentType.Motherboard;
        if (fault == ComponentType.Motherboard)
        {
            Assert.Contains("fan", repair.TakeOut(fault).Message);
            repair.TakeOut(ComponentType.Fan);
        }

        repair.TakeOut(fault);
        if (fault == ComponentType.Fan)
            PastePea(repair);
        Assert.Equal(RepairOutcome.Done, repair.Fit(fault).Outcome);
        if (fault == ComponentType.Motherboard)
        {
            Assert.Contains("paste", repair.PutBack(ComponentType.Fan).Message);
            Assert.Equal(RepairOutcome.Done, repair.SpreadPaste(0.6).Outcome); // nothing to wipe on a new board
            repair.PutBack(ComponentType.Fan);
        }

        if (fault != ComponentType.PowerSupply)
            repair.PutBack(ComponentType.PowerSupply);
        Assert.Contains("works", CloseUp(repair).Message);
        Assert.True(repair.Job.IsCleanJob, $"{needsPaste}");
    }

    [Fact]
    public void DryPaste_IsNotFoundByTheMeter_AndCostsNoPart()
    {
        var repair = Open(TvConsole, ComponentType.Fan, FaultType.DryPaste);
        _workshop.Upgrades.Add(UpgradeType.SmartMeter);
        Assert.False(repair.Job.IsQuickFix);
        Assert.True(repair.Job.IsTricky);
        repair.RemoveCover();
        Assert.All(TvConsole.Components, type => Assert.Contains("fine", repair.Measure(type).Message));
        Assert.Contains("below the fan", repair.WipePaste().Message);

        repair.TakeOut(ComponentType.PowerSupply);
        repair.TakeOut(ComponentType.Fan);
        Assert.Contains("Wipe", repair.SpreadPaste(0.6).Message);
        Assert.Contains("old paste", repair.PutBack(ComponentType.Fan).Message);
        repair.WipePaste();
        Assert.Contains("little", repair.SpreadPaste(0.2).Message);
        Assert.Contains("pancake", repair.SpreadPaste(1).Message);
        PastePea(repair);
        repair.PutBack(ComponentType.Fan);
        repair.PutBack(ComponentType.PowerSupply);
        CloseUp(repair);

        Assert.True(repair.Job.IsDone);
        Assert.Equal(0, _workshop.ScrapParts);
    }

    [Fact]
    public void ThePowerSupply_IsWhatMakesSparks()
    {
        var fried = Enumerable.Range(0, 100).Count(seed =>
        {
            var device = Device.CreateWorking(TvConsole);
            var repair = new HandsOnRepair(new RepairJob("Hugo", "", device, 1), _workshop, new Random(seed));
            repair.RemoveCover();
            repair.TakeOut(ComponentType.Fan);
            var board = device.GetComponent(ComponentType.Motherboard);
            Assert.Equal(board.IsBroken, board.IsTested); // sparks can't be missed, so the ticket says it too
            return board.IsBroken;
        });
        Assert.InRange(fried, 15, 45);
    }

    [Fact]
    public void AStickThatDrifts_OnlyNeedsItsMiddle_ButAWornOneNeedsMore()
    {
        var drifting = Open(Handheld, ComponentType.Stick, FaultType.OffCentre);
        Assert.True(drifting.Job.IsQuickFix);
        Assert.False(drifting.Job.IsDone);
        drifting.CentreStick();
        Assert.True(drifting.Job.IsDone);
        Assert.Equal(RepairOutcome.NotPossible, drifting.CentreStick().Outcome);

        Assert.Contains("worn", Open(Handheld, ComponentType.Stick).CentreStick().Message);
    }

    [Fact]
    public void AStuckDisc_ComesOutOfAClosedConsole()
    {
        var repair = Open(TvConsole, ComponentType.DiscDrive, FaultType.StuckDisc);
        Assert.True(repair.Job.IsQuickFix);
        repair.RemoveCover();
        Assert.Equal(RepairOutcome.NotPossible, repair.PullOutDisc().Outcome);
        repair.TakeOut(ComponentType.PowerSupply);
        repair.TakeOut(ComponentType.DiscDrive);
        Assert.Contains("disc", repair.Fit(ComponentType.DiscDrive).Message);
        repair.PutBack(ComponentType.DiscDrive);
        repair.PutBack(ComponentType.PowerSupply);
        CloseUp(repair);

        Assert.Contains("Out it comes", repair.PullOutDisc().Message);
        Assert.True(repair.Job.IsDone);
    }

    [Theory]
    [InlineData(ComponentType.Stick, FaultType.OffCentre)]
    [InlineData(ComponentType.Fan, FaultType.DryPaste)]
    [InlineData(ComponentType.DiscDrive, FaultType.StuckDisc)]
    public void WhatADeviceNeeds_IsSaved(ComponentType part, FaultType need)
    {
        var model = Handheld.Components.Contains(part) ? Handheld : TvConsole;
        var restored = SaveGameMapper.FromSaved(SaveGameMapper.ToSaved(Device.CreateWithFault(model, part, need)));

        Assert.Equal(need, restored.GetComponent(part).Need);
        Assert.False(restored.IsWorking);
    }

    [Fact]
    public void TheUpgrade_BringsTwoConsolesAtOnce_AlsoToOldSaves()
    {
        _workshop.BuyUpgrade(UpgradeType.ConsoleCorner);

        var models = RepairServices.OfferedModels(_workshop);
        Assert.Contains(Handheld, models);
        Assert.Contains(TvConsole, models);
        Assert.DoesNotContain(DeviceCatalog.LumoDash, models);
        Assert.DoesNotContain(models, m => m.Category == DeviceCategory.Laptop);
        Assert.True(_workshop.Inventory.Has(PartKey.For(Handheld, ComponentType.Stick)));
        Assert.True(_workshop.Inventory.Has(PartKey.For(TvConsole, ComponentType.PowerSupply)));

        var day = new WorkDay(22, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1));
        for (var i = 23; day.NewModel != DeviceCatalog.LumoDash && i < 40; i++)
            day = new WorkDay(i, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1));
        Assert.Contains(DeviceCatalog.LumoDash, RepairServices.OfferedModels(_workshop));
    }

    [Fact]
    public void Customers_BringEverythingThatCanHappen()
    {
        var generator = new RepairJobGenerator(new Random(3), PriceList.Default()) { VagueChance = 0.3, GuessChance = 0.5, SeasonalChance = 0.2, MoistureChance = 0.1 };
        var consoles = DeviceCatalog.All.Where(m => m.Category == DeviceCategory.Console).ToList();
        var jobs = Enumerable.Range(0, 800)
            .Select(i => generator.Generate(offeredModels: consoles, twoFaultsChance: 0.1, canNeedAppHelp: true, dayNumber: i % 56 + 1)).ToList();

        Assert.All(jobs, j => Assert.False(j.IsDone));
        Assert.All(jobs, j => Assert.True(AccessoryCatalog.Fits(Upsell.BestFor(j), j.Device.Model)));
        foreach (var need in new[] { FaultType.OffCentre, FaultType.DryPaste, FaultType.StuckDisc })
            Assert.Contains(jobs, j => j.Device.Components.Any(c => c.Need == need));
        Assert.Contains(jobs, j => CustomerWishes.Of(j) == CustomerWish.Game);
        Assert.Contains(jobs, j => j.IsQuickFix && j.FirstFault == ComponentType.CartridgeSlot);
    }
}
