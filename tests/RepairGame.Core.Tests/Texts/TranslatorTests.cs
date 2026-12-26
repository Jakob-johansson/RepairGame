using RepairGame.Core.Texts;

namespace RepairGame.Core.Tests.Texts;

public class TranslatorTests
{
    private readonly Translator _translator = new(new Dictionary<string, string>
    {
        ["Hello."] = "Hej.",
        ["Close"] = "Stäng",
        ["Today"] = "I dag",
        ["battery"] = "batteri",
        ["the battery"] = "batteriet",
        ["screen"] = "skärm",
        ["the screen"] = "skärmen",
        ["power chip"] = "strömchip",
        ["the power chip"] = "strömchippet",
        ["The {0} is out."] = "{0:The} är ute.",
        ["No new {0}."] = "{0?Ingen ny|Inget nytt} {0}.",
        ["The {0} chip is loose."] = "{0:Chip} är löst.",
        ["{0} and {1}"] = "{0} och {1}",
        ["{0}'s {1} is ready"] = "{0:s} {1} är klar",
        ["Pick up {0}"] = "Hämta {0:low}",
        ["It's raining. Stay inside."] = "Det regnar. Stanna inne.",
        ["Good morning, {name}!"] = "God morgon, {name}!"
    });

    [Theory]
    [InlineData("Hello.", "Hej.")]
    [InlineData(" Hello.", " Hej.")]
    [InlineData("CLOSE", "STÄNG")]
    [InlineData("[E] Close", "[E] Stäng")]
    [InlineData("Today (16:30)", "I dag (16:30)")]
    [InlineData("Close\n+510 kr", "Stäng\n+510 kr")]
    [InlineData("[color=#fff]Close[/color] 3", "[color=#fff]Stäng[/color] 3")]
    [InlineData("Good morning, Alex!", "God morgon, Alex!")]
    public void Find_KnownText_IsTranslatedWithWhatIsAroundIt(string english, string swedish) =>
        Assert.Equal(swedish, _translator.Find(english));

    [Theory]
    [InlineData("The battery is out.", "Batteriet är ute.")]
    [InlineData("No new battery.", "Inget nytt batteri.")]
    [InlineData("No new screen.", "Ingen ny skärm.")]
    [InlineData("The power chip is loose.", "Strömchippet är löst.")]
    [InlineData("Lisa's Qelvo 3 is ready", "Lisas Qelvo 3 är klar")]
    [InlineData("Nils's Qelvo 3 is ready", "Nils Qelvo 3 är klar")]
    [InlineData("Pick up Close", "Hämta stäng")]
    [InlineData("Pick up Lisa", "Hämta Lisa")]
    public void Find_TextWithHoles_BendsTheWords(string english, string swedish) =>
        Assert.Equal(swedish, _translator.Find(english));

    [Fact]
    public void Find_SeveralSentences_AreTranslatedOneByOne() =>
        Assert.Equal("Hej. Det regnar. Stanna inne. Batteriet är ute.", _translator.Find("Hello. It's raining. Stay inside. The battery is out."));

    [Fact]
    public void Find_ShortPatternThatOnlyHappensToFit_IsNotUsed()
    {
        Assert.Null(_translator.Find("The port feels loose and wobbly"));
        Assert.Equal("Lisa och batteri", _translator.Find("Lisa and battery"));
    }

    [Fact]
    public void Translate_UnknownText_StaysTheSame()
    {
        Assert.Equal("Something else entirely", _translator.Translate("Something else entirely"));
        Assert.False(_translator.Knows("Something else entirely"));
        Assert.True(_translator.Knows("Qelvo 4 Pro, 829 kr"));
    }
}
