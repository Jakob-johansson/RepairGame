namespace RepairGame.Core.Days;

/// <summary>Turns day numbers into weekdays. Day 1 is a Monday.</summary>
public static class Calendar
{
    public static DayOfWeek WeekdayOf(int dayNumber) => (DayOfWeek)(dayNumber % 7);
}
