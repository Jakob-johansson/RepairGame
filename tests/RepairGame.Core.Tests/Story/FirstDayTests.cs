using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Tests.Repairs;

namespace RepairGame.Core.Tests.Story;

public class FirstDayTests
{
    private readonly HashSet<string> _seen = new();
    private readonly Workshop _workshop = new(new Wallet(1000), PriceList.Default());

    private WorkDay CreateDay(int dayNumber = 1)
    {
        var random = new Random(1);
        return new WorkDay(dayNumber, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private static RepairJob IngasJob() => IngaStory.CreateJob(PriceList.Default(), 1.0, new HashSet<string>());

    private string? Goal(WorkDay day, int pagesRead = 1) => Tutorial.NextGoal(day, _workshop, pagesRead, _seen);

    // Plays the whole first day with nothing but what a new game starts with.
    [Fact]
    public void FirstDay_CanBePlayedFromStartToFinish()
    {
        var day = CreateDay();
        Assert.Contains("notebook", Goal(day, pagesRead: 0));
        Assert.Contains("open it", Goal(day));

        day.OpenShop(IngasJob());
        Assert.Contains("Talk to Grandma Inga", Goal(day));

        var job = day.AcceptDropOff(PickupPromise.InTwoHours).Job;
        Assert.Contains("at the bench", Goal(day));

        TestRepairs.RepairFully(day.OpenBench(job));
        Assert.True(job.Device.IsWorking);
        Assert.Contains("picks up her phone at 11:00", Goal(day));

        day.Advance(WorkDay.TwoHours);
        Assert.Contains("Inga is back", Goal(day));

        while (day.NextCustomer?.Job != job)
            day.TurnAwayNextCustomer();
        day.HandBackPickup();
        _seen.Add(IngaStory.PickupDialogue);
        Assert.Contains("Order a new one", Goal(day));

        day.OrderParts(new(DeviceCatalog.Qelvo3.Id, ComponentType.ChargingPort), 1);
        Assert.Null(Goal(day));
    }

    [Fact]
    public void Inga_ComesBackUntilHerPhoneIsFixed()
    {
        Assert.True(IngaStory.ShouldVisit(_workshop, 1, _seen));

        var day = CreateDay();
        day.OpenShop(IngasJob());
        day.AcceptDropOff(PickupPromise.Tomorrow);
        Assert.False(IngaStory.ShouldVisit(_workshop, 2, _seen));
    }

    [Fact]
    public void LaterDays_HaveNoTutorialAfterInga()
    {
        _seen.Add(IngaStory.PickupDialogue);

        Assert.Null(Goal(CreateDay(dayNumber: 2), pagesRead: 0));
    }

    /// <summary>By hand there is no spudger and no tweezers, and the meter only shows numbers.</summary>
    [Fact]
    public void JournalFile_OnlyMentionsWhatTheChosenWayUses()
    {
        string[] oldWayOnly = ["spudger", "tweezers", "OPEN", "SHORT", "ERR"];

        foreach (var page in JournalPage.ListFromJson(File.ReadAllText("journal.json")))
            Assert.All(oldWayOnly, word => Assert.DoesNotContain(word, page.TextFor(isHandsOn: true)));
    }

    [Fact]
    public void JournalFile_HasAPageForEveryComponent()
    {
        var pages = JournalPage.ListFromJson(File.ReadAllText("journal.json"));

        foreach (var type in Enum.GetValues<ComponentType>())
            Assert.Single(pages, p => p.Component == type);
    }
}
