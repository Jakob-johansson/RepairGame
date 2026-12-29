using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Days;

/// <summary>One line on the list in the player's phone.</summary>
/// <param name="Detail">When, where or how far it has come.</param>
/// <param name="IsUrgent">Something that has to happen today.</param>
public record TodoItem(string Text, string Detail, bool IsUrgent = false);

/// <summary>
/// Everything the player has promised or started, most urgent first.
/// Worked out from the state of the game, so nothing has to be crossed off or saved.
/// </summary>
public static class TodoList
{
    /// <summary>How long before Sunday the rent shows up on the list.</summary>
    private const int RentNoticeDays = 2;

    public static IReadOnlyList<TodoItem> For(WorkDay day, Workshop workshop)
    {
        var today = day.DayNumber;
        var items = new List<TodoItem>();

        if (workshop.RentDebt > 0)
            items.Add(new($"Pay the landlord {workshop.RentDebt} kr", "Late", true));

        foreach (var device in workshop.RepairShelf.OrderBy(d => d.PickupDay).ThenBy(d => d.PickupMinute))
        {
            var isToday = device.PickupDay <= today;
            var when = $"{Calendar.Describe(Math.Max(device.PickupDay, today), today)} {GameTime.Format(device.PickupMinute)}";
            items.Add(device.Job.IsDone
                ? new($"{device.Job.CustomerName}'s {device.Job.Device.Model.Name} is ready", $"Picked up: {when}")
                : new($"Fix {device.Job.CustomerName}'s {device.Job.Device.Model.Name}", when, isToday));
        }

        if (workshop.ActiveOrder is { } order)
            items.Add(new(
                $"{order.Order.Sender}: {order.Order.Count} x {order.Order.Model.Name}",
                order.IsDone ? "Done! Hand them over at the notice board" : $"{order.DoneCount} done, back {Calendar.Describe(order.DueDay, today)}",
                order.DueDay <= today));

        if (workshop.ActiveErrand is { } errand)
            items.Add(new($"Find a {errand.Model.Name} for {errand.Person}", $"{errand.Reward} kr, no hurry"));

        foreach (var job in workshop.TownJobs)
        {
            var (place, device) = (job.WhereIs(today).Describe(), $"{job.Person}'s {job.Model.Name}");
            var due = Calendar.Describe(job.DueDay, today);
            items.Add(job switch
            {
                { IsReady: true } => new($"Give back {device}", $"{place}. Last day: {due}", job.DueDay <= today),
                { IsPickedUp: true } => new($"Fix {device}", $"Give it back in town. Last day: {due}", job.DueDay <= today),
                { IsLost: true } => new($"Look for {device}", $"{job.Request.MeetAt.DescribeSearch()}. Last day: {due}", job.DueDay <= today),
                _ => new($"Meet {job.Person} about a {job.Model.Name}", $"{place}. Last day: {due}", job.DueDay <= today)
            });
        }

        foreach (var phone in workshop.OwnPhones.Where(p => !p.Device.IsWorking))
            items.Add(new($"Fix your own {phone.Device.Model.Name}", "No hurry"));

        foreach (var phone in workshop.OwnPhones.Where(workshop.CanPutInWindow))
            items.Add(new($"Put your {phone.Device.Model.Name} up for sale", "At the shelf in the shop"));

        if (workshop.Storage.Count > 0)
            items.Add(new($"Unpack {workshop.Storage.Count} box(es)", "In the storage room"));

        var requests = workshop.Bookings.Requests.Count();
        if (requests > 0)
            items.Add(new($"Answer {requests} booking(s)", "At the computer"));

        foreach (var booking in workshop.Bookings.Accepted.Where(b => b.Day >= today))
            items.Add(new(
                $"{booking.Job.CustomerName} comes in with a {booking.Job.Device.Model.Name}",
                $"{Calendar.Describe(booking.Day, today)} {GameTime.Format(booking.Minute)}"));

        var parts = workshop.Notes.Parts.Values.Sum();
        if (parts > 0)
            items.Add(new($"Order {parts} part(s) from your notes", "At any computer"));

        if (Rent.DaysUntilRent(today) <= RentNoticeDays)
            items.Add(new(
                $"Rent: {Rent.WeeklyAmount(workshop.Upgrades)} kr",
                $"{Calendar.Describe(today + Rent.DaysUntilRent(today), today)} night"));

        return items.OrderByDescending(i => i.IsUrgent).ToList();
    }
}
