using RepairGame.Core.Apps;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Apps;

public class OwnAppTests
{
    private readonly Workshop _workshop = new(new Wallet(20000), PriceList.Default());

    private WorkDay CreateDay(int number, int seed = 1)
    {
        var random = new Random(seed);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private UsedAd? FindLateAd(int number, int seed)
    {
        var day = CreateDay(number, seed);
        day.OpenShop();
        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);
        Assert.True(day.LateAd is null || day.Ads.Contains(day.LateAd));
        return day.LateAd;
    }

    [Fact]
    public void AnApp_IsPaidForOnce()
    {
        var before = _workshop.Wallet.Balance;
        _workshop.Install(OwnApp.Scanner);

        Assert.True(_workshop.Apps.Has(OwnApp.Scanner));
        Assert.Equal(before - AppShop.Get(OwnApp.Scanner).Price, _workshop.Wallet.Balance);
        Assert.Throws<InvalidOperationException>(() => _workshop.Install(OwnApp.Scanner));
    }

    [Fact]
    public void WithoutMoney_OnlyTheFreeAppsCanBeDownloaded()
    {
        var poor = new Workshop(new Wallet(0), PriceList.Default());

        Assert.False(poor.CanInstall(OwnApp.Scanner));
        poor.Install(OwnApp.TownMap);
        Assert.True(poor.Apps.Has(OwnApp.TownMap));
    }

    [Fact]
    public void Names_FitBelowTheIcon() => Assert.All(AppShop.All, a => Assert.InRange(a.Name.Length, 3, 8));

    [Fact]
    public void TheScanner_ShowsOnlyCheapAdsOfTheRightKind()
    {
        Assert.Empty(CreateDay(4).ScannerFinds);

        _workshop.Install(OwnApp.Scanner);
        var finds = Enumerable.Range(0, 60).SelectMany(seed => CreateDay(4, seed).ScannerFinds).ToList();
        Assert.NotEmpty(finds);
        Assert.All(finds, a => Assert.True(a.LooksCheap));

        _workshop.Apps.SetScanning(DeviceCategory.Phone, false);
        Assert.Empty(CreateDay(4).ScannerFinds);
    }

    [Fact]
    public void TheScanner_CanBeFooled_SoReadingTheAdStillMatters()
    {
        _workshop.Install(OwnApp.Scanner);
        var finds = Enumerable.Range(0, 200).SelectMany(seed => CreateDay(4, seed).ScannerFinds).ToList();

        Assert.Contains(finds, a => a.IsScam);
        Assert.Contains(finds, a => !a.IsScam);
    }

    [Fact]
    public void LateAds_OnlyComeToThoseWithTheScanner()
    {
        Assert.All(Enumerable.Range(0, 20), seed => Assert.Null(FindLateAd(4, seed)));

        _workshop.Install(OwnApp.Scanner);
        var late = Enumerable.Range(0, 100).Select(seed => FindLateAd(4, seed)).ToList();

        Assert.InRange(late.Count(a => a is not null), 50, 90);
        Assert.All(late.OfType<UsedAd>(), a =>
        {
            Assert.True(a.LooksCheap);
            Assert.True(!a.IsScam || a.Text.Contains(a.Sign));
        });
        Assert.Contains(late, a => a is { IsScam: true });
        Assert.Null(FindLateAd(UsedAdGenerator.FirstDay - 1, 1));
    }

    [Fact]
    public void AppsAndTheirSettings_AreSaved()
    {
        _workshop.Install(OwnApp.Scanner);
        _workshop.Install(OwnApp.CatCam);
        _workshop.Apps.SetScanning(DeviceCategory.Tablet, false);

        var restored = SaveGameMapper.RestoreWorkshop(SaveGameMapper.Capture(_workshop, 3, 0), PriceList.Default());

        Assert.Equal([OwnApp.Scanner, OwnApp.CatCam], restored.Apps.Installed);
        Assert.False(restored.Apps.ScansFor(DeviceCategory.Tablet));
        Assert.True(restored.Apps.ScansFor(DeviceCategory.Laptop));
    }
}
