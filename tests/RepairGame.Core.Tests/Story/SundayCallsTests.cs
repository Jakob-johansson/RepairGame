using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Story;

public class SundayCallsTests
{
    private readonly DialogueLibrary _library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));
    private readonly HashSet<string> _seen = [];

    private static WorkDay CreateDay(int number, Workshop? workshop = null, bool isOver = true)
    {
        var random = new Random(1);
        workshop ??= new Workshop(new Wallet(1000), PriceList.Default());
        var day = new WorkDay(number, workshop, new RepairJobGenerator(random, PriceList.Default()), random);
        if (!isOver)
            return day;

        day.OpenShop();
        while (!day.IsOver)
            day.Advance(1);

        Assert.True(day.IsOver);
        return day;
    }

    [Fact]
    public void Dad_OnlyCallsOnSundayEvenings()
    {
        Assert.NotNull(SundayCalls.Find(_library, CreateDay(7), _seen));
        Assert.Null(SundayCalls.Find(_library, CreateDay(7, isOver: false), _seen));
        Assert.Null(SundayCalls.Find(_library, CreateDay(6), _seen));
    }

    [Fact]
    public void Dad_TalksAboutWhatHasHappened_AndThenAboutSoup()
    {
        var day = CreateDay(14);

        var first = SundayCalls.Find(_library, day, _seen)!;
        Assert.Null(first.Requires);
        _seen.Add(first.Id);

        Assert.True(SundayCalls.Find(_library, day, _seen)!.Repeat);

        _seen.Add(SuneShop.MeetingDialogue);
        Assert.Equal(SuneShop.MeetingDialogue, SundayCalls.Find(_library, day, _seen)!.Requires);
    }

    [Fact]
    public void EveryRequiredDialogue_Exists() =>
        Assert.All(_library.All.Where(d => d.Requires is not null), d => Assert.Contains(_library.All, r => r.Id == d.Requires));

    [Fact]
    public void MorningNews_TellsTheBiggestNewsAndTheDeliveries()
    {
        var workshop = new Workshop(new Wallet(1000), PriceList.Default());

        Assert.Contains("first morning", MorningNews.Describe(CreateDay(1, workshop, false), workshop, _seen));
        Assert.Contains("market square", MorningNews.Describe(CreateDay(MarketDistrict.OpensOnDay, workshop, false), workshop, _seen));

        var fixItFast = MorningNews.Describe(CreateDay(FixItFast.OpensOnDay, workshop, false), workshop, _seen);
        Assert.Contains("FixItFast opens", fixItFast);
        Assert.DoesNotContain("No deliveries", fixItFast);
        Assert.Equal("Good morning! No deliveries today.", MorningNews.Describe(CreateDay(2, workshop, false), workshop, _seen));
    }

    [Fact]
    public void LongTable_ComesBeforeOtherNews()
    {
        var workshop = new Workshop(new Wallet(1000), PriceList.Default()) { LongTableDay = FixItFast.OpensOnDay };

        Assert.Contains("Tonight is the night",
            MorningNews.Describe(CreateDay(FixItFast.OpensOnDay, workshop, false), workshop, _seen));
    }
}
