using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Shop;

public class OrderingTests
{
    private static readonly PartKey PomeloScreen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);
    private static readonly PartKey PomeloBattery = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Battery);

    private static Workshop CreateWorkshop(int balance = 10_000) =>
        new(new Wallet(balance), PriceList.Default(), inventory: new Inventory());

    [Fact]
    public void OrderParts_SpendsMoneyButDoesNotStockYet()
    {
        var workshop = CreateWorkshop();
        var cost = workshop.GetOrderCost(PomeloScreen, 2);

        workshop.OrderParts(PomeloScreen, 2);

        Assert.Equal(10_000 - cost, workshop.Wallet.Balance);
        Assert.Equal(0, workshop.Inventory.GetCount(PomeloScreen));
        Assert.Single(workshop.PendingOrders);
    }

    [Fact]
    public void DeliverPendingOrders_PutsBoxesInStorageNotOnShelf()
    {
        var workshop = CreateWorkshop();
        workshop.OrderParts(PomeloScreen, 2);
        workshop.OrderParts(PomeloScreen, 1);

        var delivered = workshop.DeliverPendingOrders();

        Assert.Equal(2, delivered.Count);
        Assert.Equal(2, workshop.Storage.Count);
        Assert.Equal(0, workshop.Inventory.GetCount(PomeloScreen));
        Assert.Empty(workshop.PendingOrders);
    }

    [Fact]
    public void BulkOrder_IsDiscounted()
    {
        var workshop = CreateWorkshop();
        var unitCost = workshop.GetPartCost(PomeloBattery);
        var quantity = Workshop.BulkThreshold;

        var cost = workshop.GetOrderCost(PomeloBattery, quantity);

        Assert.Equal((int)Math.Round(unitCost * quantity * Workshop.BulkDiscount), cost);
    }

    [Fact]
    public void SmallOrder_IsNotDiscounted()
    {
        var workshop = CreateWorkshop();
        var unitCost = workshop.GetPartCost(PomeloBattery);

        var cost = workshop.GetOrderCost(PomeloBattery, 2);

        Assert.Equal(unitCost * 2, cost);
    }

    [Fact]
    public void OrderParts_WithoutEnoughMoney_ThrowsAndKeepsBalance()
    {
        var workshop = CreateWorkshop(balance: 100);
        var motherboard = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Motherboard);

        Assert.False(workshop.CanOrder(motherboard, 1));
        Assert.Throws<InvalidOperationException>(() => workshop.OrderParts(motherboard, 1));
        Assert.Equal(100, workshop.Wallet.Balance);
        Assert.Empty(workshop.PendingOrders);
    }

    [Fact]
    public void OrderParts_WithZeroQuantity_Throws()
    {
        var workshop = CreateWorkshop();

        Assert.Throws<ArgumentOutOfRangeException>(() => workshop.OrderParts(PomeloBattery, 0));
    }
}
