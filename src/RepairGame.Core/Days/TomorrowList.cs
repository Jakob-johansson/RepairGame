using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Days;

/// <summary>What the player should know before going to bed, most urgent first. Worked out from the state of the game, like <see cref="TodoList"/>.</summary>
public static class TomorrowList
{
    public static IReadOnlyList<TodoItem> For(WorkDay day, Workshop workshop)
    {
        var today = day.DayNumber;
        var tomorrow = today + 1;
        var isOff = workshop.DaysOff.Contains(tomorrow);
        var items = new List<TodoItem>();

        if (Rent.IsRentDay(today))
        {
            var rent = Rent.WeeklyAmount(workshop.Upgrades) + workshop.RentDebt;
            var isShort = !workshop.Wallet.CanAfford(rent);
            items.Add(new($"The rent is taken tonight: {rent} kr", isShort ? $"You only have {workshop.Wallet.Balance} kr" : "You have enough", isShort));
        }
        else if (workshop.RentDebt > 0)
        {
            items.Add(new($"You owe the landlord {workshop.RentDebt} kr", "Computer, Builders", true));
        }

        foreach (var device in workshop.RepairShelf.Where(d => d.PickupDay <= tomorrow).OrderBy(d => d.PickupMinute))
        {
            var name = $"{device.Job.CustomerName}'s {device.Job.Device.Model.Name}";
            var time = $"Pickup {GameTime.Format(device.PickupMinute)}";
            items.Add(device.Job.IsDone ? new($"{name} is ready", time)
                : FindMissingPart(device.Job, workshop) is { } part ? new($"{name} needs a {ComponentNames.Name(part.Component)} you don't have", time, true)
                : new($"{name} isn't done", time, true));
        }

        if (workshop.ActiveOrder is { IsDone: false } order && order.DueDay <= tomorrow)
            items.Add(new($"The order for {order.Order.Sender} is due", $"{order.DoneCount} of {order.Jobs.Count} done", true));

        if (isOff)
            items.Add(new("Your day off", "Nobody comes"));

        foreach (var booking in workshop.Bookings.AcceptedOn(tomorrow))
            items.Add(new($"{booking.Job.CustomerName} brings a {booking.Job.Device.Model.Name}", $"Booked {GameTime.Format(booking.Minute)}"));

        var newRepairs = Enum.GetValues<ComponentType>()
            .Where(t => RepairServices.IsOffered(t, tomorrow, workshop) && !RepairServices.IsOffered(t, today, workshop))
            .Select(t => t.Name()).ToList();
        if (newRepairs.Count > 0)
            items.Add(new($"You start to repair: {string.Join(", ", newRepairs)}", "From tomorrow"));

        var parts = workshop.PendingOrders.Sum(o => o.Quantity) + workshop.Chips.OrderedCount;
        var extras = workshop.Accessories.Ordered.Values.Sum();
        if (parts + extras > 0)
            items.Add(new($"A delivery with {parts + extras} thing(s)", "In the morning"));
        if (workshop.BoughtAds.Count > 0)
            items.Add(new($"Mail from Rummage: {string.Join(", ", workshop.BoughtAds.Select(a => a.Model.Name))}", "If they were honest"));

        if (!isOff && !Rent.IsRentDay(today) && Rent.IsRentDay(tomorrow))
            items.Add(new($"Rent tomorrow night: {Rent.WeeklyAmount(workshop.Upgrades)} kr", $"You have {workshop.Wallet.Balance} kr"));

        return items.OrderByDescending(i => i.IsUrgent).ToList();
    }

    // Only what the meter has shown. Otherwise the list would give the fault away.
    private static PartKey? FindMissingPart(RepairJob job, Workshop workshop) => job.Device.Components
        .Where(c => c.IsBroken && c.IsTested)
        .Select(c => PartKey.For(job.Device.Model, c.Type))
        .FirstOrDefault(part => !workshop.Inventory.Has(part) && workshop.GetOrdered(part) == 0
            && workshop.Storage.All(o => o.Part != part));

}
