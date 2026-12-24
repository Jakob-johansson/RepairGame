using RepairGame.Core.Devices;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Stock;

public class InventoryTests
{
    private static readonly PartKey PomeloScreen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);

    [Fact]
    public void NewInventory_IsEmpty()
    {
        var inventory = new Inventory();

        Assert.Equal(0, inventory.GetCount(PomeloScreen));
        Assert.False(inventory.Has(PomeloScreen));
    }

    [Fact]
    public void Add_IncreasesCount()
    {
        var inventory = new Inventory();

        inventory.Add(PomeloScreen, 3);

        Assert.Equal(3, inventory.GetCount(PomeloScreen));
    }

    [Fact]
    public void Take_DecreasesCount()
    {
        var inventory = new Inventory();
        inventory.Add(PomeloScreen, 3);

        inventory.Take(PomeloScreen);

        Assert.Equal(2, inventory.GetCount(PomeloScreen));
    }

    [Fact]
    public void Take_WhenOutOfStock_Throws()
    {
        var inventory = new Inventory();

        Assert.Throws<InvalidOperationException>(() => inventory.Take(PomeloScreen));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Add_WithNonPositiveQuantity_Throws(int quantity)
    {
        var inventory = new Inventory();

        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.Add(PomeloScreen, quantity));
    }

    [Fact]
    public void Add_PartTheModelDoesNotHave_Throws()
    {
        var inventory = new Inventory();
        var pomeloCamera = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Camera);

        Assert.Throws<ArgumentException>(() => inventory.Add(pomeloCamera, 1));
    }

    [Fact]
    public void SameComponentForDifferentModels_IsCountedSeparately()
    {
        var inventory = new Inventory();
        var otherModel = DeviceCatalog.All.First(m => m != DeviceCatalog.PomeloX);
        var otherScreen = PartKey.For(otherModel, ComponentType.Screen);

        inventory.Add(PomeloScreen, 2);

        Assert.Equal(2, inventory.GetCount(PomeloScreen));
        Assert.Equal(0, inventory.GetCount(otherScreen));
    }

    [Fact]
    public void StartingStock_HasBatteriesButNoMotherboards()
    {
        var inventory = Inventory.StartingStock();

        Assert.All(DeviceCatalog.Phones, model =>
        {
            Assert.True(inventory.Has(PartKey.For(model, ComponentType.Battery)));
            Assert.False(inventory.Has(PartKey.For(model, ComponentType.Motherboard)));
        });
    }
}
