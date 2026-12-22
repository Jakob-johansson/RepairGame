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
public record Dialogue(
    string Id,
    IReadOnlyList<DialogueLine> Lines,
    string? Customer = null,
    DialogueMoment? When = null);

/// <param name="Speaker">The name shown in the box. It also decides which portrait is used.</param>
public record DialogueLine(string Speaker, string Text);
