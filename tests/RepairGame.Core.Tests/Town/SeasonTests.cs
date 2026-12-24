using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class SeasonTests
{
    private readonly Workshop _workshop = new(new Wallet(500_000), PriceList.Default(), new Reputation(80));

    private WorkDay CreateDay(int number, bool isOver = false)
    {
        var random = new Random(1);
        var day = new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
        if (!isOver)
            return day;

        day.OpenShop();
        while (!day.IsOver)
            day.Advance(1);
        return day;
    }

    private static Workshop Reload(Workshop workshop) => SaveGameMapper.RestoreWorkshop(
        SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 10, 0))), PriceList.Default());

    // --- The year ---

    [Fact]
    public void AYear_IsFourSeasonsOfTwoWeeks()
    {
        Assert.Equal([Season.Spring, Season.Spring, Season.Summer, Season.Autumn, Season.Winter, Season.Winter, Season.Spring],
            new[] { 1, 14, 15, 29, 43, 56, 57 }.Select(Seasons.Of));
        Assert.Equal([1, 1, 2], new[] { 1, 56, 57 }.Select(Seasons.YearOf));
        Assert.Equal(DayOfWeek.Sunday, Calendar.WeekdayOf(Seasons.DaysPerYear));
        Assert.Null(Seasons.Announce(1));
        Assert.All(new[] { 15, 29, 43, 57 }, d => Assert.NotNull(Seasons.Announce(d)));
    }

    [Fact]
    public void ItSnowsOnlyInWinter_AndRainsMostInAutumn()
    {
        var days = Enumerable.Range(15, 56 * 20).ToList();
        Assert.All(days.Where(Weather.IsSnowy), d => Assert.Equal(Season.Winter, Seasons.Of(d)));
        Assert.DoesNotContain(days, d => Weather.IsRainy(d) && Seasons.Of(d) == Season.Winter);
        Assert.True(days.Count(d => Weather.IsRainy(d) && Seasons.Of(d) == Season.Autumn) > 2 * days.Count(d => Weather.IsRainy(d) && Seasons.Of(d) == Season.Summer));
        Assert.True(Weather.IsSnowy(56));
    }

    // --- The big orders ---

    private static void Repair(RepairJob job)
    {
        foreach (var part in job.Device.Components.Where(c => c.IsFaulty || c.IsDirty).ToList())
            part.Replace();
    }

    [Fact]
    public void AnOrder_IsTakenRepairedAndDelivered_OnceAWeek()
    {
        Assert.Null(CreateDay(WeeklyOrders.FromDay - 1).OfferedOrder);

        var day = CreateDay(WeeklyOrders.FromDay);
        var order = day.OfferedOrder!;
        var active = day.TakeOrder(order);
        Assert.Equal(order.Count, active.Jobs.Count);
        Assert.All(active.Jobs, j => Assert.Contains(j, day.BenchJobs));
        Assert.All(active.Jobs, j => Assert.False(j.IsDone));
        Assert.Equal(day.PayForOrder(order), active.Pay);
        Assert.False(day.CanDeliverOrder);
        Assert.Null(day.OfferedOrder);

        foreach (var job in active.Jobs)
            Repair(job);
        var before = _workshop.Wallet.Balance;
        Assert.Equal(active.Pay, day.DeliverOrder());
        Assert.Equal(before + active.Pay, _workshop.Wallet.Balance);
        Assert.Contains(order.Keepsake, _workshop.Keepsakes);

        Assert.Null(CreateDay(WeeklyOrders.FromDay + 6).OfferedOrder);
        Assert.NotEqual(order, CreateDay(WeeklyOrders.FromDay + 7).OfferedOrder);
    }

    [Fact]
    public void ALateOrder_IsPaidForWhatIsDone_AndNobodyIsAngry()
    {
        var day = CreateDay(8);
        var active = day.TakeOrder(day.OfferedOrder!);
        Repair(active.Jobs[1]);
        Assert.Null(CreateDay(active.DueDay).LateOrder);
        var (money, reputation) = (_workshop.Wallet.Balance, _workshop.Reputation.Value);

        Assert.Contains($"{active.Jobs[1].Price} kr", CreateDay(active.DueDay + 1).LateOrder);
        Assert.Equal(money + active.Jobs[1].Price, _workshop.Wallet.Balance);
        Assert.Equal(reputation, _workshop.Reputation.Value);
        Assert.Null(_workshop.ActiveOrder);
        Assert.Empty(_workshop.CompletedOrders);
    }

    [Fact]
    public void AnOrderWithNothingDone_IsJustCollected()
    {
        var day = CreateDay(8);
        var active = day.TakeOrder(day.OfferedOrder!);
        Assert.NotNull(CreateDay(active.DueDay + 1).LateOrder);
        Assert.Null(_workshop.ActiveOrder);
    }

    [Fact]
    public void EveryOrder_CanTurnUp_AndHasAKeepsake()
    {
        foreach (var upgrade in new[] { UpgradeType.TabletKit, UpgradeType.LaptopBench })
            _workshop.Upgrades.Add(upgrade);

        var seen = new HashSet<string>();
        for (var number = 8; number < 56 * 3; number += 7)
        {
            var day = CreateDay(number);
            var order = day.OfferedOrder!;
            seen.Add(order.Id);
            foreach (var job in day.TakeOrder(order).Jobs)
                Repair(job);
            day.DeliverOrder();
        }

        Assert.Equal(WeeklyOrders.All.Select(o => o.Id).Order(), seen.Order());
        Assert.All(WeeklyOrders.All, o => Assert.NotNull(Keepsakes.Get(o.Keepsake)));
        Assert.All(PhoneMemories.All.Where(m => m.Keepsake is not null), m => Assert.NotNull(Keepsakes.Get(m.Keepsake!)));
    }

    // --- Old phones, presents and surprises ---

    [Fact]
    public void AMemoryOnAPhone_CanBeGivenBackOrErased()
    {
        var phone = _workshop.AddOwnPhone(Device.CreateWorking(DeviceCatalog.Phones[0]), "?", 100);
        phone.MemoryId = PhoneMemories.All[0].Id;
        Assert.NotEqual(PhoneMemories.All[0], PhoneMemories.Next(_workshop));
        var reputation = _workshop.Reputation.Value;

        Assert.Equal(PhoneMemories.All[0].Thanks, _workshop.GiveBack(phone));
        Assert.Empty(_workshop.OwnPhones);
        Assert.True(_workshop.Reputation.Value > reputation);

        var other = _workshop.AddOwnPhone(Device.CreateWorking(DeviceCatalog.Phones[0]), "?", 100);
        other.MemoryId = PhoneMemories.All[1].Id;
        _workshop.EraseMemory(other);
        Assert.True(_workshop.CanPutInWindow(other));
        Assert.False(_workshop.CanGiveBack(other));
        Assert.Equal(PhoneMemories.All[2], PhoneMemories.Next(_workshop));
    }

    [Fact]
    public void Presents_AreGivenOnceAYear_ToPeopleThePlayerKnows()
    {
        Assert.False(ChristmasMarket.IsOpen(CreateDay(49)));
        var day = CreateDay(50);
        Assert.Empty(ChristmasMarket.For(_workshop));

        _workshop.Relationships.ChangeFriendship("Kevin", 1);
        Assert.True(ChristmasMarket.CanGive(_workshop, day, "Kevin"));
        Assert.NotEmpty(ChristmasMarket.Give(_workshop, day, "Kevin"));
        Assert.Equal(3, _workshop.Relationships.GetFriendship("Kevin"));
        Assert.False(ChristmasMarket.CanGive(_workshop, day, "Kevin"));
        Assert.True(ChristmasMarket.CanGive(_workshop, CreateDay(50 + 56), "Kevin"));
    }

    [Fact]
    public void Surprises_OnlyComeFromFriends()
    {
        Assert.All(Enumerable.Range(1, 60), d => Assert.Null(SmallSurprises.Find(_workshop, d)));

        _workshop.Relationships.ChangeFriendship("Emelie", SmallSurprises.NeededFriendship);
        Assert.Contains(Enumerable.Range(1, 20), d => SmallSurprises.Find(_workshop, d) is not null);
        Assert.True(_workshop.HasCoffee);
    }

    // --- The youth workshop and the end of the year ---

    [Fact]
    public void YouthWorkshop_IsOnWednesdayEvenings_WhenItIsBuilt()
    {
        const int Wednesday = 31;
        Assert.False(YouthWorkshop.IsWaiting(CreateDay(Wednesday, isOver: true), _workshop));

        foreach (var type in new[] { UpgradeType.Renovation, UpgradeType.YouthRoom, UpgradeType.YouthTools, UpgradeType.YouthDoors })
            _workshop.Upgrades.Add(type);

        Assert.False(YouthWorkshop.IsWaiting(CreateDay(Wednesday), _workshop));
        Assert.False(YouthWorkshop.IsWaiting(CreateDay(Wednesday + 1, isOver: true), _workshop));
        var day = CreateDay(Wednesday, isOver: true);
        Assert.True(YouthWorkshop.IsWaiting(day, _workshop));
        YouthWorkshop.FinishEvening(day, _workshop);
        Assert.False(YouthWorkshop.IsWaiting(day, _workshop));
        Assert.Contains("youth_sign", _workshop.Keepsakes);
    }

    [Fact]
    public void TheYear_EndsOnce_AndTheGameGoesOn()
    {
        var seen = new HashSet<string>();
        Assert.False(YearEnd.IsTime(CreateDay(55, isOver: true), seen));
        Assert.False(YearEnd.IsTime(CreateDay(56), seen));
        Assert.True(YearEnd.IsTime(CreateDay(56, isOver: true), seen));

        YearEnd.Finish(_workshop, seen);
        Assert.False(YearEnd.IsTime(CreateDay(56, isOver: true), seen));
        Assert.True(YearEnd.IsLastEvening(CreateDay(112, isOver: true)));
        Assert.Contains("year_photo", _workshop.Keepsakes);
        Assert.NotNull(CreateDay(57));
    }

    [Fact]
    public void TheYearsPages_WorkForAnEmptyYear_AndForAFullOne()
    {
        var empty = YearEnd.Pages(new Workshop(new Wallet(0), PriceList.Default()), new HashSet<string>());
        Assert.Equal(4, empty.Count);

        _workshop.Upgrades.Add(UpgradeType.YouthDoors);
        foreach (var person in new[] { "Kevin", "Lisa", "Agneta", "Ralf", "Emelie", "Mehmet", "Sune" })
            _workshop.Relationships.ChangeFriendship(person, 5);
        foreach (var name in RepairJobGenerator.CustomerNames)
            for (var i = 0; i < 3; i++)
                _workshop.Customers.Record(new RepairJob(name, "?", Device.CreateWorking(DeviceCatalog.Phones[0]), 1), VisitEnd.Repaired, 1);

        var full = YearEnd.Pages(_workshop, new HashSet<string> { ForgottenBox.EmptyDialogue });
        Assert.Equal(5, full.Count);
        Assert.All(full.Concat(empty), p => Assert.InRange(p.Text.Length, 50, 520));
        Assert.All(full.Concat(empty), p => Assert.All(p.Text, c => Assert.True(char.IsAscii(c))));
    }

    // --- Diary and saves ---

    [Fact]
    public void TheDiary_WritesItselfAtBedtime()
    {
        var day = CreateDay(3, isOver: true);
        _workshop.Diary.Remember("Something happened.");
        _workshop.Diary.Write(day, ["Kevin", "Lisa"]);

        var entry = Assert.Single(_workshop.Diary.Entries);
        Assert.Equal(3, entry.Day);
        Assert.EndsWith("Something happened. Talked to Kevin and Lisa.", entry.Text);

        _workshop.Diary.Write(CreateDay(4, isOver: true), []);
        Assert.DoesNotContain("Something", _workshop.Diary.Entries[1].Text);
    }

    [Fact]
    public void EverythingNew_IsInTheSave()
    {
        var day = CreateDay(8);
        var active = day.TakeOrder(day.OfferedOrder!);
        Repair(active.Jobs[0]);
        _workshop.Customers.Record(active.Jobs[1], VisitEnd.Repaired, 8);
        _workshop.Customers.Record(new RepairJob("Oskar", "?", Device.CreateWithFault(DeviceCatalog.Phones[0], ComponentType.Battery), 1), VisitEnd.CleanJob, 8);
        _workshop.AddKeepsake("football");
        _workshop.AddPresent("1:Kevin");
        _workshop.AddFoundMemory("lake");
        _workshop.RecordCleaned(ComponentType.Camera);
        _workshop.Diary.Write(day, []);
        _workshop.LastYouthDay = 31;
        _workshop.YouthEvenings = 2;
        _workshop.LastOrderDay = 1;
        _workshop.AddOwnPhone(Device.CreateWorking(DeviceCatalog.Phones[0]), "?", 1).MemoryId = "song";
        var wet = _workshop.DropOff(new RepairJob("Hugo", "It fell into the sink. Only a little.",
            Device.CreateWithFault(DeviceCatalog.Phones[0], ComponentType.Battery, FaultType.Corroded), 1000), 9, 600);
        wet.Job.WastedParts = 1;

        var loaded = Reload(_workshop);
        Assert.Equal(active.DueDay, loaded.ActiveOrder!.DueDay);
        Assert.Equal(active.Pay, loaded.ActiveOrder.Pay);
        Assert.Equal(1, loaded.ActiveOrder.DoneCount);
        Assert.Equal(_workshop.Customers.Find("Oskar"), loaded.Customers.Find("Oskar"));
        Assert.Equal(_workshop.Keepsakes, loaded.Keepsakes);
        Assert.Contains("1:Kevin", loaded.PresentsGiven);
        Assert.Contains("lake", loaded.FoundMemories);
        Assert.True(loaded.HasCleaned(ComponentType.Camera));
        Assert.Equal(_workshop.Diary.Entries, loaded.Diary.Entries);
        Assert.Equal((31, 2, 1), (loaded.LastYouthDay, loaded.YouthEvenings, loaded.LastOrderDay));
        Assert.Equal("song", Assert.Single(loaded.OwnPhones).MemoryId);

        var job = Assert.Single(loaded.RepairShelf).Job;
        Assert.True(job.Device.GetComponent(ComponentType.Battery).IsCorroded);
        Assert.True(job.IsTricky);
        Assert.Equal(1, job.WastedParts);
    }
}
