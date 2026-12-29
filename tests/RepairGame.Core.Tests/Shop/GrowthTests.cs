using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Shop;

/// <summary>The things that make the shop and the town grow: new devices, bigger rooms, the market, rent and errands.</summary>
public class GrowthTests
{
    private const int Saturday = 6;
    private const int Sunday = 7;
    private const int Monday = 8;

    private static Workshop CreateWorkshop(int money = 120000, int reputation = 100) =>
        new(new Wallet(money), PriceList.Default(), new Reputation(reputation));

    private static WorkDay CreateDay(int number, Workshop workshop, int seed = 1)
    {
        var random = new Random(seed);
        return new WorkDay(number, workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private static Workshop SaveAndLoad(Workshop workshop) => SaveGameMapper.RestoreWorkshop(
        SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 6, 0))), PriceList.Default());

    private static OwnPhone GiveWorking(Workshop workshop, DeviceModel model) => workshop.BuyPhone(
        new PhoneOffer(new Device(model, model.Components.Select(c => new Component(c))), "", ""));

    // --- Laptops and tablets ---

    [Fact]
    public void Laptop_IsOpenedWithTheScrewdriverAndHasNoShield()
    {
        var workshop = CreateWorkshop();
        var bench = new HandsOnRepair(
            new RepairJob("Lisa", "", Device.CreateWithFault(DeviceCatalog.LumoBook, ComponentType.Fan), 100), workshop, new Random(1));

        Assert.Equal(RepairOutcome.NotPossible, bench.Heat().Outcome);
        Assert.Equal(RepairOutcome.NotPossible, bench.Open().Outcome);

        Assert.Equal(RepairOutcome.Done, bench.RemoveCover().Outcome);
        Assert.True(bench.Job.Device.Assembly.IsOpen);
        Assert.Equal(RepairOutcome.Done, bench.Measure(ComponentType.Fan).Outcome);

        bench.TakeOut(ComponentType.Battery);
        Assert.Equal(RepairOutcome.NotPossible, bench.PutCoverOn().Outcome);
    }

    [Fact]
    public void OpenLaptop_IsSaved()
    {
        var workshop = CreateWorkshop();
        var phone = workshop.BuyPhone(new PhoneOffer(Device.CreateWithFault(DeviceCatalog.LumoBook, ComponentType.Keyboard), "", ""));
        new HandsOnRepair(phone.Job, workshop, new Random(1)).RemoveCover();

        var assembly = SaveAndLoad(workshop).OwnPhones[0].Device.Assembly;

        Assert.True(assembly.IsOpen);
        Assert.False(assembly.IsShieldOn);
    }

    [Fact]
    public void Upgrades_AreUnknownUntilTheyCanBeBuilt()
    {
        var workshop = CreateWorkshop();
        bool Knows(UpgradeType type) => workshop.IsUpgradeKnown(UpgradeCatalog.Get(type));

        workshop.Today = 1;
        Assert.True(Knows(UpgradeType.WaitingChairs));
        Assert.False(Knows(UpgradeType.Renovation));

        workshop.Today = UpgradeCatalog.Get(UpgradeType.Expansion).FirstDay;
        Assert.True(Knows(UpgradeType.Renovation));
        Assert.False(Knows(UpgradeType.Expansion)); // the renovation comes first

        workshop.BuyUpgrade(UpgradeType.Renovation);
        Assert.True(Knows(UpgradeType.Expansion));
    }

    [Fact]
    public void BiggerDevices_NeedAnUpgradeAndComeWithStarterParts()
    {
        var workshop = CreateWorkshop();
        Assert.Equal(DeviceCatalog.Phones, RepairServices.OfferedModels(workshop));
        Assert.False(RepairServices.IsOffered(ComponentType.Fan, 9, workshop));

        workshop.BuyUpgrade(UpgradeType.LaptopBench);
        workshop.BuyUpgrade(UpgradeType.TabletKit);

        Assert.Equal(DeviceCatalog.All.Where(m => m.FirstDay == 1 && m.Category is not (DeviceCategory.Console or DeviceCategory.Watch)), RepairServices.OfferedModels(workshop));
        Assert.True(RepairServices.IsOffered(ComponentType.Fan, 9, workshop));
        Assert.True(workshop.Inventory.Has(PartKey.For(DeviceCatalog.LumoBook, ComponentType.Battery)));
        Assert.True(workshop.Inventory.Has(PartKey.For(DeviceCatalog.PomeloSlate, ComponentType.ChargingPort)));
    }

    [Fact]
    public void Generator_OnlyMakesJobsForOfferedModelsAndDustyLaptopsHaveLintInTheFan()
    {
        var generator = new RepairJobGenerator(new Random(1), PriceList.Default());

        for (var i = 0; i < 200; i++)
        {
            Assert.Equal(DeviceCategory.Phone, generator.Generate().Device.Model.Category);

            var laptop = generator.Generate(offeredModels: [DeviceCatalog.LumoBook]);
            Assert.Equal(laptop.IsQuickFix, laptop.Device.GetComponent(ComponentType.Fan).IsDirty);
        }
    }

    // --- Growing the shop ---

    [Fact]
    public void ShopStages_ComeInOrder()
    {
        var workshop = CreateWorkshop();
        Assert.False(workshop.CanBuy(UpgradeType.Expansion));
        Assert.False(workshop.CanBuy(UpgradeType.GrandShop));

        workshop.BuyUpgrade(UpgradeType.Renovation);
        workshop.BuyUpgrade(UpgradeType.Expansion);
        workshop.BuyUpgrade(UpgradeType.GrandShop);

        Assert.Equal(3, workshop.Upgrades.ShopStage);
        Assert.Equal(5, workshop.WindowSpots);

        workshop.BuyUpgrade(UpgradeType.MarketStall);
        Assert.Equal(8, workshop.WindowSpots);
    }

    [Fact]
    public void EveryUpgrade_CanBeBoughtInTheEnd()
    {
        var workshop = CreateWorkshop();

        workshop.Wallet.Earn(200_000);   // for the youth workshop

        foreach (var _ in UpgradeCatalog.All)
            foreach (var upgrade in UpgradeCatalog.All.Where(u => workshop.CanBuy(u.Type)))
                workshop.BuyUpgrade(upgrade.Type);

        Assert.Equal(UpgradeCatalog.All.Count, workshop.Upgrades.Owned.Count);
    }

    // --- Rent ---

    [Fact]
    public void Rent_IsDueOnSundays()
    {
        Assert.True(Rent.IsRentDay(Sunday));
        Assert.False(Rent.IsRentDay(Monday));
        Assert.Equal([6, 1, 0, 6], new[] { 1, 6, 7, 8 }.Select(Rent.DaysUntilRent));
    }

    [Fact]
    public void Rent_GrowsWithTheShop()
    {
        var workshop = CreateWorkshop();
        var before = Rent.WeeklyAmount(workshop.Upgrades);

        workshop.BuyUpgrade(UpgradeType.Renovation);
        Assert.Equal(before, Rent.WeeklyAmount(workshop.Upgrades));

        workshop.BuyUpgrade(UpgradeType.Expansion);
        Assert.True(Rent.WeeklyAmount(workshop.Upgrades) > before);
    }

    [Fact]
    public void UnpaidRent_IsOwedAndStopsUpgradesUntilItIsPaid()
    {
        var workshop = CreateWorkshop(money: 300);

        Assert.False(workshop.CollectRent().IsPaid);
        Assert.Equal(300, workshop.Wallet.Balance);
        Assert.Equal(Rent.Base + Rent.LateFee, workshop.RentDebt);
        Assert.False(workshop.CanPayRentDebt);
        Assert.Throws<InvalidOperationException>(workshop.PayRentDebt);

        workshop.Wallet.Earn(5000);
        Assert.False(workshop.CanBuy(UpgradeType.WaitingChairs));
        Assert.Equal(workshop.RentDebt, SaveAndLoad(workshop).RentDebt);

        workshop.PayRentDebt();

        Assert.Equal(0, workshop.RentDebt);
        Assert.Equal(5300 - 600, workshop.Wallet.Balance);
        Assert.True(workshop.CanBuy(UpgradeType.WaitingChairs));
    }

    [Fact]
    public void PaidRent_IncludesOldDebt()
    {
        var workshop = CreateWorkshop(money: 0);
        workshop.CollectRent();
        workshop.Wallet.Earn(2000);

        var result = workshop.CollectRent();

        Assert.Equal(new RentResult(1100, true), result);
        Assert.Equal(900, workshop.Wallet.Balance);
        Assert.Equal(0, workshop.RentDebt);
    }

    // --- The market district ---

    [Fact]
    public void FleaMarket_IsOnlyThereOnSaturdays()
    {
        var workshop = CreateWorkshop();
        Assert.Empty(CreateDay(5, workshop).FleaMarketOffers);
        Assert.Empty(CreateDay(Sunday, workshop).FleaMarketOffers);

        var day = CreateDay(Saturday, workshop);
        Assert.Equal(3, day.FleaMarketOffers.Count);
        Assert.All(day.FleaMarketOffers, o => Assert.True(o.Price < UsedPhonePrices.Broken(o.Device.Model)));

        var offer = day.FleaMarketOffers[0];
        var phone = day.BuyPhone(offer);
        Assert.Equal(offer.Price, phone.BoughtFor);
        Assert.Equal(2, day.FleaMarketOffers.Count);

        day.OpenShop();
        Assert.Empty(day.FleaMarketOffers);
    }

    [Fact]
    public void FleaMarket_NeverSellsWhatTheShopCannotRepair()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var offers = CreateDay(Saturday, CreateWorkshop(), seed).FleaMarketOffers;
            Assert.All(offers, o => Assert.Equal(DeviceCategory.Phone, o.Device.Model.Category));
            Assert.All(offers, o => Assert.False(o.Device.IsWorking));
        }
    }

    [Fact]
    public void Nilla_SellsPartsAtOnceForABitMore()
    {
        var workshop = CreateWorkshop();
        var part = PartKey.For(DeviceCatalog.Qelvo3, ComponentType.Screen);
        Assert.False(CreateDay(Sunday, workshop).CanBuyFromDealer(part));

        var day = CreateDay(Monday, workshop);
        day.BuyFromDealer(part);

        Assert.True(workshop.Inventory.Has(part));
        Assert.True(workshop.GetDealerPrice(part) > workshop.GetPartCost(part.Model, part.Component));
        Assert.Equal(workshop.GetDealerPrice(part), day.Report.PartsCost);
        Assert.Equal(120000 - workshop.GetDealerPrice(part), workshop.Wallet.Balance);
    }

    // --- Errands ---

    [Fact]
    public void Errand_IsFinishedWhenThePersonPicksUpTheRightPhone()
    {
        var workshop = CreateWorkshop();
        Assert.Null(Errands.Current(workshop, 5));

        var errand = Errands.Current(workshop, Saturday)!;
        workshop.TakeErrand(errand);
        GiveWorking(workshop, DeviceCatalog.Qelvo4Pro);

        var tooEarly = CreateDay(Saturday, workshop);
        tooEarly.OpenShop();
        Assert.DoesNotContain(tooEarly.Queue, c => c.Errand is not null);

        GiveWorking(workshop, errand.Model);
        workshop = SaveAndLoad(workshop);
        Assert.Equal(errand, workshop.ActiveErrand);

        var day = CreateDay(Sunday, workshop);
        day.OpenShop();
        Assert.Equal(errand, day.NextCustomer!.Errand);

        var balance = workshop.Wallet.Balance;
        day.SellPhone();

        Assert.Equal(balance + errand.Reward, workshop.Wallet.Balance);
        Assert.Null(workshop.ActiveErrand);
        Assert.Single(workshop.OwnPhones);
        Assert.NotEqual(errand, Errands.Current(SaveAndLoad(workshop), Sunday));
    }

    [Fact]
    public void Errands_PayMoreThanTheWindowAndWaitForTheRightEquipment()
    {
        Assert.All(Errands.All, e => Assert.True(e.Reward > UsedPhonePrices.Working(e.Model)));

        var workshop = CreateWorkshop();
        workshop.RestoreErrandsForTest(Errands.All.Where(e => e.Needs is null).Select(e => e.Id));
        Assert.Null(Errands.Current(workshop, Saturday));

        workshop.BuyUpgrade(UpgradeType.TabletKit);
        Assert.Equal("Agneta", Errands.Current(workshop, Saturday)!.Person);
    }

    [Fact]
    public void WhatDoesNotFitInTheShop_IsSoldAtTheStall()
    {
        var workshop = CreateWorkshop();
        workshop.BuyUpgrade(UpgradeType.MarketStall);
        var phones = Enumerable.Range(0, 5).Select(_ => GiveWorking(workshop, DeviceCatalog.Phones[0])).ToList();
        foreach (var phone in phones.Skip(1))
            workshop.PutInWindow(phone);

        // The first one isn't for sale at all.
        Assert.Equal(phones.Skip(1).Take(3), workshop.OnDisplay);
        Assert.Equal(phones.Skip(4), workshop.AtStall);
    }

    [Fact]
    public void ErrandPhoneInTheWindow_IsNotSoldToSomebodyElse()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var workshop = CreateWorkshop();
            var errand = Errands.Current(workshop, Saturday)!;
            workshop.TakeErrand(errand);
            workshop.PutInWindow(GiveWorking(workshop, errand.Model));

            var day = CreateDay(Saturday, workshop, seed);
            day.OpenShop();
            day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime - 1);

            Assert.Single(day.Queue, c => c.Purchase is not null);
        }
    }
}

internal static class ErrandTestExtensions
{
    /// <summary>Finishes errands the way a player would, one after the other.</summary>
    public static void RestoreErrandsForTest(this Workshop workshop, IEnumerable<string> ids)
    {
        foreach (var id in ids)
        {
            var errand = Errands.Find(id)!;
            workshop.TakeErrand(errand);
            workshop.BuyPhone(new PhoneOffer(
                new Device(errand.Model, errand.Model.Components.Select(c => new Component(c))), "", ""));

            var random = new Random(1);
            var day = new WorkDay(6, workshop, new RepairJobGenerator(random, PriceList.Default()), random);
            day.OpenShop();
            day.SellPhone();
        }
    }
}
