using RepairGame.Core.Accessories;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Shop;

public class OrderingTests
{
    private static readonly PartKey PomeloScreen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);
    private static readonly PartKey PomeloBattery = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Battery);

    private static Workshop CreateWorkshop(int balance = 10_000) =>
        new(new Wallet(balance), PriceList.Default(), inventory: new Inventory());

    private static WorkDay CreateDay(Workshop workshop)
    {
        var random = new Random(1);
        return new WorkDay(2, workshop, new RepairJobGenerator(random, PriceList.Default(), 0), random);
    }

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
    public void CancelOrderedParts_GivesBackTheMoney()
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(workshop);
        var one = workshop.GetOrderCost(PomeloScreen, 1);
        day.OrderParts(PomeloScreen, 3);

        Assert.Equal(one, day.CancelOrderedParts(PomeloScreen, 1));
        Assert.Equal(2, workshop.GetOrdered(PomeloScreen));
        Assert.Equal(2 * one, workshop.GetOrderedCost(PomeloScreen));
        Assert.Equal(2 * one, day.Report.PartsCost);

        day.CancelOrderedParts(PomeloScreen, 2);
        Assert.Empty(workshop.PendingOrders);
        Assert.Equal(10_000, workshop.Wallet.Balance);
        Assert.Equal(0, day.Report.PartsCost);
        Assert.Throws<InvalidOperationException>(() => day.CancelOrderedParts(PomeloScreen, 1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void CancelOrderedParts_FromABulkOrder_LosesTheDiscount(int left)
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(workshop);
        day.OrderParts(PomeloBattery, Workshop.BulkThreshold);

        day.CancelOrderedParts(PomeloBattery, Workshop.BulkThreshold - left);

        Assert.Equal(10_000 - workshop.GetOrderCost(PomeloBattery, left), workshop.Wallet.Balance);
    }

    [Fact]
    public void CancelOrderedParts_TakesFromTheSmallestOrderFirst()
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(workshop);
        day.OrderParts(PomeloBattery, Workshop.BulkThreshold);
        day.OrderParts(PomeloBattery, 1);

        day.CancelOrderedParts(PomeloBattery, 1);

        Assert.Equal(Workshop.BulkThreshold, Assert.Single(workshop.PendingOrders).Quantity);
        Assert.Equal(workshop.GetOrderCost(PomeloBattery, Workshop.BulkThreshold), workshop.GetOrderedCost(PomeloBattery));
    }

    [Fact]
    public void CancelOrderedAccessories_GivesBackTheMoney()
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(workshop);
        day.OrderAccessories(Accessory.Cable, 2);

        day.CancelOrderedAccessories(Accessory.Cable, 2);

        Assert.Equal(0, workshop.Accessories.GetOrdered(Accessory.Cable));
        Assert.Equal(10_000, workshop.Wallet.Balance);
        Assert.Equal(0, day.Report.AccessoriesCost);
        Assert.Throws<InvalidOperationException>(() => day.CancelOrderedAccessories(Accessory.Cable, 1));
    }

    [Fact]
    public void OrderParts_WithZeroQuantity_Throws()
    {
        var workshop = CreateWorkshop();

        Assert.Throws<ArgumentOutOfRangeException>(() => workshop.OrderParts(PomeloBattery, 0));
    }
}
