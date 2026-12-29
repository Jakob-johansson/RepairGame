using RepairGame.Core.Town;

namespace RepairGame.Core.Dialogues;

/// <summary>Where and when someone starts talking: at the counter, when the player meets them in town, or when they come for an errand.
/// Special goes before everything else they have to say in town. LongTable is only said on that evening,
/// Return when they get a forgotten phone back, and Call on the phone in the flat.
/// Youth is an evening in the youth workshop, and YearEnd is only said on the last evening of the year.
/// Moment is for somebody at the door of the shop who has nothing to repair, and Story is only found by its id.</summary>
public enum DialogueMoment
{
    NewJob,
    PickupReady,
    Town,
    Errand,
    Special,
    LongTable,
    Return,
    Call,
    Youth,
    YearEnd,
    Moment,
    Story
}

/// <param name="Id">Stable id, stored in saves. Never rename it once the game is out.</param>
/// <param name="Customer">The person who starts this dialogue. Null if the game starts it.</param>
/// <param name="When">When the customer starts it. Needed if there is a customer.</param>
/// <param name="MinFriendship">The customer only says this to someone they like at least this much.</param>
/// <param name="Repeat">Small talk that can come back, used when the customer has nothing new to say.</param>
/// <param name="Requires">Id of a dialogue the player must have had first.</param>
/// <param name="Until">Id of a dialogue that makes this one too late, like an invitation to something that has been.</param>
/// <param name="Place">Only said here, for people who are in different places from day to day. Null means anywhere.</param>
/// <param name="Rain">True for small talk that only fits in the rain, false when it has to be dry. Null fits any weather.</param>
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
    TownPlace? Place = null,
    bool? Rain = null,
    string? Until = null);

/// <param name="Speaker">The name shown in the box. It also decides which portrait is used.</param>
/// <param name="Choices">Answers the player picks from, or null if the speaker just goes on.</param>
public record DialogueLine(string Speaker, string Text, IReadOnlyList<DialogueChoice>? Choices = null);

/// <param name="Text">What the player says.</param>
/// <param name="Reply">What the speaker answers.</param>
/// <param name="Friendship">How much the speaker likes the answer.</param>
public record DialogueChoice(string Text, string Reply, int Friendship = 0);
