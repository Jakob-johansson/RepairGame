using RepairGame.Core.Days;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Story;

/// <summary>
/// The long goal when the shop itself is finished: an evening a week where young people learn to repair.
/// It earns nothing. It's built in three steps under Shop upgrades, and the evenings are dialogues with <c>When: Youth</c>.
/// </summary>
public static class YouthWorkshop
{
    public const DayOfWeek Evening = DayOfWeek.Wednesday;
    public const int ReputationPerEvening = 2;
    public const string HostName = "Yasmin";

    /// <summary>The ones who come every week.</summary>
    public static IReadOnlyList<string> Members { get; } = ["Yasmin", "Elliot", "Linnea"];

    public static bool IsOpen(Workshop workshop) => workshop.Upgrades.Has(UpgradeType.YouthDoors);

    public static bool IsEvening(WorkDay day, Workshop workshop) =>
        IsOpen(workshop) && day.IsOver && Calendar.WeekdayOf(day.DayNumber) == Evening;

    /// <summary>They are here, and the player hasn't spent the evening with them yet.</summary>
    public static bool IsWaiting(WorkDay day, Workshop workshop) =>
        IsEvening(day, workshop) && workshop.LastYouthDay != day.DayNumber;

    public static void FinishEvening(WorkDay day, Workshop workshop)
    {
        if (!IsWaiting(day, workshop))
            throw new InvalidOperationException("Nobody is here for the workshop tonight.");

        var isFirst = workshop.LastYouthDay == 0;
        workshop.LastYouthDay = day.DayNumber;
        workshop.YouthEvenings++;
        workshop.Reputation.RecordGoodDeed(ReputationPerEvening);
        workshop.Diary.Remember(isFirst ? "The first evening with the youth workshop!" : "An evening with the youth workshop.");
        if (isFirst)
            workshop.AddKeepsake("youth_sign");
    }
}
