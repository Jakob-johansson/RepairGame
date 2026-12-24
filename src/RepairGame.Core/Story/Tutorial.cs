using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Story;

/// <summary>
/// Works out the player's next goal from the state of the game. Nothing is remembered here,
/// so the tutorial can't get stuck or out of step.
/// </summary>
public static class Tutorial
{
    /// <summary>The next goal, or null when the player can manage alone.</summary>
    public static string? NextGoal(
        WorkDay day,
        Workshop workshop,
        int notebookPagesRead,
        IReadOnlySet<string> seenDialogues)
    {
        if (day.IsClosed || day.IsDayOff)
            return null;

        var isFirstDay = day.DayNumber == 1;

        if (isFirstDay && notebookPagesRead == 0 && !day.HasOpened)
            return "Read Dad's notebook on the little shelf.";

        if (isFirstDay && !day.HasOpened)
            return "Go down through the storage room to the shop, and open it at the counter.";

        if (!seenDialogues.Contains(IngaStory.PickupDialogue))
            return NextIngaGoal(day, workshop);

        var port = PartKey.For(DeviceCatalog.Qelvo3, ComponentType.ChargingPort);
        var needsPort = !workshop.Inventory.Has(port) && workshop.PendingOrders.All(o => o.Part != port);

        return isFirstDay && needsPort
            ? $"You used the last {port.Model.Name} port. Order a new one at the computer."
            : null;
    }

    private static string DescribeDay(int pickupDay, int today) =>
        pickupDay == today + 1 ? "tomorrow" : $"on {Calendar.WeekdayOf(pickupDay)}";

    private static string? NextIngaGoal(WorkDay day, Workshop workshop)
    {
        var inQueue = day.Queue.FirstOrDefault(c => c.Job.CustomerName == IngaStory.CustomerName);

        if (inQueue is { IsPickup: false })
            return "Talk to Grandma Inga at the counter, and promise a time for her phone.";

        var onShelf = workshop.RepairShelf.FirstOrDefault(d => d.Job.CustomerName == IngaStory.CustomerName);
        if (onShelf is null)
            return null;

        if (!onShelf.Job.Device.IsWorking)
            return "Fix Inga's phone at the bench.";

        if (inQueue is not null)
            return "Inga is back! Give her the phone at the counter.";

        var time = GameTime.Format(onShelf.PickupMinute);
        return onShelf.PickupDay == day.DayNumber
            ? $"Inga picks up her phone at {time}. Help other customers until then."
            : $"Inga picks up her phone {DescribeDay(onShelf.PickupDay, day.DayNumber)} at {time}. Help other customers until then.";
    }
}
