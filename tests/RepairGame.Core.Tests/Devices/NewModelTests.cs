using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;

namespace RepairGame.Core.Tests.Devices;

public class NewModelTests
{
    private readonly Workshop _workshop = new(new Wallet(50000), PriceList.Default(), new Reputation(80));

    private WorkDay CreateDay(int number)
    {
        var random = new Random(number);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    [Fact]
    public void TheFirstDay_OnlyHasTheModelsDadRepaired()
    {
        Assert.Null(CreateDay(1).NewModel);
        Assert.Equal(DeviceCatalog.Phones, RepairServices.OfferedModels(_workshop));
    }

    [Fact]
    public void ANewModel_ComesWithItsFirstPartsAndIsInTheNews()
    {
        var model = DeviceCatalog.PomeloMini;
        var day = CreateDay(model.FirstDay);

        Assert.Equal(model, day.NewModel);
        Assert.Contains(model, RepairServices.OfferedModels(_workshop));
        Assert.True(_workshop.Inventory.Has(PartKey.For(model, ComponentType.Battery)));
        Assert.Contains(model.Name, MorningNews.Describe(day, _workshop, new HashSet<string>()));
        Assert.Null(CreateDay(model.FirstDay + 1).NewModel);
    }

    [Fact]
    public void AnOldSave_GetsOneNewModelADay_AndNoneItHasNoToolsFor()
    {
        var released = Enumerable.Range(40, 10).Select(d => CreateDay(d).NewModel).Where(m => m is not null).ToList();

        Assert.Equal(DeviceCatalog.All.Where(m => m.Category == DeviceCategory.Phone && m.FirstDay > 1), released);

        _workshop.BuyUpgrade(UpgradeType.TabletKit);
        Assert.Equal(DeviceCatalog.QelvoTile, CreateDay(50).NewModel);
    }

    [Fact]
    public void KnownModels_AreSaved()
    {
        CreateDay(DeviceCatalog.PomeloMini.FirstDay);

        var restored = SaveGameMapper.RestoreWorkshop(SaveGameMapper.Capture(_workshop, 5, 0), PriceList.Default());

        Assert.True(restored.Knows(DeviceCatalog.PomeloMini));
        Assert.False(restored.Knows(DeviceCatalog.LumoKite));
    }

    [Fact]
    public void EveryCategoryAndTier_HasSomething()
    {
        foreach (var category in Enum.GetValues<DeviceCategory>())
            Assert.Equal(Enum.GetValues<PriceTier>(), DeviceCatalog.All.Where(m => m.Category == category).Select(m => m.Tier).Distinct().Order());

        Assert.All(Enum.GetValues<DeviceCategory>().Where(c => c is not (DeviceCategory.Console or DeviceCategory.Watch)), c => Assert.Equal(3, DeviceCatalog.All.Count(m => m.Category == c && m.FirstDay > 1)));

        // Two on the same day would mean that one of them has to wait.
        var days = DeviceCatalog.All.Where(m => m.FirstDay > 1).Select(m => m.FirstDay).ToList();
        Assert.Equal(days.Count, days.Distinct().Count());
    }
}
