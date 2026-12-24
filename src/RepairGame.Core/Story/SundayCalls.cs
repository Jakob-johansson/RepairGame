using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;

namespace RepairGame.Core.Story;

/// <summary>Dad calls the flat every Sunday evening. What he wants to talk about depends on what the player has been through.</summary>
public static class SundayCalls
{
    public const string Caller = "Dad";

    public static bool IsTime(WorkDay day) => day.IsOver && Calendar.WeekdayOf(day.DayNumber) == DayOfWeek.Sunday;

    /// <summary>What he says tonight, or null if it isn't time. A call that was missed comes back the next Sunday.</summary>
    public static Dialogue? Find(DialogueLibrary library, WorkDay day, IReadOnlySet<string> seen) =>
        IsTime(day) ? library.FindUnlocked(Caller, DialogueMoment.Call, seen, day.DayNumber / 7) : null;
}
