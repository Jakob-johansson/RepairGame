using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Repairs;

public class UsedPartTests
{
    private static readonly PartKey Battery = PartKey.For(DeviceCatalog.Qelvo3, ComponentType.Battery);
    private readonly Workshop _workshop = new(new Wallet(20000), PriceList.Default(), new Reputation(40));

    // Decides if the used part works. The battery is always taken out first, so nothing else is rolled.
    private sealed class FixedRandom(double value) : Random
    {
        public override double NextDouble() => value;
    }

    private HandsOnRepair OpenUp(RepairJob job, double roll)
    {
        var repair = new HandsOnRepair(job, _workshop, new FixedRandom(roll));
        repair.Heat();
        repair.Open();
        repair.RemoveShield();
        Assert.Equal(RepairOutcome.Done, repair.TakeOut(ComponentType.Battery).Outcome);
        return repair;
    }

    private static RepairJob CreateJob() =>
        new("Lisa", "It dies after an hour.", Device.CreateWithFault(DeviceCatalog.Qelvo3, ComponentType.Battery), 400);

    [Fact]
    public void AUsedPartThatWorks_RepairsIt_ButTheCustomerNotices()
    {
        _workshop.Inventory.AddUsed(Battery);
        var job = CreateJob();
        var repair = OpenUp(job, 0.9);
        Assert.Equal(RepairOutcome.Done, repair.Fit(ComponentType.Battery, isUsed: true).Outcome);
        Assert.Equal(0, _workshop.Inventory.GetUsedCount(Battery));
        Assert.Equal(1, _workshop.Inventory.GetCount(Battery)); // the new one is still there
        Assert.True(job.HasUsedParts);
        Assert.Equal(0, job.Tip);

        repair.AttachShield();
        repair.Glue();
        repair.Close();
        Assert.True(job.IsDone);

        _workshop.DropOff(job, 10, WorkDay.OpeningTime);
        var day = new WorkDay(10, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1));
        day.OpenShop();
        day.Advance(1);
        while (day.CanTurnAwayNextCustomer)
            day.TurnAwayNextCustomer();
        var before = _workshop.Reputation.Value;
        day.HandBackPickup();
        Assert.Equal(before + Reputation.HappyCustomerBonus - 1, _workshop.Reputation.Value);
    }

    [Fact]
    public void ADeadOne_LooksTheSameUntilItIsMeasured_AndCanBeSwappedAgain()
    {
        _workshop.Inventory.AddUsed(Battery, 2);
        var job = CreateJob();
        var repair = OpenUp(job, 0.1);
        repair.Fit(ComponentType.Battery, isUsed: true);

        var battery = job.Device.GetComponent(ComponentType.Battery);
        Assert.True(battery is { IsUsed: true, IsBroken: true, IsTested: false, IsMeasured: false, IsReplaced: false });

        repair.TakeOut(ComponentType.Battery);
        Assert.Equal(RepairOutcome.Done, repair.Fit(ComponentType.Battery).Outcome);
        Assert.True(battery is { IsUsed: false, IsBroken: false, IsReplaced: true });
        Assert.Equal(1, _workshop.GetExperience(ComponentType.Battery)); // only the customer's own battery taught something
        Assert.Equal(0, job.WastedParts);
    }

    [Fact]
    public void Nilla_SellsThemForLess_AndHasOneOfEach()
    {
        var day = new WorkDay(8, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1));
        Assert.NotEmpty(day.UsedParts);
        Assert.DoesNotContain(day.UsedParts, p => p.Component == ComponentType.Motherboard);
        Assert.All(day.UsedParts, p => Assert.True(_workshop.GetUsedPrice(p) < _workshop.GetOrderCost(p, 1) / 2 + 5));

        var part = day.UsedParts[0];
        var cash = _workshop.Wallet.Balance;
        day.BuyUsed(part);
        Assert.Equal(cash - _workshop.GetUsedPrice(part), _workshop.Wallet.Balance);
        Assert.Equal(1, _workshop.Inventory.GetUsedCount(part));
        Assert.False(day.CanBuyUsed(part));
    }

    [Fact]
    public void OnSundays_AndBeforeTheRoadIsOpen_ThereIsNothing()
    {
        foreach (var number in new[] { MarketDistrict.OpensOnDay - 1, 7 })
            Assert.Empty(new WorkDay(number, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1)).UsedParts);
    }

    [Fact]
    public void UsedParts_InTheBoxAndInAPhone_AreSaved()
    {
        _workshop.Inventory.AddUsed(Battery, 2);
        var job = CreateJob();
        OpenUp(job, 0.1).Fit(ComponentType.Battery, isUsed: true);
        _workshop.DropOff(job, 12, 600);

        var loaded = SaveGameMapper.RestoreWorkshop(
            SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 1, 0, []))), PriceList.Default());
        Assert.Equal(1, loaded.Inventory.GetUsedCount(Battery));
        Assert.True(loaded.RepairShelf.Single().Job.Device.GetComponent(ComponentType.Battery) is { IsUsed: true, IsBroken: true });
    }
}
