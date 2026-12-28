using RepairGame.Core.Days;
using RepairGame.Core.Story;

namespace RepairGame.Core.Town;

/// <summary>Emelie's cafe on Main Street. A thermos of her coffee keeps the queue in a good mood.</summary>
public static class Cafe
{
    public const string OwnerName = "Emelie";
    public const int OpensOnDay = 3;
    public const int CoffeePrice = 40;

    /// <summary>How much longer customers wait on a day with coffee on the counter.</summary>
    public const double PatienceMultiplier = 1.25;

    public static bool IsOpen(WorkDay day) => day.DayNumber >= OpensOnDay && TownHours.CanGoOut(day) && !YearEnd.IsLastEvening(day);

    /// <summary>The regular who sits by the window right now, or null.</summary>
    public static string? Guest(WorkDay day) =>
        Townspeople.FindAt(TownPlace.Cafe, day.DayNumber, TownHours.IsEvening(day));
}

/// <summary>Ralf's bar. Evenings only, with a quiz on Fridays.</summary>
public static class Bar
{
    public const string OwnerName = "Ralf";

    /// <summary>The first Friday, so the first visit is a quiz night.</summary>
    public const int OpensOnDay = 5;

    public static bool IsOpen(WorkDay day) => day.DayNumber >= OpensOnDay && TownHours.IsEvening(day) && !YearEnd.IsLastEvening(day);

    public const string PhoneDialogue = "bar_phone";
    private const int PhoneRingsFromDay = 9;

    /// <summary>The phone somebody left behind. It rings every Tuesday, until somebody answers.</summary>
    public static bool IsPhoneRinging(WorkDay day, IReadOnlySet<string> seenDialogues) =>
        IsOpen(day) && day.DayNumber >= PhoneRingsFromDay
        && Calendar.WeekdayOf(day.DayNumber) == DayOfWeek.Tuesday && !seenDialogues.Contains(PhoneDialogue);

    public static bool IsQuizNight(WorkDay day) =>
        IsOpen(day) && Calendar.WeekdayOf(day.DayNumber) == DayOfWeek.Friday;

    public static string? Guest(WorkDay day) =>
        Townspeople.FindAt(TownPlace.Bar, day.DayNumber, TownHours.IsEvening(day));
}

/// <summary>The path along the lake, behind the gate on Main Street.</summary>
public static class Park
{
    public const int OpensOnDay = 2;

    private static readonly string[] Thoughts =
    [
        "You sit down for a while. The ducks are arguing about bread. Nobody has any bread.",
        "The water is completely still. For once, nothing here needs to be repaired.",
        "Somewhere across the lake a phone is ringing. It's not your problem until tomorrow.",
        "You count the lights on the other side. You get eleven, then twelve, then eleven again.",
        "A duck looks at you like you owe it money."
    ];

    public static bool IsOpen(WorkDay day) => day.DayNumber >= OpensOnDay && TownHours.CanGoOut(day);

    /// <summary>What the player thinks about on the bench. A new thought each day.</summary>
    public static string ThoughtOnTheBench(int dayNumber) => Thoughts[dayNumber % Thoughts.Length];
}
