using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Shop;

public class WorkshopTests
{
    private static readonly PartKey PomeloBattery = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Battery);
    private static readonly PartKey PomeloScreen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);

    private static RepairJob CreateJobWithBrokenBattery() => new(
        "Kevin",
        "It dies after an hour.",
        new Device(DeviceCatalog.PomeloX, new[]
        {
            new Component(ComponentType.Battery, isBroken: true),
            new Component(ComponentType.Screen)
        }),
        price: 399);

    private static Workshop CreateWorkshop(int batteries = 2, int screens = 2)
    {
        var inventory = new Inventory();
        if (batteries > 0) inventory.Add(PomeloBattery, batteries);
        if (screens > 0) inventory.Add(PomeloScreen, screens);

        return new Workshop(new Wallet(1000), PriceList.Default(), inventory: inventory);
    }

    [Fact]
    public void AnOrder_IsOnItsWay_ThenInABox_ThenOnTheShelf()
    {
        var workshop = CreateWorkshop(batteries: 0);
        workshop.OrderParts(PomeloBattery, 2);
        Assert.Equal((2, 0), (workshop.GetOrdered(PomeloBattery), workshop.GetInBoxes(PomeloBattery)));

        workshop.DeliverPendingOrders();
        Assert.Equal((0, 2), (workshop.GetOrdered(PomeloBattery), workshop.GetInBoxes(PomeloBattery)));

        workshop.UnpackAll();
        Assert.Equal((0, 0), (workshop.GetOrdered(PomeloBattery), workshop.GetInBoxes(PomeloBattery)));
        Assert.Equal(2, workshop.Inventory.GetCount(PomeloBattery));
    }

    [Fact]
    public void ReplaceComponent_UsesPartFromStock()
    {
        var workshop = CreateWorkshop(batteries: 2);
        var job = CreateJobWithBrokenBattery();

        workshop.Fetch(PomeloBattery);
        workshop.ReplaceComponent(job, ComponentType.Battery);

        Assert.Equal(1, workshop.Inventory.GetCount(PomeloBattery));
        Assert.True(job.Device.IsWorking);
        Assert.Equal(1000, workshop.Wallet.Balance);
    }

    [Fact]
    public void ReplaceComponent_WithoutStock_ThrowsAndDoesNotRepair()
    {
        var workshop = CreateWorkshop(batteries: 0);
        var job = CreateJobWithBrokenBattery();

        Assert.Throws<InvalidOperationException>(
            () => workshop.ReplaceComponent(job, ComponentType.Battery));
        Assert.False(job.Device.IsWorking);
    }

    [Fact]
    public void ReplacingWorkingComponent_StillUsesAPart()
    {
        var workshop = CreateWorkshop(screens: 2);
        var job = CreateJobWithBrokenBattery();

        workshop.Fetch(PomeloScreen);
        workshop.ReplaceComponent(job, ComponentType.Screen);

        Assert.Equal(1, workshop.Inventory.GetCount(PomeloScreen));
        Assert.False(job.Device.IsWorking);
    }

    [Fact]
    public void ReplacingSameComponentTwice_ThrowsAndOnlyUsesOnePart()
    {
        var workshop = CreateWorkshop(batteries: 2);
        var job = CreateJobWithBrokenBattery();
        workshop.Fetch(PomeloBattery);
        workshop.ReplaceComponent(job, ComponentType.Battery);

        Assert.Throws<InvalidOperationException>(
            () => workshop.ReplaceComponent(job, ComponentType.Battery));
        Assert.Equal(1, workshop.Inventory.GetCount(PomeloBattery));
    }

    [Fact]
    public void CanReplace_AfterReplacing_ReturnsFalse()
    {
        var workshop = CreateWorkshop();
        var job = CreateJobWithBrokenBattery();

        workshop.Fetch(PomeloBattery);
        workshop.ReplaceComponent(job, ComponentType.Battery);

        Assert.False(workshop.CanReplace(job, ComponentType.Battery));
    }

    [Fact]
    public void CanReplace_WhenOutOfStock_ReturnsFalse()
    {
        var workshop = CreateWorkshop(batteries: 0);
        var job = CreateJobWithBrokenBattery();

        Assert.False(workshop.CanReplace(job, ComponentType.Battery));
        Assert.False(workshop.CanFetch(PomeloBattery));
    }

    [Fact]
    public void Tray_HasRoomForThreeParts_AndTheyCanBePutBack()
    {
        var workshop = CreateWorkshop(batteries: 5);
        for (var i = 0; i < Workshop.TraySize; i++)
            workshop.Fetch(PomeloBattery);

        Assert.False(workshop.CanFetch(PomeloBattery));
        Assert.Throws<InvalidOperationException>(() => workshop.Fetch(PomeloBattery));

        workshop.PutBack(PomeloBattery);
        Assert.Equal(3, workshop.Inventory.GetCount(PomeloBattery));
        Assert.Throws<InvalidOperationException>(() => workshop.PutBack(PomeloScreen));
    }

    [Fact]
    public void CompleteJob_PaysJobPrice()
    {
        var workshop = CreateWorkshop();
        var job = CreateJobWithBrokenBattery();
        workshop.Fetch(PomeloBattery);
        workshop.ReplaceComponent(job, ComponentType.Battery);

        workshop.CompleteJob(job);

        Assert.Equal(1000 + 399, workshop.Wallet.Balance);
    }

    [Fact]
    public void CompleteJob_Twice_Throws()
    {
        var workshop = CreateWorkshop();
        var job = CreateJobWithBrokenBattery();
        workshop.Fetch(PomeloBattery);
        workshop.ReplaceComponent(job, ComponentType.Battery);
        workshop.CompleteJob(job);

        Assert.Throws<InvalidOperationException>(() => workshop.CompleteJob(job));
    }
}
