using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class FixItFastTests
{
    private const int Thursday = 25; // nothing else happens in town that day

    private static Workshop CreateWorkshop(int reputation = 50) =>
        new(new Wallet(10_000), PriceList.Default(), new Reputation(reputation));

    private static WorkDay CreateDay(Workshop workshop, int dayNumber, int seed = 1, RepairJob? first = null)
    {
        var random = new Random(seed);
        var day = new WorkDay(dayNumber, workshop, new RepairJobGenerator(random, PriceList.Default(), 0), random);
        day.OpenShop(first);
        return day;
    }

    private static RepairJob Job(int price = 500, bool isRescue = false) =>
        new("Lisa", "Help!", Device.CreateWithFault(DeviceCatalog.PomeloX, ComponentType.Battery), price, isRescue);

    private static WorkDay CreateHaggling(Workshop workshop, int seed = 1)
    {
        var day = CreateDay(workshop, 1, seed, Job());
        day.NextCustomer!.RivalPrice = 380;
        return day;
    }

    // Everybody who comes in during the first hours of many different days.
    private static List<WaitingCustomer> CustomersOn(int dayNumber) => Enumerable.Range(0, 300)
        .SelectMany(seed => CreateDay(CreateWorkshop(), dayNumber, seed).Queue)
        .ToList();

    [Fact]
    public void ItIsBuiltBeforeItOpens()
    {
        Assert.False(FixItFast.IsBuilding(7));
        Assert.True(FixItFast.IsBuilding(8));
        Assert.False(FixItFast.IsOpen(9));
        Assert.True(FixItFast.IsOpen(10));
        Assert.False(FixItFast.IsBuilding(10));
        Assert.True(FixItFast.HasSale(Thursday));
        Assert.False(FixItFast.HasSale(4));
        Assert.Contains(NoticeBoard.ForDay(8), n => n.Title == "FIXITFAST");
    }

    [Fact]
    public void AGoodReputation_KeepsTheCustomers()
    {
        double Gap(int day, int reputation) => FixItFast.ArrivalGapMultiplier(day, CreateWorkshop(reputation));

        Assert.Equal(1, Gap(9, 0));
        Assert.Equal(1.4, Gap(10, 0), 3);
        Assert.Equal(1, Gap(10, 100), 3);
        Assert.True(Gap(Thursday, 50) > Gap(10, 50));
    }

    [Fact]
    public void BeforeItOpens_NobodyHagglesOrNeedsRescue() =>
        Assert.All(CustomersOn(9), c => Assert.True(c.RivalPrice is null && !c.Job.IsRescue));

    [Fact]
    public void SomeCustomersCompare_AndMoreOfThemOnThursdays()
    {
        var wednesday = CustomersOn(10);
        var thursday = CustomersOn(Thursday);

        Assert.InRange(wednesday.Count(c => c.RivalPrice is not null), 40, 95);
        Assert.InRange(thursday.Count(c => c.RivalPrice is not null), 100, 165);
        Assert.All(wednesday.Where(c => c.RivalPrice is not null), c => Assert.True(c.RivalPrice < c.Job.Price));
        Assert.All(wednesday.Where(c => c.Job.IsRescue), c => Assert.Null(c.RivalPrice));
    }

    [Fact]
    public void Rescue_HasTwoFaults_ButTheCustomerOnlyKnowsOne()
    {
        var rescues = CustomersOn(10).Where(c => c.Job.IsRescue).ToList();

        Assert.InRange(rescues.Count, 15, 60);
        Assert.All(rescues, c =>
        {
            Assert.Equal(2, c.Job.Device.Components.Count(p => p.IsBroken));
            Assert.Contains("FixItFast", c.Job.Complaint);
            Assert.DoesNotContain("FixItFast", c.Job.ShortComplaint);
        });
    }

    [Fact]
    public void Haggler_LeavesNothingUntilThePriceIsSettled()
    {
        var day = CreateHaggling(CreateWorkshop());

        Assert.True(day.IsHaggling);
        Assert.False(day.CanAcceptDropOff(PickupPromise.Tomorrow));
        Assert.True(day.CanTurnAwayNextCustomer);
    }

    [Fact]
    public void MatchingThePrice_AlwaysWorks()
    {
        var day = CreateHaggling(CreateWorkshop());

        day.MatchRivalPrice();

        Assert.False(day.IsHaggling);
        Assert.Equal(380, day.AcceptDropOff(PickupPromise.Tomorrow).Job.Price);
        Assert.Throws<InvalidOperationException>(day.MatchRivalPrice);
    }

    [Theory]
    [InlineData(20, 0.47)]
    [InlineData(90, 0.89)]
    public void Convincing_IsEasierWithAGoodReputation(int reputation, double expected)
    {
        var stayed = Enumerable.Range(0, 1000).Count(seed =>
        {
            var workshop = CreateWorkshop(reputation);
            var day = CreateHaggling(workshop, seed);
            var customer = day.NextCustomer!;
            var stays = day.ConvinceCustomer();

            // Losing the argument is a lost customer, but nobody is angry.
            Assert.Equal(reputation, workshop.Reputation.Value);
            Assert.Equal(stays ? 0 : 1, day.Report.LostToRival);
            Assert.Equal(stays, day.Queue.Contains(customer));
            Assert.Equal(500, customer.Job.Price);
            return stays;
        });

        Assert.InRange(stayed / 1000.0, expected - 0.06, expected + 0.06);
    }

    [Fact]
    public void Rescue_IsGoodForTheReputation_AndSurvivesASave()
    {
        var workshop = CreateWorkshop();
        workshop.DropOff(Job(isRescue: true), pickupDay: 1, WorkDay.OpeningTime);
        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 1, 0));
        workshop = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());
        workshop.RepairShelf[0].Job.Device.ReplaceComponent(ComponentType.Battery);

        CreateDay(workshop, 1).HandBackPickup();

        Assert.Equal(50 + Reputation.HappyCustomerBonus - 1 + Reputation.RescueBonus, workshop.Reputation.Value);
    }

    [Fact]
    public void Viggo_ComesUntilHisPhoneIsFixed_AndThenThereIsATruce()
    {
        var workshop = CreateWorkshop(reputation: 0);
        var seen = new HashSet<string>();
        Assert.False(ViggoStory.ShouldVisit(workshop, seen));

        seen.Add(ViggoStory.PhoneDialogue);
        Assert.True(ViggoStory.ShouldVisit(workshop, seen));

        var day = CreateDay(workshop, 12, first: ViggoStory.CreateJob(PriceList.Default(), 1));
        var job = day.AcceptDropOff(PickupPromise.InTwoHours).Job;
        Assert.False(ViggoStory.ShouldVisit(workshop, seen));
        Assert.False(FixItFast.HasTruce(workshop));

        job.Device.ReplaceComponent(ComponentType.Battery);
        var next = CreateDay(workshop, 13);
        while (next.NextCustomer is { IsPickup: false })
            next.TurnAwayNextCustomer();
        next.HandBackPickup();

        Assert.True(FixItFast.HasTruce(workshop));
        Assert.False(ViggoStory.ShouldVisit(workshop, seen));
        Assert.Equal(1, FixItFast.ArrivalGapMultiplier(14, workshop));
    }

    // The whole story in the game's real file, even for somebody who picks the least friendly answers.
    [Fact]
    public void ViggosStory_CanAlwaysBeFinished()
    {
        var library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));
        var seen = new HashSet<string>();
        var friendship = 0;

        for (var day = 10; day < 20 && !seen.Contains(ViggoStory.PhoneDialogue); day++)
        {
            var dialogue = library.FindForCustomer(ViggoStory.Name, DialogueMoment.Town, seen, friendship, day)!;
            seen.Add(dialogue.Id);
            friendship += dialogue.Lines.Sum(l => l.Choices?.Min(c => c.Friendship) ?? 0);
        }

        Assert.Contains(ViggoStory.PhoneDialogue, seen);
        seen.Add(library.FindForCustomer(ViggoStory.Name, DialogueMoment.NewJob, seen, friendship)!.Id);
        Assert.Equal("viggo_pickup", library.FindForCustomer(ViggoStory.Name, DialogueMoment.PickupReady, seen, friendship)!.Id);
    }
}
