using RepairGame.Core.Town;

namespace RepairGame.Core.Dialogues;

/// <summary>Where and when someone starts talking: at the counter, when the player meets them in town, or when they come for an errand.
/// Special goes before everything else they have to say in town. LongTable is only said on that evening.</summary>
public enum DialogueMoment
{
    NewJob,
    PickupReady,
    Town,
    Errand,
    Special,
    LongTable
}

/// <param name="Id">Stable id, stored in saves. Never rename it once the game is out.</param>
/// <param name="Customer">The person who starts this dialogue. Null if the game starts it.</param>
/// <param name="When">When the customer starts it. Needed if there is a customer.</param>
/// <param name="MinFriendship">The customer only says this to someone they like at least this much.</param>
/// <param name="Repeat">Small talk that can come back, used when the customer has nothing new to say.</param>
/// <param name="Requires">Id of a dialogue the player must have had first.</param>
/// <param name="Place">Only said here, for people who are in different places from day to day. Null means anywhere.</param>
/// <param name="Note">A message for the player when the dialogue is over.</param>
public record Dialogue(
    string Id,
    IReadOnlyList<DialogueLine> Lines,
    string? Customer = null,
    DialogueMoment? When = null,
    int MinFriendship = 0,
    bool Repeat = false,
    string? Note = null,
    string? Requires = null,
    TownPlace? Place = null);

/// <param name="Speaker">The name shown in the box. It also decides which portrait is used.</param>
/// <param name="Choices">Answers the player picks from, or null if the speaker just goes on.</param>
public record DialogueLine(string Speaker, string Text, IReadOnlyList<DialogueChoice>? Choices = null);

/// <param name="Text">What the player says.</param>
/// <param name="Reply">What the speaker answers.</param>
/// <param name="Friendship">How much the speaker likes the answer.</param>
public record DialogueChoice(string Text, string Reply, int Friendship = 0);
