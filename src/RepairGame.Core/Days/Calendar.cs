namespace RepairGame.Core.Days;

/// <summary>Turns day numbers into weekdays. Day 1 is a Monday.</summary>
public static class Calendar
{
    public static DayOfWeek WeekdayOf(int dayNumber) => (DayOfWeek)(dayNumber % 7);

    /// <summary>"Today", "Tomorrow", "Friday" or "Next Friday".</summary>
    public static string Describe(int dayNumber, int today) => (dayNumber - today) switch
    {
        0 => "Today",
        1 => "Tomorrow",
        < 7 => WeekdayOf(dayNumber).ToString(),
        _ => $"Next {WeekdayOf(dayNumber)}"
    };
}
