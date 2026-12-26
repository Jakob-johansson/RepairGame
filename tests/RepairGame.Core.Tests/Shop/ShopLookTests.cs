using RepairGame.Core.Economy;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Shop;

public class ShopLookTests
{
    private readonly Workshop _workshop = new(new Wallet(1000), PriceList.Default(), new Reputation());

    private static DecorItem Find(string id) => DecorCatalog.Find(id)!;

    [Fact]
    public void Paint_IsPutUpAtOnce_AndCanBeChangedBackForFree()
    {
        var sage = Find("sage");
        _workshop.BuyDecor(sage, DecorSpot.Wall);
        Assert.Equal(sage, _workshop.Look.Get(DecorSpot.Wall));
        Assert.Equal(1000 - sage.Cost, _workshop.Wallet.Balance);

        _workshop.Look.Use(DecorSpot.Wall, null);
        _workshop.Look.Use(DecorSpot.Wall, sage);
        Assert.Equal(1000 - sage.Cost, _workshop.Wallet.Balance);
        Assert.False(_workshop.CanBuyDecor(sage));
    }

    [Fact]
    public void SomethingNotBought_OrForAnotherPlace_CantBeUsed()
    {
        Assert.Throws<InvalidOperationException>(() => _workshop.Look.Use(DecorSpot.Wall, Find("sky")));
        Assert.Throws<InvalidOperationException>(() => _workshop.BuyDecor(Find("neon-pink"), DecorSpot.Sign));
        _workshop.BuyDecor(Find("cats"), DecorSpot.PosterByTheSign);
        Assert.Throws<InvalidOperationException>(() => _workshop.Look.Use(DecorSpot.Wall, Find("cats")));
        _workshop.Look.Use(DecorSpot.PosterByTheStorage, Find("cats")); // but both walls can have cats
    }

    [Theory]
    [InlineData("  Ohm   Sweet Ohm ", "Ohm Sweet Ohm")]
    [InlineData("   ", ShopLook.DefaultName)]
    [InlineData("A name that is far too long", "A name that is")]
    public void TheName_FitsOnTheSign(string written, string expected)
    {
        _workshop.Look.Rename(written);
        Assert.Equal(expected, _workshop.Look.Name);
    }

    [Fact]
    public void TryingSomething_ChangesNothing()
    {
        var tried = _workshop.Look.With(DecorSpot.Rug, Find("moss"));
        Assert.Equal(Find("moss"), tried.Get(DecorSpot.Rug));
        Assert.Null(_workshop.Look.Get(DecorSpot.Rug));
        Assert.Empty(_workshop.Look.Owned);
    }

    [Fact]
    public void TheLook_IsSaved()
    {
        _workshop.BuyDecor(Find("butter"), DecorSpot.Wall);
        _workshop.BuyDecor(Find("map"), DecorSpot.PosterByTheStorage);
        _workshop.Look.Rename("Åsas Mobil");

        var loaded = SaveGameMapper.RestoreWorkshop(
            SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 1, 0, []))), PriceList.Default()).Look;
        Assert.Equal("Åsas Mobil", loaded.Name);
        Assert.Equal(_workshop.Look.Used, loaded.Used);
        Assert.Equal(2, loaded.Owned.Count);
    }

    [Fact]
    public void EveryItem_HasItsOwnId() =>
        Assert.Equal(DecorCatalog.All.Count, DecorCatalog.All.Select(i => i.Id).Distinct().Count());
}
