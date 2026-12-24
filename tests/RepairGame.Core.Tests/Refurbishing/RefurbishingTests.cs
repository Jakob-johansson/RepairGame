using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Tests.Repairs;

namespace RepairGame.Core.Tests.Refurbishing;

public class RefurbishingTests
{
    private const int Tuesday = 2;

    private readonly Workshop _workshop = new(new Wallet(5000), PriceList.Default());

    private WorkDay CreateDay(int number, int seed = 1)
    {
        var random = new Random(seed);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private WorkDay CreateEvening(int number)
    {
        var day = CreateDay(number);
        day.OpenShop();
        day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);
        return day;
    }

    private OwnPhone BuyAndRepair()
    {
        var evening = CreateEvening(Tuesday);
        var phone = evening.BuyPhone(evening.SuneOffers[0]);

        foreach (var part in phone.Device.Components.Where(c => c.IsBroken))
            _workshop.Inventory.Add(PartKey.For(phone.Device.Model, part.Type), 1);

        TestRepairs.RepairFully(evening.OpenBench(phone.Job));
        return phone;
    }

    [Fact]
    public void Offers_HaveOneOrTwoFaultsAndTrueClues()
    {
        var generator = new PhoneOfferGenerator(new Random(1));
        var offers = Enumerable.Range(0, 500).Select(_ => generator.Generate()).ToList();

        Assert.All(offers, offer =>
        {
            var faults = offer.Device.Components.Where(c => c.IsBroken).Select(c => c.Type).ToList();

            Assert.InRange(faults.Count, 1, 2);
            Assert.Contains(faults, f => PhoneOfferGenerator.CluesFor(f).Contains(offer.Clue));
            Assert.Equal(faults.Count == 1, offer.FriendClue == PhoneOfferGenerator.OnlyOneFault);
            Assert.DoesNotContain(offer.Clue, offer.FriendClue);
        });

        Assert.InRange(offers.Count(o => o.Device.Components.Count(c => c.IsBroken) == 2), 100, 200);
    }

    [Fact]
    public void EveryClue_FitsAFaultThatCanBeRepaired()
    {
        // Otherwise the clue would give away a motherboard, which nobody would buy.
        var others = DeviceCatalog.Qelvo4Pro.Components
            .Where(c => c != ComponentType.Motherboard)
            .SelectMany(PhoneOfferGenerator.CluesFor)
            .ToList();

        Assert.All(PhoneOfferGenerator.CluesFor(ComponentType.Motherboard), clue => Assert.Contains(clue, others));
    }

    [Fact]
    public void Sune_OnlyHasPhonesWhenHeIsIn()
    {
        Assert.Empty(CreateDay(Tuesday).SuneOffers);
        Assert.Empty(CreateEvening(1).SuneOffers);

        var evening = CreateEvening(Tuesday);
        Assert.InRange(evening.SuneOffers.Count, 2, 3);
        Assert.Same(evening.SuneOffers[0], evening.SuneOffers[0]);
    }

    [Fact]
    public void BoughtPhone_CanBeRepairedAtTheBench()
    {
        var evening = CreateEvening(Tuesday);
        var offer = evening.SuneOffers[0];
        var balance = _workshop.Wallet.Balance;

        var phone = evening.BuyPhone(offer);

        Assert.Equal(balance - offer.Price, _workshop.Wallet.Balance);
        Assert.Equal(offer.Price, evening.Report.PhonesCost);
        Assert.DoesNotContain(offer, evening.SuneOffers);
        Assert.Contains(phone.Job, evening.BenchJobs);
        Assert.False(_workshop.CanPutInWindow(phone));
    }

    [Fact]
    public void PhoneWithoutMoney_CannotBeBought()
    {
        _workshop.Wallet.Spend(_workshop.Wallet.Balance);
        var evening = CreateEvening(Tuesday);

        Assert.False(evening.CanBuyPhone(evening.SuneOffers[0]));
        Assert.Throws<InvalidOperationException>(() => evening.BuyPhone(evening.SuneOffers[0]));
    }

    [Fact]
    public void Sune_TakesPhonesBackForHalf()
    {
        var evening = CreateEvening(Tuesday);
        var phone = evening.BuyPhone(evening.SuneOffers[0]);
        var balance = _workshop.Wallet.Balance;

        evening.SellBack(phone);

        Assert.Equal(balance + phone.BoughtFor / 2, _workshop.Wallet.Balance);
        Assert.Empty(_workshop.OwnPhones);
        Assert.Throws<InvalidOperationException>(() => evening.SellBack(phone));
    }

    [Fact]
    public void PhoneInTheWindow_IsSoldAtTheCounter()
    {
        var phone = BuyAndRepair();
        _workshop.PutInWindow(phone);

        for (var number = 3; number < 20; number++)
        {
            var day = CreateDay(number, seed: number);
            Assert.DoesNotContain(phone.Job, day.BenchJobs);
            day.OpenShop();

            while (!day.IsClosed && !day.CanSellPhone)
            {
                if (day.CanTurnAwayNextCustomer)
                    day.TurnAwayNextCustomer();
                day.Advance(1);
            }

            if (!day.CanSellPhone)
                continue;

            Assert.False(day.CanTurnAwayNextCustomer);
            Assert.False(day.CanAcceptDropOff(PickupPromise.Tomorrow));

            var balance = _workshop.Wallet.Balance;
            day.SellPhone();

            Assert.Equal(balance + phone.SalePrice, _workshop.Wallet.Balance);
            Assert.Equal(1, day.Report.PhonesSold);
            Assert.Empty(_workshop.OwnPhones);
            return;
        }

        Assert.Fail("Nobody bought the phone.");
    }

    [Fact]
    public void BuyerWhoGivesUp_LeavesThePhoneInTheWindow()
    {
        var phone = BuyAndRepair();
        _workshop.PutInWindow(phone);

        for (var number = 3; number < 10; number++)
        {
            var day = CreateDay(number, seed: number);
            day.OpenShop();
            day.Advance(WorkDay.ClosingTime - WorkDay.OpeningTime);
        }

        Assert.True(Assert.Single(_workshop.OwnPhones).IsInWindow);
    }

    [Fact]
    public void Window_HasThreeSpots()
    {
        var phones = Enumerable.Range(0, 4)
            .Select(_ => _workshop.BuyPhone(new PhoneOffer(WorkingPhone(), "", "")))
            .ToList();

        foreach (var phone in phones.Take(3))
            _workshop.PutInWindow(phone);

        Assert.False(_workshop.CanPutInWindow(phones[3]));
    }

    [Fact]
    public void OwnPhones_AreSaved()
    {
        var evening = CreateEvening(Tuesday);
        var broken = evening.BuyPhone(evening.SuneOffers[0]);
        _workshop.PutInWindow(_workshop.BuyPhone(new PhoneOffer(WorkingPhone(), "Fine", "")));

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, Tuesday, 0));
        var restored = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default()).OwnPhones;

        Assert.Equal(2, restored.Count);
        Assert.Equal(broken.Job.Complaint, restored[0].Job.Complaint);
        Assert.Equal(broken.BoughtFor, restored[0].BoughtFor);
        Assert.Equal(broken.Device.Components.Select(c => c.IsBroken), restored[0].Device.Components.Select(c => c.IsBroken));
        Assert.True(restored[1].IsInWindow);
    }

    private static Device WorkingPhone() =>
        new(DeviceCatalog.Qelvo3, DeviceCatalog.Qelvo3.Components.Select(c => new Component(c)));

    // --- Asking price ---

    [Fact]
    public void AskingPrice_ChangesWhatThePhoneSellsFor()
    {
        var phone = _workshop.BuyPhone(new PhoneOffer(WorkingPhone(), "Fine", ""));
        var fair = phone.SalePrice;

        Assert.True(phone.PriceAt(AskingPrice.Cheap) < fair);
        Assert.True(phone.PriceAt(AskingPrice.Steep) > fair);

        _workshop.PutInWindow(phone, AskingPrice.Steep);
        Assert.Equal(phone.PriceAt(AskingPrice.Steep), phone.SalePrice);
    }

    [Fact]
    public void AskingPrice_IsSavedAndCanBeLowered()
    {
        _workshop.PutInWindow(_workshop.BuyPhone(new PhoneOffer(WorkingPhone(), "Fine", "")), AskingPrice.Steep);

        var restored = SaveGameMapper.RestoreWorkshop(
            SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 3, 0))), PriceList.Default());
        Assert.True(restored.HasSteepPrices);

        restored.LowerSteepPrices();
        Assert.False(restored.HasSteepPrices);
        Assert.Equal(AskingPrice.Fair, Assert.Single(restored.OwnPhones).Asking);
    }

    [Fact]
    public void AskingPrice_CheapPhonesSellFasterThanSteepOnes()
    {
        Assert.True(AskingPrice.Cheap.BuyerChance(0.6) > AskingPrice.Fair.BuyerChance(0.6));
        Assert.True(AskingPrice.Fair.BuyerChance(0.6) > AskingPrice.Steep.BuyerChance(0.6));
    }
}
