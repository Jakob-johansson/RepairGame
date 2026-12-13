namespace RepairGame.Core.Days;

public static class GameTime
{
    public static string Format(int minuteOfDay) =>
        $"{minuteOfDay / 60:00}:{minuteOfDay % 60:00}";
}