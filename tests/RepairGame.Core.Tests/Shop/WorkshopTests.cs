using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Shop;

public class WorkshopTests
{
    private static RepairJob CreateJobWithBrokenBattery() => new(
        "Kevin",
        "It dies after an hour.",
        new Device(DeviceCatalog.PomeloX, new[]
        {
            new Component(ComponentType.Battery, isBroken: true),
            new Component(ComponentType.Screen)
        }),
        price: 399);

    private static Workshop CreateWorkshop(int balance) =>
        new(new Wallet(balance), PriceList.Default());

    [Fact]
    public void ReplaceComponent_ChargesPartCost()
    {
        var workshop = CreateWorkshop(1000);
        var job = CreateJobWithBrokenBattery();

        workshop.ReplaceComponent(job, ComponentType.Battery);

        Assert.Equal(1000 - 150, workshop.Wallet.Balance);
        Assert.True(job.Device.IsWorking);
    }

    [Fact]
    public void ReplaceComponent_WithoutEnoughMoney_ThrowsAndDoesNotRepair()
    {
        var workshop = CreateWorkshop(100);
        var job = CreateJobWithBrokenBattery();

        Assert.Throws<InvalidOperationException>(
            () => workshop.ReplaceComponent(job, ComponentType.Battery));
        Assert.False(job.Device.IsWorking);
        Assert.Equal(100, workshop.Wallet.Balance);
    }

    [Fact]
    public void ReplacingWorkingComponent_StillCostsMoney()
    {
        var workshop = CreateWorkshop(1000);
        var job = CreateJobWithBrokenBattery();

        workshop.ReplaceComponent(job, ComponentType.Screen);

        Assert.Equal(1000 - 400, workshop.Wallet.Balance);
        Assert.False(job.Device.IsWorking);
    }

    [Fact]
    public void CompleteJob_PaysJobPrice()
    {
        var workshop = CreateWorkshop(1000);
        var job = CreateJobWithBrokenBattery();
        workshop.ReplaceComponent(job, ComponentType.Battery);

        workshop.CompleteJob(job);

        Assert.Equal(1000 - 150 + 399, workshop.Wallet.Balance);
    }

    [Fact]
    public void CompleteJob_Twice_Throws()
    {
        var workshop = CreateWorkshop(1000);
        var job = CreateJobWithBrokenBattery();
        workshop.ReplaceComponent(job, ComponentType.Battery);
        workshop.CompleteJob(job);

        Assert.Throws<InvalidOperationException>(() => workshop.CompleteJob(job));
    }

    [Fact]
    public void ReplacingSameComponentTwice_ThrowsAndOnlyChargesOnce()
    {
        var workshop = CreateWorkshop(1000);
        var job = CreateJobWithBrokenBattery();
        workshop.ReplaceComponent(job, ComponentType.Battery);

        Assert.Throws<InvalidOperationException>(
            () => workshop.ReplaceComponent(job, ComponentType.Battery));
        Assert.Equal(1000 - 150, workshop.Wallet.Balance);
    }

    [Fact]
    public void CanReplace_AfterReplacing_ReturnsFalse()
    {
        var workshop = CreateWorkshop(1000);
        var job = CreateJobWithBrokenBattery();

        workshop.ReplaceComponent(job, ComponentType.Battery);

        Assert.False(workshop.CanReplace(job, ComponentType.Battery));
    }
}
