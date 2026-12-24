using System.Text.Json;
using System.Text.Json.Serialization;

using RepairGame.Core.Town;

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

        if (All.FirstOrDefault(d => d.Requires is { } id && All.All(o => o.Id != id)) is { } lost)
            throw new ArgumentException($"Dialogue '{lost.Id}' requires '{lost.Requires}', which doesn't exist.", nameof(dialogues));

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
    /// <param name="variation">Picks between several pieces of small talk. The day number gives a new one each day.</param>
    /// <param name="place">Where the player meets them, or null when it doesn't matter.</param>
    public Dialogue? FindForCustomer(
        string customer, DialogueMoment moment, IReadOnlySet<string> seenIds, int friendship = 0, int variation = 0,
        TownPlace? place = null)
    {
        var story = All.FirstOrDefault(d => d.Customer == customer && !d.Repeat && IsEveryday(d) && !seenIds.Contains(d.Id));

        if (story?.When == moment && friendship >= story.MinFriendship && IsUnlocked(story, seenIds) && FitsPlace(story, place))
            return story;

        var smallTalk = All
            .Where(d => d.Customer == customer && d.Repeat && d.When == moment && IsUnlocked(d, seenIds) && FitsPlace(d, place))
            .ToList();

        // Small talk that had to be unlocked replaces what they said before.
        if (smallTalk.Any(d => d.Requires is not null))
            smallTalk.RemoveAll(d => d.Requires is null);

        return smallTalk.Count > 0 ? smallTalk[variation % smallTalk.Count] : null;
    }

    /// <summary>
    /// Something out of the ordinary, or null. It doesn't wait for the person's own story, and doesn't hold it up either.
    /// But nobody brings up such things before they have introduced themselves.
    /// </summary>
    public Dialogue? FindSpecial(string customer, IReadOnlySet<string> seenIds)
    {
        var introduction = All.FirstOrDefault(d =>
            d is { When: DialogueMoment.Town, Repeat: false, Requires: null } && d.Customer == customer);

        return introduction is not null && !seenIds.Contains(introduction.Id)
            ? null
            : All.FirstOrDefault(d => d.Customer == customer && d.When == DialogueMoment.Special
                && !seenIds.Contains(d.Id) && IsUnlocked(d, seenIds));
    }

    private static bool IsEveryday(Dialogue dialogue) =>
        dialogue.When is not (DialogueMoment.Special or DialogueMoment.LongTable);

    private static bool FitsPlace(Dialogue dialogue, TownPlace? place) =>
        dialogue.Place is null || dialogue.Place == place;

    private static bool IsUnlocked(Dialogue dialogue, IReadOnlySet<string> seenIds) =>
        dialogue.Requires is null || seenIds.Contains(dialogue.Requires);

    /// <summary>A dialogue the game starts by itself, or null if it's missing or already seen.</summary>
    public Dialogue? FindById(string id, IReadOnlySet<string> seenIds) =>
        seenIds.Contains(id) ? null : All.FirstOrDefault(d => d.Id == id);
}
