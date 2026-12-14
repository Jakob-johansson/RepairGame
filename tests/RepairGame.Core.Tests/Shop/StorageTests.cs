using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Shop;

public class StorageTests
{
    private static readonly PartKey PomeloScreen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);
    private static readonly PartKey PomeloBattery = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Battery);

    private static Workshop CreateWorkshopWithDeliveries()
    {
        var workshop = new Workshop(new Wallet(10_000), PriceList.Default(), inventory: new Inventory());
        workshop.OrderParts(PomeloScreen, 3);
        workshop.OrderParts(PomeloBattery, 2);
        workshop.DeliverPendingOrders();
        return workshop;
    }

    [Fact]
    public void UnpackBox_MovesPartsToShelfAndRemovesBox()
    {
        var workshop = CreateWorkshopWithDeliveries();
        var screenBox = workshop.Storage.Single(b => b.Part == PomeloScreen);

        workshop.UnpackBox(screenBox);

        Assert.Equal(3, workshop.Inventory.GetCount(PomeloScreen));
        Assert.Equal(0, workshop.Inventory.GetCount(PomeloBattery));
        Assert.Single(workshop.Storage);
    }

    [Fact]
    public void UnpackBox_NotInStorage_Throws()
    {
        var workshop = CreateWorkshopWithDeliveries();
        var unknownBox = new PartOrder(PomeloScreen, 99, 0);

        Assert.Throws<InvalidOperationException>(() => workshop.UnpackBox(unknownBox));
    }

    [Fact]
    public void UnpackAll_MovesEverythingAndEmptiesStorage()
    {
        var workshop = CreateWorkshopWithDeliveries();

        workshop.UnpackAll();

        Assert.Equal(3, workshop.Inventory.GetCount(PomeloScreen));
        Assert.Equal(2, workshop.Inventory.GetCount(PomeloBattery));
        Assert.Empty(workshop.Storage);
    }
}
