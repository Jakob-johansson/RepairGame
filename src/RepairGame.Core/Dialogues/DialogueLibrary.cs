using System.Text.Json;
using System.Text.Json.Serialization;

namespace RepairGame.Core.Dialogues;

/// <summary>All dialogues in the game, read from a data file.</summary>
public class DialogueLibrary
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public IReadOnlyList<Dialogue> All { get; }

    public DialogueLibrary(IEnumerable<Dialogue> dialogues)
    {
        All = dialogues.ToList();

        if (All.FirstOrDefault(d => d.Lines.Count == 0) is { } empty)
            throw new ArgumentException($"Dialogue '{empty.Id}' has no lines.", nameof(dialogues));

        if (All.FirstOrDefault(d => d.Customer is null != d.When is null) is { } halfDone)
            throw new ArgumentException($"Dialogue '{halfDone.Id}' needs both Customer and When, or neither.", nameof(dialogues));

        if (All.GroupBy(d => d.Id).FirstOrDefault(g => g.Count() > 1) is { } duplicate)
            throw new ArgumentException($"Dialogue id '{duplicate.Key}' is used twice.", nameof(dialogues));
    }

    public static DialogueLibrary FromJson(string json) =>
        new(JsonSerializer.Deserialize<List<Dialogue>>(json, Options)
            ?? throw new JsonException("The dialogue file is empty."));

    /// <summary>
    /// The customer's next dialogue, or null if they have nothing to say right now.
    /// Story dialogues come in file order, so a later one never plays before an earlier one.
    /// When the next one doesn't fit yet, the customer falls back to small talk.
    /// </summary>
    public Dialogue? FindForCustomer(
        string customer, DialogueMoment moment, IReadOnlySet<string> seenIds, int friendship = 0)
    {
        var story = All.FirstOrDefault(d => d.Customer == customer && !d.Repeat && !seenIds.Contains(d.Id));

        return story?.When == moment && friendship >= story.MinFriendship
            ? story
            : All.FirstOrDefault(d => d.Customer == customer && d.Repeat && d.When == moment);
    }

    /// <summary>A dialogue the game starts by itself, or null if it's missing or already seen.</summary>
    public Dialogue? FindById(string id, IReadOnlySet<string> seenIds) =>
        seenIds.Contains(id) ? null : All.FirstOrDefault(d => d.Id == id);
}
