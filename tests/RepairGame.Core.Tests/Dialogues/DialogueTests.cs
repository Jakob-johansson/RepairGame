using System.Text.Json;
using RepairGame.Core.Dialogues;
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
        Assert.All(library.All.SelectMany(d => d.Lines), line => Assert.InRange(line.Text.Length, 1, 150));
    }
}
