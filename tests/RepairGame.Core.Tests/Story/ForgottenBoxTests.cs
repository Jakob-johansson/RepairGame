using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Story;

public class ForgottenBoxTests
{
    private readonly DialogueLibrary _library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));
    private readonly Workshop _workshop = new(new Wallet(1000), PriceList.Default());
    private readonly HashSet<string> _seen = [IngaStory.PickupDialogue, ForgottenBox.FoundDialogue];

    private static WorkDay CreateDay(Workshop workshop, int number = 10)
    {
        var random = new Random(1);
        return new WorkDay(number, workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private static void Repair(RepairJob job)
    {
        foreach (var component in job.Device.Components.Where(c => c.IsBroken).ToList())
            job.Device.ReplaceComponent(component.Type);
    }

    [Fact]
    public void EveryDialogueTheCodeAsksFor_IsInTheFile()
    {
        Assert.Contains(_library.All, d => d.Id == ForgottenBox.FoundDialogue);
        Assert.Contains(_library.All, d => d.Id == ForgottenBox.EmptyDialogue);
        Assert.All(ForgottenBox.All, p =>
        {
            Assert.Contains(_library.All, d => d.Id == ForgottenBox.TicketDialogue(p.Owner));
            Assert.Contains(_library.All, d => d.Id == ForgottenBox.ReturnDialogue(p.Owner)
                && d.Customer == p.Owner && d.When == DialogueMoment.Return);
        });
    }

    [Fact]
    public void Box_IsFoundAfterAWeek_ButNeverTogetherWithTheTin()
    {
        var seen = new HashSet<string> { IngaStory.PickupDialogue };
        Assert.False(ForgottenBox.CanFind(ForgottenBox.FromDay - 1, seen));
        Assert.True(ForgottenBox.CanFind(ForgottenBox.FromDay, seen));

        seen.Add(SuneShop.MeetingDialogue);
        Assert.False(ForgottenBox.CanFind(ForgottenBox.FromDay, seen));

        seen.Add(LongTable.TinDialogue);
        Assert.True(ForgottenBox.CanFind(ForgottenBox.FromDay, seen));

        seen.Add(ForgottenBox.FoundDialogue);
        Assert.False(ForgottenBox.CanFind(ForgottenBox.FromDay, seen));
    }

    [Fact]
    public void Phones_AreRepairedAndGivenBackOneAtATime()
    {
        var before = _workshop.Reputation.Value;

        foreach (var phone in ForgottenBox.All)
        {
            var job = ForgottenBox.Take(_workshop, _seen);
            Assert.Equal(phone.Owner, job.CustomerName);
            Assert.Contains(job, CreateDay(_workshop).BenchJobs);
            Assert.False(ForgottenBox.CanTake(_workshop, _seen));
            Assert.False(ForgottenBox.IsReadyFor(_workshop, phone.Owner));

            Repair(job);
            Assert.True(ForgottenBox.IsReadyFor(_workshop, phone.Owner));
            Assert.False(ForgottenBox.IsReadyFor(_workshop, "Inga"));

            _seen.Add(ForgottenBox.ReturnDialogue(phone.Owner));
            ForgottenBox.GiveBack(_workshop, phone.Owner);
        }

        Assert.True(ForgottenBox.IsNewlyEmpty(_seen));
        Assert.False(ForgottenBox.CanTake(_workshop, _seen));
        Assert.Equal(before + ForgottenBox.All.Count * ForgottenBox.ReputationPerPhone, _workshop.Reputation.Value);
    }

    [Fact]
    public void PhoneOnTheBench_SurvivesASave()
    {
        var job = ForgottenBox.Take(_workshop, _seen);
        Repair(job);

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 9, 0, _seen));
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());

        Assert.True(ForgottenBox.IsReadyFor(loaded, job.CustomerName));
        Assert.Equal(job.Complaint, loaded.ForgottenJob!.Complaint);
    }

    [Fact]
    public void EveryOwner_CanAlwaysBeFound()
    {
        for (var number = 1; number <= 42; number++)
            Assert.All(ForgottenBox.All, p =>
                Assert.DoesNotContain("somewhere", ForgottenBox.DescribeOwner(p.Owner, CreateDay(_workshop, number))));
    }
}
