using RepairGame.Core.Dialogues;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class TownspeopleTests
{
    // Four weeks have both sunny and rainy days.
    private static readonly IEnumerable<(int Day, bool IsEvening)> Month =
        Enumerable.Range(1, 28).SelectMany(day => new[] { (day, false), (day, true) });

    private readonly DialogueLibrary _library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));

    [Fact]
    public void NobodySharesAPlace()
    {
        foreach (var (day, isEvening) in Month)
        {
            var places = Townspeople.Names
                .Select(p => Townspeople.WhereIs(p, day, isEvening))
                .Where(p => p != TownPlace.Home)
                .ToList();

            Assert.Equal(places.Distinct(), places);
        }
    }

    [Fact]
    public void CafeAndBar_AlwaysHaveAGuest()
    {
        foreach (var (day, isEvening) in Month)
        {
            Assert.NotNull(Townspeople.FindAt(TownPlace.Cafe, day, isEvening));

            // The bar only opens in the evening.
            Assert.Equal(isEvening, Townspeople.FindAt(TownPlace.Bar, day, isEvening) is not null);
        }
    }

    [Fact]
    public void Lisa_TakesTheBusOnMondayMorning()
    {
        Assert.Equal(TownPlace.BusStop, Townspeople.WhereIs("Lisa", 1, isEvening: false));
        Assert.Equal(TownPlace.BusStop, Townspeople.WhereIs("Lisa", 8, isEvening: false));
        Assert.Equal("Lisa", Townspeople.FindAt(TownPlace.BusStop, 1, isEvening: false));
    }

    [Fact]
    public void Rain_SendsPeopleHomeFromTheParkButNotFromTheCafe()
    {
        // Day 4 is a rainy Thursday. Agneta would have been in the park.
        Assert.Equal(TownPlace.Home, Townspeople.WhereIs("Agneta", Weather.FirstRainyDay, isEvening: false));
        Assert.Equal(TownPlace.Cafe, Townspeople.WhereIs("Agneta", Weather.FirstRainyDay, isEvening: true));
    }

    [Fact]
    public void EverybodyHasSomethingToSay_WhereverTheyAre()
    {
        foreach (var (day, isEvening) in Month)
            foreach (var person in Townspeople.Names)
            {
                var place = Townspeople.WhereIs(person, day, isEvening);
                if (place == TownPlace.Home)
                    continue;

                var dialogue = _library.FindForCustomer(
                    person, DialogueMoment.Town, new HashSet<string>(), variation: day, place: place);

                Assert.True(dialogue is not null, $"{person} is silent at {place} on day {day}.");
                Assert.True(dialogue.Place is null || dialogue.Place == place);
            }
    }

    [Theory]
    [InlineData("Agneta", "errand_agneta", "agneta_screen")]
    [InlineData("Lisa", "errand_lisa", "lisa_sticker")]
    [InlineData("Mehmet", "errand_mehmet", "mehmet_song")]
    [InlineData("Kevin", "errand_kevin", "kevin_case")]
    public void AfterAnErrand_TheyTellHowItWent(string person, string errand, string followUp)
    {
        // The errand itself must still come first.
        Assert.Equal(errand, _library.FindForCustomer(person, DialogueMoment.Errand, new HashSet<string>())!.Id);

        var seen = new HashSet<string> { errand };
        Assert.Equal(followUp, _library.FindForCustomer(person, DialogueMoment.Town, seen, place: TownPlace.Cafe)!.Id);
    }

    [Fact]
    public void RalfsFirstWords_AreSavedForTheBar()
    {
        var seen = new HashSet<string>();

        Assert.NotEqual("ralf_first", _library.FindForCustomer("Ralf", DialogueMoment.Town, seen, place: TownPlace.Park)!.Id);
        Assert.Equal("ralf_first", _library.FindForCustomer("Ralf", DialogueMoment.Town, seen, place: TownPlace.Bar)!.Id);
    }
}
