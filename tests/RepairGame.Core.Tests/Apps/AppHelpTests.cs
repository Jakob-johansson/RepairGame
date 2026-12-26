using RepairGame.Core.Accessories;
using RepairGame.Core.Apps;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Apps;

public class AppHelpTests
{
    private readonly Workshop _workshop = new(new Wallet(1000), PriceList.Default(), inventory: new Inventory());

    private static AppHelpGenerator Generator(int seed) => new(new Random(seed));

    private static IEnumerable<int> Seeds => Enumerable.Range(0, 60);

    private WorkDay CreateDay(int day = 2, double chance = 1, int seed = 3)
    {
        var random = new Random(seed);
        return new WorkDay(day, _workshop, new RepairJobGenerator(random, PriceList.Default()) { AppHelpChance = chance }, random);
    }

    private WorkDay CreateDayWith(AppHelp help)
    {
        var day = CreateDay();
        day.OpenShop(new RepairJob("Bengt", "It's so slow.", Device.CreateWorking(DeviceCatalog.PomeloX), 100, appHelp: help));
        day.AcceptQuickFix();
        return day;
    }

    private void BuyAdapter()
    {
        _workshop.Upgrades.Add(UpgradeType.UsbAdapter);
        _workshop.Accessories.AddStarterSticks();
    }

    [Fact]
    public void FullPhone_NeedsBothTheTrashAndTheOldGame()
    {
        foreach (var help in Seeds.Select(s => Generator(s).CreateFullPhone()))
        {
            Assert.False(help.IsSolved);
            help.EmptyTrash();
            Assert.False(help.IsSolved);

            var game = Assert.Single(help.Apps, a => !a.IsMissed);
            Assert.True(help.IsSuspect(game));
            help.Uninstall(game);

            Assert.True(help.IsSolved);
            Assert.Equal(0, help.Damage);
        }
    }

    [Fact]
    public void StuckApp_IsFixedByStoppingIt()
    {
        foreach (var help in Seeds.Select(s => Generator(s).CreateStuckApp()))
        {
            var stuck = Assert.Single(help.Apps, help.IsSuspect);
            foreach (var other in help.Apps.Where(a => a != stuck))
                help.Stop(other);
            Assert.False(help.IsSolved);

            help.Stop(stuck);
            Assert.True(help.IsSolved);
        }
    }

    [Fact]
    public void Ads_TellWhoSentThem_AndStopWithTheApp()
    {
        foreach (var help in Seeds.Select(s => Generator(s).CreateAds()))
        {
            var sender = Assert.Single(help.Apps, a => a.Maker == help.AdSender);
            Assert.Equal(2, help.Apps.Count(a => a.DaysSinceInstalled < 14));

            Assert.False(help.Uninstall(sender).IsMistake);
            Assert.Null(help.AdSender);
            Assert.True(help.IsSolved);
        }
    }

    [Fact]
    public void HardToRead_CanBeTheTextOrTheLight()
    {
        foreach (var help in Seeds.SelectMany(s => new[] { Generator(s).CreateOddText(), Generator(s).CreateDarkScreen() }))
        {
            Assert.False(help.IsSolved);
            help.SetTextSize(help.WantedTextSize);
            help.SetBrightness(AppHelp.MaxBrightness);
            Assert.True(help.IsSolved);
        }
    }

    [Fact]
    public void EveryProblem_ComesUp_AndNamesFitTheScreen()
    {
        var all = Seeds.Select(s => Generator(s).Generate()).ToList();

        Assert.Equal(3, all.Select(g => g.Help.Problem).Distinct().Count());
        Assert.All(all, g => Assert.False(g.Help.IsSolved));
        Assert.All(all, g => Assert.All(g.Help.Apps, a => Assert.True(a.Name.Length <= 8)));
        Assert.All(all, g => Assert.Equal(g.Help.Apps.Count, g.Help.Apps.Select(a => a.Name).Distinct().Count()));
    }

    [Fact]
    public void RightHelp_IsPaidAndRemembered()
    {
        var help = Generator(1).CreateStuckApp();
        var day = CreateDayWith(help);
        var reputation = _workshop.Reputation.Value;

        help.Stop(help.Apps.Single(help.IsSuspect));
        Assert.False(day.CanCompleteQuickFix); // not before the customer has been asked
        day.AskAboutApps();
        day.CompleteQuickFix();

        Assert.Equal(1100, _workshop.Wallet.Balance);
        Assert.Equal(reputation + Reputation.HappyCustomerBonus, _workshop.Reputation.Value);
        Assert.Equal(1, _workshop.GetAppExperience(AppProblem.Slow));
    }

    [Fact]
    public void AskingTooEarly_LowersThePrice_ButNotForGlasses()
    {
        var day = CreateDayWith(Generator(1).CreateStuckApp());
        day.AskAboutApps();
        Assert.Equal(80, day.QuickFixJob!.Price);
        for (var i = 0; i < 9; i++)
            day.AskAboutApps();
        Assert.Equal(WorkDay.LowestAppHelpPrice, day.QuickFixJob!.Price);

        var other = CreateDayWith(Generator(1).CreateDarkScreen());
        Assert.Contains("night", other.AskAboutApps());
        Assert.Equal(100, other.QuickFixJob!.Price);
    }

    [Fact]
    public void MovingThePhotos_SolvesAFullPhone_ButTakesTime()
    {
        BuyAdapter();
        var help = Generator(1).CreateFullPhone();
        var day = CreateDayWith(help);
        var reputation = _workshop.Reputation.Value;
        var time = day.CurrentTime;
        var money = _workshop.Wallet.Balance;

        Assert.False(day.MovePhotos().IsMistake);

        Assert.True(help.IsSolved);
        Assert.Equal(0, help.Damage);
        Assert.True(help.ArePhotosOnStick);
        Assert.Equal(time + WorkDay.PhotoMinutes, day.CurrentTime);
        Assert.Equal(AccessoryShelf.StarterSticks - 1, _workshop.Accessories.GetCount(Accessory.UsbStick));
        Assert.Equal(money + AccessoryCatalog.Get(Accessory.UsbStick).Price, _workshop.Wallet.Balance);
        Assert.Throws<InvalidOperationException>(() => day.MovePhotos());

        day.AskAboutApps();
        day.CompleteQuickFix();
        Assert.True(_workshop.Reputation.Value > reputation);
    }

    [Fact]
    public void PhotosOnAStick_DontFixAStuckApp()
    {
        BuyAdapter();
        var help = Generator(1).CreateStuckApp();
        CreateDayWith(help).MovePhotos();

        Assert.False(help.IsSolved);
    }

    [Fact]
    public void MovingPhotos_TakesBothTheAdapterAndAStick()
    {
        var day = CreateDayWith(Generator(1).CreateFullOfPhotos(lovesPhotos: true));
        Assert.False(day.CanMovePhotos);
        Assert.Throws<InvalidOperationException>(() => day.MovePhotos());

        _workshop.Upgrades.Add(UpgradeType.UsbAdapter);
        Assert.False(day.CanMovePhotos);

        _workshop.Accessories.AddStarterSticks();
        Assert.True(day.CanMovePhotos);
    }

    [Fact]
    public void FullOfPhotos_IsOnlySolvedByThePhotos()
    {
        foreach (var help in Seeds.Select(s => Generator(s).CreateFullOfPhotos(lovesPhotos: false)))
        {
            Assert.All(help.Apps, a => Assert.True(a.IsMissed));
            help.EmptyTrash();
            Assert.False(help.IsSolved);

            Assert.False(help.DeletePhotos().IsMistake);
            Assert.True(help.IsSolved);
            Assert.False(help.ArePhotosOnStick);
            Assert.Equal(0, help.Damage);
        }
    }

    [Fact]
    public void DeletingLovedPhotos_CostsMoreThanSendingThemHome()
    {
        var help = Generator(1).CreateFullOfPhotos(lovesPhotos: true);
        var day = CreateDayWith(help);
        var reputation = _workshop.Reputation.Value;

        Assert.True(help.DeletePhotos().IsMistake);
        Assert.True(help.IsSolved);
        Assert.Throws<InvalidOperationException>(() => help.DeletePhotos());
        day.AskAboutApps();
        day.CompleteQuickFix();

        Assert.Equal(reputation - AppHelp.DamageForPhotos, _workshop.Reputation.Value);
        Assert.True(AppHelp.DamageForPhotos > Reputation.TurnedAwayPenalty);
    }

    [Fact]
    public void Everybody_HasAnOpinionAboutTheirPhotos()
    {
        var all = Seeds.Select(s => Generator(s).Generate().Help).ToList();

        Assert.All(all, h => Assert.NotEmpty(h.PhotoOpinion));
        Assert.Contains(all, h => !h.LovesPhotos);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LostApps_CostReputation_AlsoWhenGivingUp(bool finish)
    {
        var help = Generator(1).CreateFullPhone();
        var day = CreateDayWith(help);
        var reputation = _workshop.Reputation.Value;

        foreach (var app in help.Apps.Where(a => a.IsMissed).ToList())
            Assert.True(help.Uninstall(app).IsMistake);
        help.EmptyTrash();
        Assert.True(help.IsSolved);
        var damage = help.Damage;
        Assert.True(damage >= AppHelp.DamagePerApp);

        if (finish)
        {
            day.AskAboutApps();
            day.CompleteQuickFix();
        }
        else
        {
            day.CancelQuickFix();
        }

        Assert.True(_workshop.Reputation.Value <= reputation - damage);
    }

    [Fact]
    public void AnAppTheyUse_IsMissed()
    {
        var help = Generator(2).CreateAds();
        Assert.True(help.Uninstall(help.Apps.First(a => a.IsMissed)).IsMistake);
        Assert.Equal(AppHelp.DamagePerApp, help.Damage);
    }

    [Fact]
    public void Experience_OrTheScanner_PointsAtTheSuspect()
    {
        Assert.False(_workshop.SpotsAppProblem(AppProblem.Slow));
        for (var i = 0; i < Workshop.AppHelpToLearn; i++)
            _workshop.RecordAppHelp(AppProblem.Slow);
        Assert.True(_workshop.SpotsAppProblem(AppProblem.Slow));
        Assert.False(_workshop.SpotsAppProblem(AppProblem.StrangeAds));

        _workshop.Upgrades.Add(UpgradeType.AppScanner);
        Assert.True(_workshop.SpotsAppProblem(AppProblem.StrangeAds));
    }

    [Fact]
    public void Experience_IsSaved()
    {
        _workshop.RecordAppHelp(AppProblem.StrangeAds);

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 1, 0, []));
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());

        Assert.Equal(1, loaded.GetAppExperience(AppProblem.StrangeAds));
    }

    [Fact]
    public void Customers_WaitAtTheCounter_AndNeverComeToTheBench()
    {
        var day = CreateDay();
        day.OpenShop();
        Assert.NotNull(day.NextCustomer!.Job.AppHelp);
        Assert.Equal(CustomerWish.Apps, CustomerWishes.Of(day.NextCustomer));
        Assert.False(day.CanAcceptDropOff(PickupPromise.Tomorrow));

        day.AcceptQuickFix();
        Assert.Empty(day.BenchJobs);
        Assert.NotNull(day.AppHelp);
        Assert.Throws<InvalidOperationException>(day.CompleteQuickFix);
    }

    [Fact]
    public void AppHelp_IsForEveryDeviceTheShopTakesIn()
    {
        var generator = new RepairJobGenerator(new Random(1), PriceList.Default()) { AppHelpChance = 1 };
        var models = Enumerable.Range(0, 300)
            .Select(_ => generator.Generate(offeredModels: DeviceCatalog.All, canNeedAppHelp: true)).Where(j => j.AppHelp is not null).Select(j => j.Device.Model).Distinct();

        Assert.Equal(DeviceCatalog.All.Where(m => m.Category is not (DeviceCategory.Console or DeviceCategory.Watch)).OrderBy(m => m.Id), models.OrderBy(m => m.Id));
    }

    [Fact]
    public void FirstDay_HasNoAppHelp()
    {
        var day = CreateDay(day: 1);
        day.OpenShop();
        Assert.Null(day.NextCustomer!.Job.AppHelp);
    }
}
