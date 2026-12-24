using RepairGame.Core.Days;

namespace RepairGame.Core.Town;

/// <summary>When the player can go out. The clock stands still in town, so no customers are missed.</summary>
public static class TownHours
{
    /// <summary>Before opening. A day off stays like this until the player has rested.</summary>
    public static bool IsMorning(WorkDay day) => !day.HasOpened && !day.IsOver;
    public static bool IsEvening(WorkDay day) => day.IsOver;

    /// <summary>Before opening and after closing. In between, the shop needs somebody at the counter.</summary>
    public static bool CanGoOut(WorkDay day) => IsMorning(day) || IsEvening(day);
}
