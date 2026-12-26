using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;

namespace RepairGame.Core.Tests.Refurbishing;

public class UsedAdTests
{
    private readonly Workshop _workshop = new(new Wallet(20000), PriceList.Default());

    private static readonly List<UsedAd> ManyAds = Enumerable.Range(0, 400)
        .SelectMany(seed => new UsedAdGenerator(new Random(seed)).Generate(DeviceCatalog.All))
        .ToList();

    private static WorkDay CreateDay(int number, Workshop workshop, int seed = 1)
    {
        var random = new Random(seed);
        return new WorkDay(number, workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private static UsedAd Find(Func<UsedAd, bool> fits) => ManyAds.First(fits);

    [Fact]
    public void EveryScam_HasASignThatCanBeRead()
    {
        var scams = ManyAds.Where(a => a.IsScam).ToList();

        Assert.Equal(Enum.GetValues<AdKind>().Length - 1, scams.Select(a => a.Kind).Distinct().Count());
        Assert.All(scams, ad =>
        {
            Assert.NotEmpty(ad.Sign);
            Assert.Contains(ad.Sign, ad.Text);
            Assert.Null(ad.Device);
        });
    }

    [Fact]
    public void HonestAds_NeverSoundLikeAScam()
    {
        var signs = ManyAds.Where(a => a.IsScam).Select(a => a.Sign).Distinct().ToList();

        Assert.All(ManyAds.Where(a => !a.IsScam), ad =>
        {
            Assert.NotNull(ad.Device);
            Assert.DoesNotContain(signs, ad.Text.Contains);
            Assert.DoesNotContain("Joined", ad.SellerInfo);
        });
    }

    [Fact]
    public void ThePrice_DoesNotGiveAScamAway()
    {
        foreach (var model in DeviceCatalog.All)
        {
            var honest = ManyAds.Where(a => a.Model == model && !a.IsScam).Select(a => a.Price).ToList();
            var scams = ManyAds.Where(a => a.Model == model && a.IsScam).Select(a => a.Price).ToList();
            Assert.True(scams.Min() < honest.Max() && scams.Min() > honest.Min());
        }
    }

    [Fact]
    public void ThereIsAlwaysAnHonestAd() =>
        Assert.All(ManyAds.Chunk(UsedAdGenerator.AdsPerDay), ads => Assert.Contains(ads, a => !a.IsScam));

    [Fact]
    public void AnHonestDevice_CanBeSoldForMoreThanItCosts() =>
        Assert.All(ManyAds.Where(a => !a.IsScam), ad => Assert.True(ad.Cost < UsedPhonePrices.Working(ad.Model)));

    [Fact]
    public void TheTexts_AreFilledIn() =>
        Assert.All(ManyAds, ad => Assert.DoesNotContain("{", ad.Title + ad.Text + ad.Arrival));

    [Fact]
    public void ThePage_OpensOnDayThree()
    {
        Assert.Empty(CreateDay(UsedAdGenerator.FirstDay - 1, _workshop).Ads);
        Assert.Equal(UsedAdGenerator.AdsPerDay, CreateDay(UsedAdGenerator.FirstDay, _workshop).Ads.Count);
    }

    [Fact]
    public void BuyingAnAd_CostsMoneyAndCanOnlyBeDoneOnce()
    {
        var day = CreateDay(4, _workshop);
        var ad = day.Ads[0];

        day.BuyAd(ad);

        Assert.Equal(20000 - ad.Cost, _workshop.Wallet.Balance);
        Assert.Equal([ad], _workshop.BoughtAds);
        Assert.False(day.CanBuyAd(ad));
        Assert.Throws<InvalidOperationException>(() => day.BuyAd(ad));
    }

    [Fact]
    public void AnHonestDevice_IsAtTheBenchTheNextMorning()
    {
        var ad = Find(a => !a.IsScam);
        _workshop.AddBoughtAd(ad);

        var day = CreateDay(5, _workshop);

        var phone = Assert.Single(_workshop.OwnPhones);
        Assert.Same(ad.Device, phone.Device);
        Assert.Equal(ad.Cost, phone.BoughtFor);
        Assert.Contains(phone.Job, day.BenchJobs);
        Assert.Empty(_workshop.BoughtAds);
        Assert.Contains(ad.Arrival, MorningNews.Describe(day, _workshop, new HashSet<string>()));
    }

    [Fact]
    public void ManyHonestDevices_ShareOneLineInTheNews()
    {
        var honest = Find(a => !a.IsScam);
        var scam = Find(a => a.IsScam);
        foreach (var ad in new[] { honest, scam, honest with { Seller = "Somebody else" } })
            _workshop.AddBoughtAd(ad);

        var news = MorningNews.List(CreateDay(5, _workshop), _workshop, new HashSet<string>());

        var mail = news.Where(n => n.Kind == NewsKind.Mail).Select(n => n.Text).ToList();
        Assert.Equal(2, mail.Count);
        Assert.StartsWith($"The {honest.Model.Name} and {honest.Model.Name} came", mail[0]);
        Assert.Equal(scam.Arrival, mail[1]);
    }

    [Fact]
    public void ABigDelivery_IsOnlySummedUpInTheNews()
    {
        var parts = DeviceCatalog.Phones.SelectMany(m => new[] { ComponentType.Battery, ComponentType.Screen }.Select(c => PartKey.For(m, c))).ToList();
        foreach (var part in parts)
            _workshop.OrderParts(part, 1);

        var news = MorningNews.List(CreateDay(5, _workshop), _workshop, new HashSet<string>());

        var delivery = Assert.Single(news, n => n.Kind == NewsKind.Delivery).Text;
        Assert.StartsWith($"{parts.Count} boxes in the storage room", delivery);
        Assert.All(DeviceCatalog.Phones, m => Assert.Contains(m.Name, delivery));
        Assert.DoesNotContain("attery", delivery);
    }

    [Fact]
    public void AScam_OnlyBringsBadNews()
    {
        var ad = Find(a => a.IsScam);
        _workshop.AddBoughtAd(ad);

        var day = CreateDay(5, _workshop);

        Assert.Empty(_workshop.OwnPhones);
        Assert.Equal([ad], day.ArrivedAds);
        Assert.Contains(ad.Arrival, MorningNews.Describe(day, _workshop, new HashSet<string>()));
    }

    [Fact]
    public void WhatIsInTheMail_IsSaved()
    {
        var honest = Find(a => !a.IsScam);
        var scam = Find(a => a.IsScam);
        _workshop.AddBoughtAd(honest);
        _workshop.AddBoughtAd(scam);

        var save = SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 4, 0, [])));
        var restored = SaveGameMapper.RestoreWorkshop(save, PriceList.Default());

        Assert.Equal(honest with { Device = null }, restored.BoughtAds[0] with { Device = null });
        Assert.Equal(honest.Device!.Components.Select(c => c.IsBroken), restored.BoughtAds[0].Device!.Components.Select(c => c.IsBroken));
        Assert.Equal(scam, restored.BoughtAds[1]);
    }
}
