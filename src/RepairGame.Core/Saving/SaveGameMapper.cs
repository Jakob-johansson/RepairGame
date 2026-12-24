using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Saving;

/// <summary>Turns a workshop into a <see cref="SaveGame"/> and back again.</summary>
public static class SaveGameMapper
{
    public static SaveGame Capture(
        Workshop workshop,
        int completedDays,
        int notebookPagesRead,
        IEnumerable<string>? seenDialogues = null) => new(
        SaveGame.CurrentVersion,
        completedDays,
        notebookPagesRead,
        workshop.Wallet.Balance,
        workshop.Reputation.Value,
        workshop.Upgrades.Owned.ToList(),
        workshop.Inventory.Stock
            .Where(entry => entry.Value > 0)
            .Select(entry => new SavedPart(entry.Key.ModelId, entry.Key.Component, entry.Value))
            .ToList(),
        workshop.PendingOrders.Select(ToSaved).ToList(),
        workshop.Storage.Select(ToSaved).ToList(),
        workshop.RepairShelf.Select(ToSaved).ToList(),
        seenDialogues?.ToList(),
        workshop.Relationships.People
            .Select(p => new SavedRelationship(
                p, workshop.Relationships.GetFriendship(p), workshop.Relationships.GetLastPickupDay(p)))
            .ToList(),
        workshop.OwnPhones
            .Select(p => new SavedOwnPhone(p.Job.Complaint, p.BoughtFor, p.IsInWindow, ToSaved(p.Device), p.Asking))
            .ToList(),
        workshop.RentDebt,
        workshop.ActiveErrand?.Id,
        workshop.CompletedErrands.ToList(),
        workshop.HasCoffee,
        workshop.Biscuit.Visits,
        AccessoryCatalog.All
            .Select(a => new SavedAccessory(
                a.Type, workshop.Accessories.GetCount(a.Type), workshop.Accessories.GetOrdered(a.Type)))
            .ToList(),
        workshop.Bookings.All
            .Select(b => new SavedBooking(
                b.Job.CustomerName, b.Job.Complaint, b.Job.Price, b.Day, b.Minute, b.IsAccepted, ToSaved(b.Job.Device)))
            .ToList(),
        workshop.Biscuit.LastPettedDay,
        LongTableDay: workshop.LongTableDay,
        DaysOff: workshop.DaysOff.All.ToList(),
        NotedParts: workshop.Notes.Parts.Select(p => new SavedPart(p.Key.ModelId, p.Key.Component, p.Value)).ToList(),
        Notes: workshop.Notes.Texts.ToList(),
        Tray: workshop.Tray.Select(p => new SavedPart(p.ModelId, p.Component, 1)).ToList(),
        ScrapParts: workshop.ScrapParts);

    public static Workshop RestoreWorkshop(SaveGame save, PriceList priceList)
    {
        var inventory = new Inventory();
        foreach (var part in save.Stock)
            inventory.Add(new PartKey(part.ModelId, part.Component), part.Quantity);

        var workshop = new Workshop(
            new Wallet(save.Balance),
            priceList,
            new Reputation(save.Reputation),
            inventory);

        foreach (var upgrade in save.Upgrades)
            workshop.Upgrades.Add(upgrade);

        workshop.RestoreOrders(save.PendingOrders.Select(FromSaved), save.Storage.Select(FromSaved));

        foreach (var saved in save.RepairShelf)
        {
            var device = FromSaved(saved.Device);

            // Nothing on the shelf is a quick fix. Older saves don't know the first fault, so it's read from the device.
            var firstFault = saved.FirstFault
                ?? device.Components.FirstOrDefault(c => c.IsBroken || c.IsDirty || c.IsReplaced)?.Type;
            var job = RepairJob.Restore(
                saved.CustomerName, saved.Complaint, device, saved.Price, saved.IsRescue, isQuickFix: false, firstFault);
            var droppedOff = workshop.DropOff(job, saved.PickupDay, saved.PickupMinute);

            for (var i = 0; i < saved.MissedPickups; i++)
                droppedOff.RecordMissedPickup();
        }

        foreach (var saved in save.Relationships ?? [])
        {
            workshop.Relationships.ChangeFriendship(saved.Person, saved.Friendship);
            workshop.Relationships.RecordPickup(saved.Person, saved.LastPickupDay);
        }

        foreach (var saved in save.OwnPhones ?? [])
        {
            var phone = workshop.AddOwnPhone(FromSaved(saved.Device), saved.Clue, saved.BoughtFor);
            phone.IsInWindow = saved.IsInWindow;
            phone.Asking = saved.Asking;
        }

        workshop.RentDebt = save.RentDebt;
        workshop.HasCoffee = save.HasCoffee;
        workshop.LongTableDay = save.LongTableDay;
        workshop.Biscuit.Visits = save.CatVisits;
        workshop.Biscuit.LastPettedDay = save.CatPettedOnDay;

        // Saves from before there were accessories get the ones Dad left.
        if (save.Accessories is { } accessories)
            workshop.Accessories = AccessoryShelf.Restore(
                accessories.ToDictionary(a => a.Type, a => a.InStock),
                accessories.ToDictionary(a => a.Type, a => a.Ordered));

        foreach (var saved in save.Bookings ?? [])
            workshop.Bookings.Add(new Booking(
                new RepairJob(saved.CustomerName, saved.Complaint, FromSaved(saved.Device), saved.Price),
                saved.Day, saved.Minute, saved.IsAccepted));

        foreach (var day in save.DaysOff ?? [])
            workshop.DaysOff.Add(day);
        foreach (var part in save.NotedParts ?? [])
            workshop.Notes.AddPart(new PartKey(part.ModelId, part.Component), part.Quantity);
        foreach (var text in save.Notes ?? [])
            workshop.Notes.AddText(text);

        workshop.RestoreTray((save.Tray ?? []).Select(p => new PartKey(p.ModelId, p.Component)));
        workshop.ScrapParts = save.ScrapParts;

        workshop.RestoreErrands(save.ActiveErrand, save.CompletedErrands ?? []);

        return workshop;
    }

    internal static SavedOrder ToSaved(PartOrder order) =>
        new(order.Part.ModelId, order.Part.Component, order.Quantity, order.Cost);

    internal static PartOrder FromSaved(SavedOrder order) =>
        new(new PartKey(order.ModelId, order.Component), order.Quantity, order.Cost);

    private static SavedJob ToSaved(DroppedOffJob droppedOff) => new(
        droppedOff.Job.CustomerName,
        droppedOff.Job.Complaint,
        droppedOff.Job.Price,
        droppedOff.PickupDay,
        droppedOff.PickupMinute,
        droppedOff.MissedPickups,
        ToSaved(droppedOff.Job.Device),
        droppedOff.Job.IsRescue,
        droppedOff.Job.FirstFault);

    internal static SavedDevice ToSaved(Device device) => new(
        device.Model.Id,
        device.Components
            .Select(c => new SavedComponent(c.Type, c.IsBroken, c.IsDirty, c.IsTested, c.IsReplaced))
            .ToList(),
        device.Assembly.IsHeated,
        device.Assembly.IsOpen,
        device.Assembly.IsShieldOn,
        device.Assembly.Disconnected.ToList(),
        device.Assembly.Removed.ToList());

    internal static Device FromSaved(SavedDevice saved)
    {
        var device = new Device(
            DeviceCatalog.Get(saved.ModelId),
            saved.Components.Select(c =>
                Component.Restore(c.Type, c.IsBroken, c.IsDirty, c.IsTested, c.IsReplaced)));

        // Opening clears the heat, so the order matters here.
        if (saved.IsOpen)
            device.Assembly.Open();
        if (saved.IsHeated)
            device.Assembly.Heat();
        if (!saved.IsShieldOn)
            device.Assembly.RemoveShield();

        foreach (var type in saved.Disconnected)
            device.Assembly.Disconnect(type);
        foreach (var type in saved.Removed)
            device.Assembly.Remove(type);

        return device;
    }
}
