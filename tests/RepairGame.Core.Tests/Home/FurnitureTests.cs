using RepairGame.Core.Economy;
using RepairGame.Core.Home;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Home;

public class FurnitureTests
{
    [Fact]
    public void Catalog_HasEverythingOnce_InPlainText()
    {
        Assert.Equal(Enum.GetValues<Furniture>(), FurnitureCatalog.All.Select(f => f.Type));
        Assert.All(FurnitureCatalog.All, f => Assert.All(f.Name + f.Description + string.Concat(f.Thoughts), c => Assert.True(char.IsAscii(c))));
    }

    [Fact]
    public void Buying_CostsMoneyOnce_AndSurvivesASave()
    {
        var workshop = new Workshop(new Wallet(1000), PriceList.Default());
        Assert.False(workshop.CanBuyFurniture(Furniture.Aquarium));

        workshop.BuyFurniture(Furniture.Rug);

        Assert.Equal(1000 - FurnitureCatalog.Get(Furniture.Rug).Cost, workshop.Wallet.Balance);
        workshop.Wallet.Earn(5000);
        Assert.Throws<InvalidOperationException>(() => workshop.BuyFurniture(Furniture.Rug));

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 1, 0));
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());
        Assert.Equal([Furniture.Rug], loaded.Home.Owned);
    }
}
