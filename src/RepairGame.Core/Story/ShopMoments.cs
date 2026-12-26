using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;

namespace RepairGame.Core.Story;

/// <summary>
/// Somebody at the door who doesn't have anything to repair. The player can go there or not, and nobody waits for long.
/// They are dialogues with <c>When: Moment</c>, in the order they stand in the file.
/// </summary>
public static class ShopMoments
{
    public const int FromDay = 7;
    public const int DaysBetween = 3;

    private const int EarliestAt = WorkDay.OpeningTime + 90;
    private const int LatestAt = WorkDay.ClosingTime - 150;
    public const int StaysFor = 90;

    /// <summary>When somebody comes today, or null. It follows from the day, so it's the same after loading.</summary>
    public static int? ArrivalOn(int dayNumber) =>
        dayNumber >= FromDay && dayNumber % DaysBetween == FromDay % DaysBetween
            ? new Random(dayNumber * 3571).Next(EarliestAt, LatestAt)
            : null;

    /// <summary>Who is at the door right now, or null.</summary>
    public static Dialogue? Find(DialogueLibrary library, WorkDay day, IReadOnlySet<string> seen)
    {
        if (!day.HasOpened || day.IsClosed || day.HasHadVisitor || ArrivalOn(day.DayNumber) is not { } minute
            || day.CurrentTime < minute || day.CurrentTime >= minute + StaysFor)
            return null;

        return library.All.FirstOrDefault(d => d.When == DialogueMoment.Moment && !seen.Contains(d.Id)
            && (d.Requires is null || seen.Contains(d.Requires)));
    }
}
