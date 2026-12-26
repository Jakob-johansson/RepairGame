using System.Text.RegularExpressions;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Player;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Player;

public class PlayerProfileTests
{
    [Theory]
    [InlineData("  Robin ", "Robin")]
    [InlineData("Anna   Karin", "Anna Karin")]
    [InlineData("", "Alex")]
    [InlineData("   ", "Alex")]
    [InlineData(null, "Alex")]
    [InlineData("Bartholomew the Third", "Bartholomew")]
    public void CleanName_FitsOnTheScreenAndIsNeverEmpty(string? typed, string expected) =>
        Assert.Equal(expected, PlayerProfile.CleanName(typed));

    [Theory]
    [InlineData(Gender.Man, "Hi Kim, Jakob's son!")]
    [InlineData(Gender.Woman, "Hi Kim, Jakob's daughter!")]
    [InlineData(Gender.Neither, "Hi Kim, Jakob's kid!")]
    public void FillIn_PutsThePlayerIntoTheText(Gender gender, string expected) =>
        Assert.Equal(expected, new PlayerProfile("Kim", gender).FillIn("Hi {name}, Jakob's {child}!"));

    [Fact]
    public void DefaultColors_CanBeChosenAgain()
    {
        var player = new PlayerProfile();

        AssertIsInWardrobe(player);
    }

    [Fact]
    public void Surprise_KeepsNameAndGender_AndOnlyUsesTheWardrobe()
    {
        var random = new Random(1);
        for (var i = 0; i < 200; i++)
        {
            var before = new PlayerProfile("Kim", (Gender)(i % 3));

            var after = Wardrobe.Surprise(before, random);

            Assert.Equal(("Kim", before.Gender), (after.Name, after.Gender));
            AssertIsInWardrobe(after);
        }
    }

    [Fact]
    public void Save_RemembersThePlayer()
    {
        var workshop = CreateWorkshop();
        workshop.Player = Wardrobe.Surprise(new PlayerProfile("Kim", Gender.Woman), new Random(4));

        var save = SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 6, 0)));

        Assert.Equal(workshop.Player, SaveGameMapper.RestoreWorkshop(save, PriceList.Default()).Player);
        Assert.Equal(new SaveSummary(workshop.Player, 7, 750), SaveSummary.Of(save));
    }

    [Fact]
    public void Save_FromBeforeThePlayerHadAName_StillLoads()
    {
        var save = SaveGameMapper.Capture(CreateWorkshop(), 1, 0) with { Player = null };

        Assert.Equal(new PlayerProfile(), SaveGameMapper.RestoreWorkshop(save, PriceList.Default()).Player);
        Assert.Equal(new PlayerProfile(), SaveSummary.Of(save).Player);
    }

    [Fact]
    public void Save_CanBeMadeBeforeTheFirstDay()
    {
        var save = SaveGameMapper.Capture(CreateWorkshop(), 0, 0);

        Assert.Equal(1, SaveSummary.Of(SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(save))).Day);
    }

    [Fact]
    public void Load_TheUsualFigureFromBefore_GetsItsNewColors()
    {
        var before = new PlayerProfile("Robin", HairColor: "#54362f", SkinColor: "#e6a578", TopColor: "#33323f", PantsColor: "#38498a", ShoeColor: "#bcb8c2");
        var chosen = before with { TopColor = "#4c7454" };

        Assert.Equal(new PlayerProfile("Robin"), Wardrobe.Renew(before));
        Assert.Equal(chosen, Wardrobe.Renew(chosen));
        AssertIsInWardrobe(new PlayerProfile());
    }

    [Fact]
    public void Dialogues_OnlyUseWordsThatCanBeFilledIn()
    {
        var text = File.ReadAllText("dialogue.json");
        var words = Regex.Matches(text, @"\{(\w+)\}").Select(m => m.Groups[1].Value).Distinct();

        // The journal is a key on the keyboard, and the game fills it in (Keys.cs).
        Assert.Equal(["child", "journal", "name"], words.Order());
        Assert.NotEmpty(DialogueLibrary.FromJson(text).All);
    }

    private static Workshop CreateWorkshop() => new(new Wallet(750), PriceList.Default());

    private static void AssertIsInWardrobe(PlayerProfile player)
    {
        Assert.Contains(player.HairColor, Wardrobe.HairColors);
        Assert.Contains(player.SkinColor, Wardrobe.SkinColors);
        Assert.Contains(player.TopColor, Wardrobe.TopColors);
        Assert.Contains(player.PantsColor, Wardrobe.PantsColors);
        Assert.Contains(player.ShoeColor, Wardrobe.ShoeColors);
        Assert.Contains(player.HatColor, Wardrobe.HatColors);
    }
}
