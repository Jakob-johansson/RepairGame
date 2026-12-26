using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class TownTests
{
    private readonly Workshop _workshop = new(new Wallet(1000), PriceList.Default());
    private readonly DialogueLibrary _library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));

    private WorkDay CreateDay(int number)
    {
        var random = new Random(1);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private WorkDay CreateEvening(int number)
    {
        var day = CreateDay(number);
        day.OpenShop();
        while (!day.IsOver)
            day.Advance(1);
        return day;
    }

    [Theory]
    [InlineData(1, DayOfWeek.Monday)]
    [InlineData(6, DayOfWeek.Saturday)]
    [InlineData(7, DayOfWeek.Sunday)]
    [InlineData(8, DayOfWeek.Monday)]
    public void FirstDay_IsAMonday(int day, DayOfWeek expected) =>
        Assert.Equal(expected, Calendar.WeekdayOf(day));

    [Fact]
    public void Town_IsOpenBeforeAndAfterWork()
    {
        var day = CreateDay(1);
        Assert.True(TownHours.CanGoOut(day));

        day.OpenShop();
        Assert.False(TownHours.CanGoOut(day));

        while (!day.IsOver)
            day.Advance(1);
        Assert.True(TownHours.CanGoOut(day));
    }

    [Fact]
    public void Sune_IsOnlyInOnCertainEvenings()
    {
        var openDays = Enumerable.Range(1, 7).Where(d => SuneShop.IsOpen(CreateEvening(d)));

        Assert.Equal(new[] { 2, 4, 6 }, openDays);
        Assert.False(SuneShop.IsOpen(CreateDay(2)));
    }

    [Fact]
    public void Inga_IsNotInTwoPlacesAtOnce()
    {
        var seen = new HashSet<string>();
        Assert.False(IngaStory.IsInTown(CreateEvening(1), _workshop, seen));

        // She has introduced herself, and got her phone back on day 1.
        seen.Add(IngaStory.FirstVisitDialogue);
        seen.Add(IngaStory.PickupDialogue);
        _workshop.Relationships.RecordPickup(IngaStory.CustomerName, 1);

        Assert.True(IngaStory.IsInTown(CreateEvening(1), _workshop, seen));
        Assert.True(IngaStory.IsInTown(CreateDay(2), _workshop, seen));
        Assert.False(IngaStory.IsInTown(CreateDay(3), _workshop, seen));
    }

    [Fact]
    public void Sune_OnlyTalksPhonesAfterIngasTip()
    {
        var seen = new HashSet<string>();
        string? Talk() => _library.FindForCustomer(SuneShop.OwnerName, DialogueMoment.Town, seen)?.Id;

        Assert.Equal("sune_umbrellas", Talk());

        seen.Add(IngaStory.SellerDialogue);
        Assert.Equal("sune_first_meeting", Talk());

        seen.Add("sune_first_meeting");
        Assert.StartsWith("sune_business", Talk());
    }

    [Fact]
    public void Inga_HasSomethingNewToSayEachDay()
    {
        var talks = Enumerable.Range(1, 3).Select(day =>
            _library.FindForCustomer(IngaStory.CustomerName, DialogueMoment.Town, new HashSet<string>(), 0, day)?.Id);

        Assert.Equal(3, talks.Distinct().Count());
    }

    [Fact]
    public void NoticeBoard_AlwaysSaysWhenSuneIsIn()
    {
        for (var day = 1; day <= 10; day++)
        {
            var notices = NoticeBoard.ForDay(day);
            Assert.Contains("Tuesday, Thursday and Saturday", notices[0].Text);
            Assert.Equal(3, notices.Distinct().Count());
        }
    }

    [Fact]
    public void NoticeBoard_KnowsWhenTheCatsHaveMovedIn()
    {
        for (var day = 1; day <= 56; day++)
            Assert.DoesNotContain(NoticeBoard.ForDay(day, areCatsHome: true), n => n.Text.Contains("belong to nobody"));
    }

    [Fact]
    public void MorningNews_SaysWhenTheFleaMarketIsOpen()
    {
        foreach (var number in Enumerable.Range(2, 40))
        {
            var day = CreateDay(number);
            var isInNews = MorningNews.List(day, _workshop, new HashSet<string>()).Any(n => n.Text.Contains("flea market"));
            Assert.Equal(FleaMarket.IsOpen(day), isInNews);
        }
    }
}
