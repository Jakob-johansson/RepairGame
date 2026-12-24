using System.Text.Json;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Town;
using RepairGame.Core.Story;

namespace RepairGame.Core.Tests.Dialogues;

public class DialogueTests
{
    private static Dialogue Create(
        string id, string customer = "Inga", int lines = 2, DialogueMoment when = DialogueMoment.NewJob) =>
        new(id, Enumerable.Range(1, lines).Select(i => new DialogueLine(customer, $"Line {i}")).ToList(), customer, when);

    [Fact]
    public void Runner_GoesThroughTheLinesInOrder()
    {
        var runner = new DialogueRunner(Create("a"));

        Assert.Equal("Line 1", runner.CurrentLine.Text);
        Assert.False(runner.IsLastLine);

        runner.Advance();
        Assert.Equal("Line 2", runner.CurrentLine.Text);
        Assert.True(runner.IsLastLine);

        runner.Advance();
        Assert.True(runner.IsFinished);
    }

    [Fact]
    public void FinishedRunner_CannotContinue()
    {
        var runner = new DialogueRunner(Create("a", lines: 1));
        runner.Advance();

        Assert.Throws<InvalidOperationException>(() => runner.CurrentLine);
        Assert.Throws<InvalidOperationException>(runner.Advance);
    }

    [Fact]
    public void CustomerDialogues_ComeInOrderAndAtTheRightMoment()
    {
        var library = new DialogueLibrary(new[]
        {
            Create("kevin", "Kevin"), Create("first"), Create("second", when: DialogueMoment.PickupReady)
        });
        string? Find(DialogueMoment moment, params string[] seen) =>
            library.FindForCustomer("Inga", moment, seen.ToHashSet())?.Id;

        Assert.Equal("first", Find(DialogueMoment.NewJob));
        Assert.Null(Find(DialogueMoment.PickupReady));
        Assert.Equal("second", Find(DialogueMoment.PickupReady, "first"));
        Assert.Null(Find(DialogueMoment.NewJob, "first"));
        Assert.Null(Find(DialogueMoment.PickupReady, "first", "second"));
    }

    [Fact]
    public void Choice_GivesAReplyBeforeTheDialogueGoesOn()
    {
        var question = new DialogueLine("Inga", "Bun?", new[] { new DialogueChoice("Yes", "Good!", 2), new DialogueChoice("No", "Oh.") });
        var runner = new DialogueRunner(new Dialogue("a", new[] { new DialogueLine("Inga", "Hi"), question, new DialogueLine("Inga", "Bye") }));

        runner.Skip();
        Assert.Equal("Bun?", runner.CurrentLine.Text);
        Assert.Throws<InvalidOperationException>(runner.Advance);

        Assert.Equal(2, runner.Choose(0).Friendship);
        Assert.Equal("Good!", runner.CurrentLine.Text);
        Assert.False(runner.IsWaitingForChoice);

        runner.Advance();
        Assert.Equal("Bye", runner.CurrentLine.Text);
        runner.Skip();
        Assert.True(runner.IsFinished);
    }

    [Fact]
    public void FriendsOnlyDialogue_IsReplacedBySmallTalkUntilTheyAreFriends()
    {
        var library = new DialogueLibrary(new[] { Create("secret") with { MinFriendship = 3 }, Create("chat") with { Repeat = true } });
        var nothing = new HashSet<string>();

        Assert.Equal("chat", library.FindForCustomer("Inga", DialogueMoment.NewJob, nothing, friendship: 2)?.Id);
        Assert.Equal("secret", library.FindForCustomer("Inga", DialogueMoment.NewJob, nothing, friendship: 3)?.Id);
        Assert.Equal("chat", library.FindForCustomer("Inga", DialogueMoment.NewJob, new HashSet<string> { "secret" }, 3)?.Id);
    }

    [Fact]
    public void FindById_SkipsSeenDialogues()
    {
        var library = new DialogueLibrary(new[] { Create("a") });

        Assert.NotNull(library.FindById("a", new HashSet<string>()));
        Assert.Null(library.FindById("a", new HashSet<string> { "a" }));
        Assert.Null(library.FindById("missing", new HashSet<string>()));
    }

    [Fact]
    public void Library_RejectsEmptyAndDuplicateDialogues()
    {
        Assert.Throws<ArgumentException>(() => new DialogueLibrary(new[] { Create("a", lines: 0) }));
        Assert.Throws<ArgumentException>(() => new DialogueLibrary(new[] { Create("a"), Create("a") }));
        Assert.Throws<ArgumentException>(() => new DialogueLibrary(new[] { Create("a") with { When = null } }));
    }

    [Fact]
    public void SmallTalkAboutTheWeather_MatchesTheWeather()
    {
        var library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));
        for (var day = 1; day <= Seasons.DaysPerYear; day++)
        {
            var isRaining = Weather.IsRainy(day);
            var text = string.Join(" ", library
                .FindForCustomer(SuneShop.OwnerName, DialogueMoment.Town, new HashSet<string>(), variation: day, isRaining: isRaining)!
                .Lines.Select(l => l.Text));
            Assert.Contains(isRaining ? "it's raining" : "isn't raining", text);
        }
    }

    [Fact]
    public void StoryThatWaitsForTheWeather_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new DialogueLibrary(
            [new Dialogue("a", [new DialogueLine("Sune", "Rain!")], "Sune", DialogueMoment.Town, Rain: true)]));

    [Fact]
    public void FromJson_RejectsMissingFields()
    {
        Assert.Throws<JsonException>(() => DialogueLibrary.FromJson("""[{ "Id": "a" }]"""));
    }

    // Reads the game's real file, so a typo there fails in CI instead of in the game.
    [Fact]
    public void GameDialogueFile_IsValid()
    {
        var library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));

        var ids = library.All.Select(d => d.Id).ToList();

        // The code asks for these by name.
        Assert.Contains("tutorial_intro", ids);
        Assert.Contains("tutorial_bench", ids);
        Assert.Contains(library.All, d => d.Id == IngaStory.PickupDialogue && d.Customer == IngaStory.CustomerName);

        // Longer lines don't fit in the box.
        var lines = library.All.SelectMany(d => d.Lines).ToList();
        var choices = lines.SelectMany(l => l.Choices ?? []).ToList();
        Assert.All(lines.Select(l => l.Text).Concat(choices.Select(c => c.Reply)), text => Assert.InRange(text.Length, 1, 150));
        Assert.All(choices, c => Assert.InRange(c.Text.Length, 1, 50));

        // The pixel font lacks some letters, like long dashes and a proper é.
        Assert.All(lines.Select(l => l.Text).Concat(choices.Select(c => c.Text + c.Reply)), text => Assert.All(text, c => Assert.True(char.IsAscii(c), text)));
        Assert.All(lines, l => Assert.InRange(l.Choices?.Count ?? 0, 0, 3));
    }
}
