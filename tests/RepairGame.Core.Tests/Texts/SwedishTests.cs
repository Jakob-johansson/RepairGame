using System.Text.RegularExpressions;
using RepairGame.Core.Apps;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Texts;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Texts;

/// <summary>A new text in the game needs a line in game/assets/texts too. These tests say which one is missing.</summary>
public partial class SwedishTests
{
    private static readonly Translator Swedish = Translator.FromJson(File.ReadAllText("sv_dialogue.json"), File.ReadAllText("sv_ui.json"));

    [Fact]
    public void Dialogues_AreAllTranslated()
    {
        var lines = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json")).All.SelectMany(d => d.Lines).ToList();

        AssertKnown(lines.Select(l => l.Text).Concat(lines.SelectMany(l => l.Choices ?? []).SelectMany(c => new[] { c.Text, c.Reply })));
    }

    [Fact]
    public void Journal_IsAllTranslated() =>
        AssertKnown(JournalPage.ListFromJson(File.ReadAllText("journal.json")).SelectMany(p => new[] { p.Title, p.Text }));

    [Fact]
    public void Translations_HaveTheSameHolesAsTheEnglish()
    {
        foreach (var (english, swedish) in Swedish.Texts)
            Assert.True(HolesIn(swedish).IsSubsetOf(HolesIn(english)), $"{english} => {swedish}");

        static HashSet<string> HolesIn(string text) => Translator.Hole().Matches(text).Select(m => m.Groups[1].Value).ToHashSet();
    }

    [Fact]
    public void Translations_OnlyUseLettersThatTheFontHas()
    {
        foreach (var (english, swedish) in Swedish.Texts)
            Assert.False(StrangeLetter().IsMatch(swedish), $"{english} => {swedish}");
    }

    [Fact]
    public void Customers_SayNothingInEnglish()
    {
        var generator = new RepairJobGenerator(new Random(1), PriceList.Default(), 0.1)
        {
            VagueChance = 0.4, GuessChance = 0.5, SeasonalChance = 0.4, MoistureChance = 0.3, AppHelpChance = 0.1, WhiteLieChance = 0.5
        };
        var jobs = Enumerable.Range(0, 4000).Select(i => generator.Generate(offeredModels: DeviceCatalog.All, canNeedAppHelp: true, dayNumber: i % Seasons.DaysPerYear + 1)).ToList();

        AssertKnown(jobs.Select(j => j.Complaint));
    }

    [Fact]
    public void AdsAndOffers_AreTranslated()
    {
        var ads = new UsedAdGenerator(new Random(1));
        var offers = new PhoneOfferGenerator(new Random(1));

        AssertKnown(Enumerable.Range(0, 400).SelectMany(_ => ads.Generate(DeviceCatalog.All)).SelectMany(a => new[] { a.Title, a.Text, a.SellerInfo }));
        AssertKnown(Enumerable.Range(0, 400).SelectMany(_ => offers.GenerateEvening().Concat(offers.GenerateFleaMarket(DeviceCatalog.Phones))).SelectMany(o => new[] { o.Clue, o.FriendClue }));
    }

    [Fact]
    public void Mornings_AreTranslatedTheWholeYear()
    {
        var workshop = new Workshop(new Wallet(5000), PriceList.Default(), new Reputation(50));
        var random = new Random(1);
        var generator = new RepairJobGenerator(random, PriceList.Default());

        AssertKnown(Enumerable.Range(1, Seasons.DaysPerYear)
            .SelectMany(day => MorningNews.List(new WorkDay(day, workshop, generator, random), workshop, new HashSet<string>()))
            .Select(n => n.Text));
    }

    [Fact]
    public void Lists_AreTranslated()
    {
        AssertKnown(PubQuiz.AllQuestions.SelectMany(q => q.Answers.Append(q.Text)));
        AssertKnown(UpgradeCatalog.All.SelectMany(u => new[] { u.Name, u.Description }));
        AssertKnown(Enum.GetValues<ComponentType>().SelectMany(c => new[] { c.Name(), "the " + c.Name() }));
        AssertKnown(Enum.GetValues<DeviceCategory>().SelectMany(c => new[] { c.ToString(), c.Plural() }));
        AssertKnown(AppShop.All.Select(a => a.Description));
        AssertKnown(TownRequests.All.SelectMany(r => new[] { r.Title, r.Text, r.Thanks }).Where(t => t != ""));
        AssertKnown(StreetTalk.All);
        AssertKnown(CatLife.All);
        AssertKnown(Enum.GetValues<MeetingPlace>().SelectMany(p => new[] { p.Describe(), p.DescribeSearch() }));
    }

    private static void AssertKnown(IEnumerable<string> texts) =>
        Assert.Empty(texts.Distinct().Where(t => !Swedish.Knows(t)).Take(20));

    [GeneratedRegex(@"[^\x20-\x7eåäöÅÄÖ\n]")]
    private static partial Regex StrangeLetter();
}
