using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Story;

public class LongTableTests
{
    private readonly DialogueLibrary _library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));
    private readonly Workshop _workshop = new(new Wallet(1000), PriceList.Default());
    private readonly HashSet<string> _seen = [SuneShop.MeetingDialogue, LongTable.TinDialogue, LongTable.PlanDialogue];

    private WorkDay CreateDay(int number = 10)
    {
        var random = new Random(1);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private void Invite(int count) => _seen.UnionWith(LongTable.Neighbours.Take(count).Select(LongTable.InviteDialogue));

    [Fact]
    public void EveryDialogueTheCodeAsksFor_IsInTheFile()
    {
        var ids = LongTable.Neighbours.SelectMany(p => new[] { LongTable.InviteDialogue(p), LongTable.EveningDialogue(p) })
            .Concat([LongTable.TinDialogue, LongTable.PlanDialogue, LongTable.ToastDialogue, LongTable.CallDialogue, Bar.PhoneDialogue]);

        Assert.All(ids, id => Assert.Contains(_library.All, d => d.Id == id));
    }

    [Fact]
    public void Tin_IsFoundOnceAndOnlyAfterMeetingSune()
    {
        Assert.False(LongTable.CanFindTin(new HashSet<string>()));
        Assert.True(LongTable.CanFindTin(new HashSet<string> { SuneShop.MeetingDialogue }));
        Assert.False(LongTable.CanFindTin(_seen));
    }

    [Fact]
    public void Neighbours_AnswerEvenIfTheirOwnStoryIsNotFinished()
    {
        // Agneta's errand needs an upgrade, and must not stand in the way.
        Assert.Equal("table_agneta", _library.FindSpecial("Agneta", _seen)!.Id);

        // And the errand still works while the question is unanswered.
        Assert.Equal("errand_agneta", _library.FindForCustomer("Agneta", DialogueMoment.Errand, _seen)!.Id);
    }

    [Fact]
    public void Strangers_IntroduceThemselvesFirst()
    {
        Assert.Null(_library.FindSpecial("Viggo", _seen));

        _seen.Add("viggo_first");
        Assert.Equal("table_viggo", _library.FindSpecial("Viggo", _seen)!.Id);
    }

    [Fact]
    public void Note_NeedsFourGuests()
    {
        Invite(3);
        Assert.False(LongTable.CanPlan(_workshop, _seen));
        Assert.Throws<InvalidOperationException>(() => LongTable.Plan(_workshop, CreateDay(), _seen));

        Invite(4);
        Assert.True(LongTable.CanPlan(_workshop, _seen));
    }

    [Theory]
    [InlineData(false, 10)]
    [InlineData(true, 11)]
    public void Note_IsForTonightOnlyInTheMorning(bool hasOpened, int expected)
    {
        Invite(4);
        var day = CreateDay();
        if (hasOpened)
            day.OpenShop();

        LongTable.Plan(_workshop, day, _seen);

        Assert.Equal(expected, _workshop.LongTableDay);
        Assert.False(LongTable.IsPlannedFor(_workshop, expected - 1, _seen));
        Assert.True(LongTable.IsPlannedFor(_workshop, expected, _seen));

        // Sleeping through it only moves it.
        Assert.True(LongTable.IsPlannedFor(_workshop, expected + 3, _seen));
    }

    [Fact]
    public void Everybody_ComesEvenIfNobodyAskedThem()
    {
        Invite(4);

        Assert.Equal(LongTable.Neighbours, LongTable.Guests(FixItFast.OpensOnDay));
        Assert.Equal(LongTable.Neighbours.Except([ViggoStory.Name]), LongTable.Guests(FixItFast.OpensOnDay - 1));

        // Inga waits until the player has said hello to all of them, also the ones who came by themselves.
        _seen.UnionWith(LongTable.SaidYes(_seen).Select(LongTable.EveningDialogue));
        Assert.False(LongTable.HasGreetedEverybody(_seen, 10));
        Assert.Equal(4, LongTable.WhoCame(_seen).Count);

        foreach (var person in LongTable.Guests(10))
            _seen.Add(_library.FindUnlocked(person, DialogueMoment.LongTable, _seen)?.Id ?? LongTable.EveningDialogue(person));

        Assert.True(LongTable.HasGreetedEverybody(_seen, 10));
        Assert.Equal(LongTable.Neighbours, LongTable.WhoCame(_seen));
    }

    [Fact]
    public void Nobody_WondersAboutTheInvitationAfterwards()
    {
        Assert.Equal("table_agneta", _library.FindSpecial("Agneta", _seen)!.Id);

        _seen.Add(LongTable.CallDialogue);

        Assert.All(LongTable.Neighbours, p => Assert.NotEqual(LongTable.InviteDialogue(p), _library.FindUnlocked(p, DialogueMoment.Special, _seen)?.Id));
    }

    [Fact]
    public void Date_IsSaved()
    {
        _workshop.LongTableDay = 12;

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 10, 0));

        Assert.Equal(12, SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default()).LongTableDay);
    }

    [Fact]
    public void Finish_ThanksForEverybodyWhoCame_AndFriendsBringSomething()
    {
        Invite(4);
        LongTable.Plan(_workshop, CreateDay(), _seen);
        _seen.UnionWith(LongTable.Guests(10).Select(LongTable.EveningDialogue));
        _workshop.Relationships.ChangeFriendship("Emelie", Relationships.FriendAt);
        _seen.Add(LongTable.CallDialogue);
        var reputation = _workshop.Reputation.Value;

        var thanks = LongTable.Finish(_workshop, _seen);

        Assert.Equal(new LongTableThanks(18, 540, Coffee: true, Parts: false), thanks);
        Assert.Equal(reputation + 18, _workshop.Reputation.Value);
        Assert.Equal(1540, _workshop.Wallet.Balance);
        Assert.True(_workshop.HasCoffee);
        Assert.False(LongTable.IsPlannedFor(_workshop, 20, _seen));
        Assert.Throws<InvalidOperationException>(() => LongTable.Finish(_workshop, _seen));
    }

    [Fact]
    public void BarPhone_RingsOnTuesdayEveningsUntilAnswered()
    {
        // Day 9 is a Tuesday.
        var day = CreateDay(9);
        Assert.False(Bar.IsPhoneRinging(day, _seen));

        day.OpenShop();
        while (!day.IsOver)
            day.Advance(60);

        Assert.True(Bar.IsPhoneRinging(day, _seen));
        _seen.Add(Bar.PhoneDialogue);
        Assert.False(Bar.IsPhoneRinging(day, _seen));
        Assert.Equal("agneta_phone", _library.FindSpecial("Agneta", new HashSet<string> { Bar.PhoneDialogue })!.Id);
    }
}
