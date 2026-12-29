using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Tests.Repairs;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class TownJobTests
{
    private static readonly HashSet<string> NothingSeen = [];
    private static readonly int DryDay = Enumerable.Range(20, 20).First(d => !Weather.IsRainy(d) && !Weather.IsRainy(d + 1));
    private static readonly int RainyDay = Enumerable.Range(20, 20).First(Weather.IsRainy);

    private readonly Workshop _workshop = new(new Wallet(5000), PriceList.Default(), new Reputation(50));

    public TownJobTests()
    {
        _workshop.Inventory.Add(PartKey.For(DeviceCatalog.Qelvo3, ComponentType.Battery), 3);
    }

    private WorkDay CreateDay(int number)
    {
        var random = new Random(1);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private TownJob Promise(string id, int day)
    {
        var job = TownRequests.Accept(new TownOffer(TownRequests.Find(id)!, "Nora", DeviceCatalog.Qelvo3, 340), day);
        _workshop.AddTownJob(job);
        return job;
    }

    // --- What comes ---

    [Fact]
    public void Requests_HaveIdsOfTheirOwn_AndLostThingsNeedNoRepair()
    {
        Assert.Equal(TownRequests.All.Count, TownRequests.All.Select(r => r.Id).Distinct().Count());
        Assert.All(TownRequests.All, r => Assert.Equal(r.Kind == RequestKind.Lost, r.Part is null));
        Assert.All(TownRequests.All, r => Assert.Equal(r.Kind == RequestKind.Street, r.Title == ""));
    }

    [Fact]
    public void TheYear_HasPeopleInTheStreetAFewTimesAWeek()
    {
        var days = Enumerable.Range(1, Seasons.DaysPerYear).Where(TownRequests.HasStreetDay).ToList();

        Assert.Equal(TownRequests.StreetFromDay, days[0]);
        Assert.InRange(days.Count, Seasons.DaysPerYear / 7 * 2, Seasons.DaysPerYear / 7 * 5);
        Assert.True(days.Zip(days.Skip(1), (a, b) => b - a).Max() <= 7);
    }

    [Fact]
    public void EveryOffer_IsSomethingTheShopCanDo_SomewhereThePlayerCanGo()
    {
        for (var number = 1; number <= Seasons.DaysPerYear; number++)
        {
            var day = CreateDay(number);
            foreach (var offer in new[] { day.StreetOffer, day.BoardNote }.OfType<TownOffer>())
            {
                Assert.True(offer.Request.FirstDay <= number);
                Assert.Equal(DeviceCategory.Phone, offer.Model.Category);
                Assert.Contains(offer.Person, Passersby.Names);
                Assert.True(offer.Pay >= TownRequests.WalkingPay);
                Assert.True(offer.Request.Part is not { } part || RepairServices.IsOffered(part, number, _workshop));
            }

            Assert.True(day.StreetOffer is null || day.StreetOffer.Person != day.BoardNote?.Person);
        }
    }

    [Fact]
    public void Note_HangsForTwoDays_AndIsGoneWhenItsTaken()
    {
        const int start = TownRequests.NotesFromDay;
        var note = CreateDay(start).BoardNote;

        Assert.NotNull(note);
        Assert.Equal(note, CreateDay(start + 1).BoardNote);

        var day = CreateDay(start);
        var job = day.TakeBoardNote();

        Assert.Equal(note.Person, job.Person);
        Assert.Null(day.BoardNote);
        Assert.Null(CreateDay(start + 1).BoardNote);
        Assert.NotNull(CreateDay(start + 2).BoardNote);
    }

    [Fact]
    public void StreetJob_ComesHomeToTheBenchAtOnce()
    {
        var day = CreateDay(TownRequests.StreetFromDay);

        var job = day.TakeStreetJob();

        Assert.True(job.IsPickedUp);
        Assert.Contains(job.Job, day.BenchJobs);
        Assert.Null(day.StreetOffer);
        Assert.Throws<InvalidOperationException>(() => day.TakeStreetJob());
    }

    [Fact]
    public void Player_CanOnlyPromiseSoMuch()
    {
        Promise("street_bus", DryDay);
        Promise("note_cafe", DryDay);
        Promise("lost_lake", DryDay);

        Assert.False(CreateDay(DryDay).CanTakeTownJob);
    }

    // --- Meeting and giving back ---

    [Fact]
    public void NoteJob_IsHandedOverAtOnePlace_AndGivenBackAtAnother()
    {
        var job = Promise("note_letters", DryDay);
        var day = CreateDay(DryDay);

        Assert.Equal([job], day.WaitingAt(MeetingPlace.Mailbox));
        Assert.DoesNotContain(job.Job, day.BenchJobs);

        day.PickUp(job);
        Assert.Equal([job], day.WaitingAt(MeetingPlace.Cafe));
        Assert.Empty(day.WaitingAt(MeetingPlace.Mailbox));
        Assert.Contains(job.Job, day.BenchJobs);
        Assert.False(job.IsReady);
        Assert.Throws<InvalidOperationException>(() => day.GiveBack(job));
    }

    [Fact]
    public void GivingBack_PaysAndMakesPeopleHappy()
    {
        var job = Promise("street_bus", DryDay);
        var day = CreateDay(DryDay);
        var (money, reputation) = (_workshop.Wallet.Balance, _workshop.Reputation.Value);
        TestRepairs.RepairFully(day.OpenBench(job.Job));

        Assert.Equal(340, day.GiveBack(job));

        Assert.Equal(money + 340, _workshop.Wallet.Balance);
        Assert.True(_workshop.Reputation.Value > reputation);
        Assert.Empty(_workshop.TownJobs);
        Assert.Contains("street_bus", _workshop.CompletedRequests);
        Assert.Equal((340, 1), (day.Report.Earned, day.Report.CompletedJobs));
    }

    [Fact]
    public void LostThing_LiesWhereTheNoteSays_AndNeverGoesToTheBench()
    {
        var job = Promise("lost_lake", DryDay);
        var day = CreateDay(DryDay);

        Assert.Equal([job], day.LostAt(MeetingPlace.Park));
        Assert.Equal([job], day.WaitingAt(MeetingPlace.Cafe));
        Assert.False(job.IsReady);

        day.PickUp(job);
        Assert.Empty(day.LostAt(MeetingPlace.Park));
        Assert.DoesNotContain(job.Job, day.BenchJobs);
        Assert.Equal(340, day.GiveBack(job));
        Assert.Equal(0, day.Report.CompletedJobs);
    }

    [Fact]
    public void Rain_SendsEverybodyToTheCafe()
    {
        Assert.Equal(MeetingPlace.Cafe, Promise("street_curb", RainyDay).WhereIs(RainyDay));
        Assert.Equal(MeetingPlace.Bar, Promise("street_work", RainyDay).WhereIs(RainyDay));
        Assert.Equal(MeetingPlace.Park, Promise("street_sand", DryDay).WhereIs(DryDay));
    }

    [Fact]
    public void Bar_HasNobodyWaitingInTheMorning()
    {
        Promise("street_work", DryDay);
        var day = CreateDay(DryDay);
        Assert.Empty(day.WaitingAt(MeetingPlace.Bar));

        day.OpenShop();
        while (!day.IsOver)
            day.Advance(60);
        Assert.Single(day.WaitingAt(MeetingPlace.Bar));
    }

    [Fact]
    public void WhoeverWaits_IsNotOutForAWalk()
    {
        const int day = 20;
        var walker = Passersby.OnMainStreet(day, false)[0];
        HashSet<string> away = [walker];

        Assert.DoesNotContain(walker, Passersby.OnMainStreet(day, false, away).Concat(Passersby.AtMarket(day, false, away))
            .Concat(Passersby.InCafe(day, false, away)).Append(Passersby.WithDog(day, false, away)));
    }

    [Fact]
    public void TheYouthWorkshop_IsInTheShop_AndNowhereElse()
    {
        _workshop.Upgrades.Add(UpgradeType.YouthDoors);
        for (var number = 3; number <= Seasons.DaysPerYear; number += 7) // Wednesdays
        {
            var day = CreateDay(number);
            Assert.DoesNotContain(day.StreetOffer?.Person, YouthWorkshop.Members);
            Assert.DoesNotContain(day.BoardNote?.Person, YouthWorkshop.Members);

            day.OpenShop();
            while (!day.IsOver)
                day.Advance(60);
            Assert.True(day.BusyInTown().IsSupersetOf(YouthWorkshop.Members));
        }
    }

    // --- Too late ---

    [Fact]
    public void LastDay_IsStillInTime()
    {
        Promise("street_bus", DryDay);

        Assert.Empty(CreateDay(DryDay + TownRequests.DaysToFinish).LateTownJobs);
        Assert.Single(_workshop.TownJobs);
    }

    [Theory]
    [InlineData("street_bus", true, -Reputation.SentHomePenalty)]
    [InlineData("note_cafe", false, 0)]
    [InlineData("lost_lake", false, 0)]
    public void ABrokenPromise_OnlyCostsSomethingWhenThePlayerHadThePhone(string id, bool isPickedUp, int change)
    {
        var job = Promise(id, DryDay);
        var reputation = _workshop.Reputation.Value;
        Assert.Equal(isPickedUp, job.IsPickedUp);

        var day = CreateDay(DryDay + TownRequests.DaysToFinish + 1);

        Assert.Single(day.LateTownJobs);
        Assert.Empty(_workshop.TownJobs);
        Assert.Equal(reputation + change, _workshop.Reputation.Value);
    }

    [Fact]
    public void AFinishedPhone_IsPickedUpAndPaidForInTheEnd()
    {
        var job = Promise("street_bus", DryDay);
        TestRepairs.RepairFully(CreateDay(DryDay).OpenBench(job.Job));
        var money = _workshop.Wallet.Balance;

        Assert.Single(CreateDay(DryDay + TownRequests.DaysToFinish + 1).LateTownJobs);
        Assert.Equal(money + 340, _workshop.Wallet.Balance);
    }

    // --- The board and the phone ---

    [Fact]
    public void Board_HasNewsUntilItsRead()
    {
        var day = CreateDay(TownRequests.NotesFromDay);
        Assert.True(BoardNews.HasUnread(day, _workshop, NothingSeen));
        Assert.Contains(day.BoardNote!.Request.Title, BoardNews.Announce(day, _workshop, NothingSeen));
        Assert.Contains(MorningNews.List(day, _workshop, NothingSeen), n => n.Kind == NewsKind.Board);

        BoardNews.MarkRead(day, _workshop, NothingSeen);

        Assert.False(BoardNews.HasUnread(day, _workshop, NothingSeen));
        Assert.False(BoardNews.HasUnread(CreateDay(TownRequests.NotesFromDay + 1), _workshop, NothingSeen));
        Assert.True(BoardNews.HasUnread(CreateDay(TownRequests.NotesFromDay + 2), _workshop, NothingSeen));
    }

    [Fact]
    public void TodoList_TellsWhereToGo()
    {
        var job = Promise("note_letters", DryDay);
        var day = CreateDay(DryDay);
        Assert.Equal("By the mailbox", Detail().Split('.')[0]);

        day.PickUp(job);
        Assert.StartsWith("Give it back in town", Detail());

        job.Job.Device.GetComponent(ComponentType.ChargingPort).Replace();
        Assert.StartsWith("In the cafe", Detail());

        string Detail() => TodoList.For(day, _workshop).Single(i => i.Text.Contains("Nora")).Detail;
    }

    // --- Saving ---

    [Fact]
    public void Promises_AreStillThereAfterLoading()
    {
        var job = Promise("street_bus", DryDay);
        Promise("lost_lake", DryDay);
        CreateDay(DryDay).OpenBench(job.Job).Heat();
        _workshop.LastNoteDay = DryDay;
        _workshop.SetReadNotes(["note 20"]);
        _workshop.RestoreCompletedRequests(["note_cafe"]);

        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameMapper.Capture(_workshop, DryDay, 0), PriceList.Default());

        Assert.Equal(_workshop.TownJobs.Select(j => (j.Request.Id, j.Person, j.DueDay, j.Pay, j.IsPickedUp)),
            loaded.TownJobs.Select(j => (j.Request.Id, j.Person, j.DueDay, j.Pay, j.IsPickedUp)));
        Assert.True(loaded.TownJobs[0].Job.Device.Assembly.IsHeated);
        Assert.False(loaded.TownJobs[0].Job.IsQuickFix);
        Assert.Equal(DryDay, loaded.LastNoteDay);
        Assert.Contains("note 20", loaded.ReadNotes);
        Assert.Contains("note_cafe", loaded.CompletedRequests);
    }
}
