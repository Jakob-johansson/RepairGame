namespace RepairGame.Core.Dialogues;

/// <summary>When a customer says something at the counter.</summary>
public enum DialogueMoment
{
    NewJob,
    PickupReady
}

/// <param name="Id">Stable id, stored in saves. Never rename it once the game is out.</param>
/// <param name="Customer">The customer who starts this dialogue at the counter. Null if the game starts it.</param>
/// <param name="When">When the customer starts it. Needed if there is a customer.</param>
/// <param name="MinFriendship">The customer only says this to someone they like at least this much.</param>
/// <param name="Repeat">Small talk that can come back, used when the customer has nothing new to say.</param>
/// <param name="Note">A message for the player when the dialogue is over.</param>
public record Dialogue(
    string Id,
    IReadOnlyList<DialogueLine> Lines,
    string? Customer = null,
    DialogueMoment? When = null,
    int MinFriendship = 0,
    bool Repeat = false,
    string? Note = null);

/// <param name="Speaker">The name shown in the box. It also decides which portrait is used.</param>
/// <param name="Choices">Answers the player picks from, or null if the speaker just goes on.</param>
public record DialogueLine(string Speaker, string Text, IReadOnlyList<DialogueChoice>? Choices = null);

/// <param name="Text">What the player says.</param>
/// <param name="Reply">What the speaker answers.</param>
/// <param name="Friendship">How much the speaker likes the answer.</param>
public record DialogueChoice(string Text, string Reply, int Friendship = 0);
