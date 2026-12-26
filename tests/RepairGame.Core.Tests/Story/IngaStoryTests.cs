using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Tests.Repairs;

namespace RepairGame.Core.Tests.Story;

public class IngaStoryTests
{
    private readonly HashSet<string> _seen = new();
    private readonly List<string> _talks = new();
    private readonly Workshop _workshop = new(new Wallet(10_000), PriceList.Default());
    private readonly DialogueLibrary _library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));

    /// <summary>Plays with the game's real dialogue file. Always picks the same answer.</summary>
    private void Talk(DialogueMoment moment, int answer)
    {
        var dialogue = _library.FindForCustomer(IngaStory.CustomerName, moment, _seen,
            _workshop.Relationships.GetFriendship(IngaStory.CustomerName))!;
        var runner = new DialogueRunner(dialogue);

        for (runner.Skip(); !runner.IsFinished; runner.Skip())
            _workshop.Relationships.ChangeFriendship(IngaStory.CustomerName, runner.Choose(answer).Friendship);

        _talks.Add(dialogue.Id);
        if (!dialogue.Repeat)
            _seen.Add(dialogue.Id);
    }

    private List<int> PlayDays(int first, int last, int answer)
    {
        var visits = new List<int>();

        for (var number = first; number <= last; number++)
        {
            var random = new Random(number);
            var day = new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);

            if (!IngaStory.ShouldVisit(_workshop, number, _seen))
                continue;

            visits.Add(number);
            var job = IngaStory.CreateJob(PriceList.Default(), 1.0, _seen);
            _workshop.Inventory.Add(PartKey.For(job.Device.Model, job.Device.Components.Single(c => c.IsBroken).Type), 1);
            day.OpenShop(job);

            Talk(DialogueMoment.NewJob, answer);
            day.AcceptDropOff(PickupPromise.InTwoHours);
            TestRepairs.RepairFully(day.OpenBench(job));
            day.Advance(WorkDay.TwoHours);

            while (day.NextCustomer?.Job != job)
                day.TurnAwayNextCustomer();

            Talk(DialogueMoment.PickupReady, answer);
            day.HandBackPickup();
        }

        return visits;
    }

    [Fact]
    public void AfterHerOwnStory_SheComesOnceAWeek()
    {
        var workshop = new Workshop(new Wallet(1000), PriceList.Default());
        workshop.Relationships.RecordPickup(IngaStory.CustomerName, 10);
        var seen = new HashSet<string> { IngaStory.PickupDialogue };
        Assert.True(IngaStory.ShouldVisit(workshop, 10 + IngaStory.DaysBetweenVisits, seen));

        seen.Add(IngaStory.SellerDialogue);
        Assert.False(IngaStory.ShouldVisit(workshop, 10 + IngaStory.DaysBetweenVisits, seen));
        Assert.True(IngaStory.ShouldVisit(workshop, 10 + IngaStory.DaysBetweenLaterVisits, seen));
    }

    [Fact]
    public void BeingKind_LeadsToSuneOnTheThirdVisit()
    {
        Assert.Equal(new[] { 1, 3, 5 }, PlayDays(1, 5, answer: 0));

        Assert.Equal(
            new[] { "inga_first_visit", "inga_pickup", "inga_second_visit", "inga_second_pickup", "inga_third_visit", "inga_seller" },
            _talks);
        Assert.Equal("Friend", _workshop.Relationships.Describe(IngaStory.CustomerName));
    }

    [Fact]
    public void BeingRude_OnlyDelaysSune()
    {
        PlayDays(1, 7, answer: 2);
        Assert.DoesNotContain(IngaStory.SellerDialogue, _seen);

        // She keeps coming back, so it's never too late to be nice.
        PlayDays(8, 13, answer: 0);
        Assert.Contains(IngaStory.SellerDialogue, _seen);
    }

    [Fact]
    public void EachVisit_HasItsOwnProblem()
    {
        ComponentType Fault() => IngaStory.CreateJob(PriceList.Default(), 1.0, _seen)
            .Device.Components.Single(c => c.IsBroken).Type;

        Assert.Equal(ComponentType.ChargingPort, Fault());
        _seen.Add(IngaStory.PickupDialogue);
        Assert.Equal(ComponentType.Battery, Fault());
        _seen.Add(IngaStory.SecondPickupDialogue);
        Assert.Equal(ComponentType.Screen, Fault());
    }

    [Fact]
    public void Friendship_StaysWithinItsLimits()
    {
        var relationships = new Relationships();

        relationships.ChangeFriendship("Inga", -5);
        Assert.Equal(0, relationships.GetFriendship("Inga"));

        relationships.ChangeFriendship("Inga", 50);
        Assert.Equal(Relationships.MaxFriendship, relationships.GetFriendship("Inga"));
    }
}
