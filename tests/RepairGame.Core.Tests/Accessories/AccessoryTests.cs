using RepairGame.Core.Accessories;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Accessories;

public class AccessoryTests
{
    private static Workshop CreateWorkshop(int cash = 1000) => new(new Wallet(cash), PriceList.Default());

    private static RepairJob BrokenJob(ComponentType fault) =>
        new("Lisa", "Help!", Device.CreateWithFault(DeviceCatalog.Qelvo4Pro, fault), 500);

    private static WorkDay CreateDay(Workshop workshop, RepairJob firstJob, int seed = 1)
    {
        var random = new Random(seed);
        var day = new WorkDay(1, workshop, new RepairJobGenerator(random, PriceList.Default(), 0), random);
        day.OpenShop(firstJob);
        return day;
    }

    // The customer is back for a finished phone, first in line.
    private static WorkDay CreateDayWithPickup(Workshop workshop, ComponentType fault = ComponentType.Screen, int seed = 1)
    {
        var job = BrokenJob(fault);
        workshop.DropOff(job, pickupDay: 1, WorkDay.OpeningTime);
        job.Device.ReplaceComponent(fault);

        var random = new Random(seed);
        var day = new WorkDay(1, workshop, new RepairJobGenerator(random, PriceList.Default(), 0), random);
        day.OpenShop();
        return day;
    }

    [Fact]
    public void NewShop_HasAFewOfEach()
    {
        var workshop = CreateWorkshop();

        Assert.All(AccessoryCatalog.OnTheShelf, a => Assert.Equal(AccessoryShelf.StartingCount, workshop.Accessories.GetCount(a.Type)));
    }

    [Fact]
    public void EverythingIsSoldForMoreThanItCosts() =>
        Assert.All(AccessoryCatalog.All, a => Assert.True(a.Price > a.Cost));

    [Fact]
    public void Order_ArrivesOnTheHooksTheNextMorning()
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(workshop, BrokenJob(ComponentType.Screen));

        day.OrderAccessories(Accessory.Cable, 5);

        Assert.Equal(1000 - 5 * 35, workshop.Wallet.Balance);
        Assert.Equal(5 * 35, day.Report.AccessoriesCost);
        Assert.Equal(-5 * 35, day.Report.Profit);
        Assert.Equal(2, workshop.Accessories.GetCount(Accessory.Cable));

        CreateDay(workshop, BrokenJob(ComponentType.Screen));

        Assert.Equal(7, workshop.Accessories.GetCount(Accessory.Cable));
        Assert.Equal(0, workshop.Accessories.GetOrdered(Accessory.Cable));
    }

    [Fact]
    public void Order_NeedsMoney()
    {
        var workshop = CreateWorkshop(cash: 30);
        var day = CreateDay(workshop, BrokenJob(ComponentType.Screen));

        Assert.False(workshop.CanOrderAccessories(Accessory.Cable, 1));
        Assert.Throws<InvalidOperationException>(() => day.OrderAccessories(Accessory.Cable, 1));
    }

    [Fact]
    public void NewCustomer_IsNotAskedBeforeTheRepair()
    {
        var day = CreateDay(CreateWorkshop(), BrokenJob(ComponentType.Screen));

        Assert.Null(day.AccessoryCustomer);
        Assert.Null(day.AccessoryHint);
        Assert.False(day.CanSuggest(Accessory.Case));
        Assert.Throws<InvalidOperationException>(() => day.Suggest(Accessory.Case));
    }

    [Fact]
    public void Customer_IsOnlyAskedOnce()
    {
        var day = CreateDayWithPickup(CreateWorkshop());

        day.Suggest(Accessory.ScreenGuard);

        Assert.False(day.CanSuggest(Accessory.ScreenGuard));
        Assert.True(day.CanHandBackPickup);
    }

    [Fact]
    public void EmptyHook_CanNotBeSuggested()
    {
        var workshop = CreateWorkshop();
        workshop.Accessories.Take(Accessory.Case);
        workshop.Accessories.Take(Accessory.Case);

        Assert.False(CreateDayWithPickup(workshop).CanSuggest(Accessory.Case));
    }

    [Fact]
    public void QuickFixCustomer_CanBeAskedWhenTheFixIsDone()
    {
        var device = Device.CreateWithFault(DeviceCatalog.Qelvo3, ComponentType.ChargingPort, FaultType.Dirty);
        var day = CreateDay(CreateWorkshop(), new RepairJob("Lisa", "Lint?", device, 149));
        day.AcceptQuickFix();
        Assert.Null(day.AccessoryCustomer);

        device.GetComponent(ComponentType.ChargingPort).Clean();

        Assert.Equal(day.QuickFixJob, day.AccessoryCustomer);
        Assert.Equal(Accessory.Cable, Upsell.BestFor(day.AccessoryCustomer!));
    }

    [Theory]
    [InlineData(ComponentType.Screen, Accessory.ScreenGuard)]
    [InlineData(ComponentType.Battery, Accessory.PowerBank)]
    [InlineData(ComponentType.ChargingPort, Accessory.Cable)]
    [InlineData(ComponentType.Camera, Accessory.Case)]
    public void BestAccessory_FollowsFromTheFault_EvenAfterTheRepair(ComponentType fault, Accessory expected)
    {
        var job = BrokenJob(fault);
        job.Device.ReplaceComponent(fault);

        Assert.Equal(expected, Upsell.BestFor(job));

        // The same goes for a job that was already repaired when the game was saved.
        Assert.Equal(expected, Upsell.BestFor(new RepairJob("Lisa", "", job.Device, 1)));
    }

    [Theory]
    [InlineData(ComponentType.Screen, Accessory.Sleeve)]
    [InlineData(ComponentType.Fan, Accessory.Sleeve)]
    [InlineData(ComponentType.Battery, Accessory.PowerBank)]
    [InlineData(ComponentType.ChargingPort, Accessory.Cable)]
    public void Laptops_NeverGetAPhoneCase(ComponentType fault, Accessory expected)
    {
        var device = Device.CreateWithFault(DeviceCatalog.LumoBook, fault, FaultType.Broken);
        var job = new RepairJob("Kevin", "", device, 500);

        Assert.Equal(expected, Upsell.BestFor(job));
        Assert.DoesNotContain("pocket", Upsell.HintFor(job));
        Assert.True(AccessoryCatalog.Fits(Upsell.BestFor(job), device.Model));
        Assert.False(AccessoryCatalog.Fits(Accessory.Case, device.Model));
        Assert.False(AccessoryCatalog.Fits(Accessory.ScreenGuard, device.Model));
        Assert.Equal(Accessory.Sleeve, Upsell.BestFor(job, isBuyingPhone: true));
    }

    [Fact]
    public void EveryDevice_HasFourThingsToSuggest() =>
        Assert.All(DeviceCatalog.All, m => Assert.Equal(4, AccessoryCatalog.All.Count(a => AccessoryCatalog.Fits(a.Type, m))));

    [Fact]
    public void ListeningToTheHint_SellsMuchMore()
    {
        int Sold(Accessory accessory) => Enumerable.Range(0, 300).Count(seed =>
        {
            var workshop = CreateWorkshop();
            var day = CreateDayWithPickup(workshop, ComponentType.Screen, seed);
            var before = workshop.Wallet.Balance;
            var bought = day.Suggest(accessory);

            Assert.Equal(bought ? AccessoryCatalog.Get(accessory).Price : 0, workshop.Wallet.Balance - before);
            Assert.Equal(bought ? 1 : 2, workshop.Accessories.GetCount(accessory));
            Assert.Equal(bought ? 1 : 0, day.Report.AccessoriesSold);
            return bought;
        });

        Assert.InRange(Sold(Accessory.ScreenGuard), 190, 260);
        Assert.InRange(Sold(Accessory.Cable), 10, 60);
    }

    [Fact]
    public void Accessories_AreSaved()
    {
        var workshop = CreateWorkshop();
        workshop.Accessories.Take(Accessory.Case);
        workshop.OrderAccessories(Accessory.Cable, 3);

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 1, 0));
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());

        Assert.Equal(1, loaded.Accessories.GetCount(Accessory.Case));
        Assert.Equal(3, loaded.Accessories.GetOrdered(Accessory.Cable));
    }

    [Fact]
    public void UsbSticks_ComeWithTheAdapter_AndAreNotSoldBeforeIt()
    {
        var workshop = CreateWorkshop();
        Assert.False(workshop.CanOrderAccessories(Accessory.UsbStick, 1));

        workshop.BuyUpgrade(UpgradeType.UsbAdapter);

        Assert.Equal(AccessoryShelf.StarterSticks, workshop.Accessories.GetCount(Accessory.UsbStick));
        Assert.True(workshop.CanOrderAccessories(Accessory.UsbStick, 1));
    }

    [Fact]
    public void OldSave_HasNoUsbSticks()
    {
        var save = SaveGameMapper.Capture(CreateWorkshop(), 1, 0);
        save = save with { Accessories = save.Accessories!.Where(a => a.Type != Accessory.UsbStick).ToList() };

        Assert.Equal(0, SaveGameMapper.RestoreWorkshop(save, PriceList.Default()).Accessories.GetCount(Accessory.UsbStick));
    }

    [Fact]
    public void OldSave_GetsTheOnesDadLeft()
    {
        var old = SaveGameMapper.Capture(CreateWorkshop(), 1, 0) with { Accessories = null, Bookings = null };

        var loaded = SaveGameMapper.RestoreWorkshop(old, PriceList.Default());

        Assert.Equal(AccessoryShelf.StartingCount, loaded.Accessories.GetCount(Accessory.Case));
        Assert.Empty(loaded.Bookings.Requests);
    }
}
