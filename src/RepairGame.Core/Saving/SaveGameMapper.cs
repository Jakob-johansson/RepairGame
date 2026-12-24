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
            .ToList());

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
            var job = new RepairJob(saved.CustomerName, saved.Complaint, FromSaved(saved.Device), saved.Price);
            var droppedOff = workshop.DropOff(job, saved.PickupDay, saved.PickupMinute);

            for (var i = 0; i < saved.MissedPickups; i++)
                droppedOff.RecordMissedPickup();
        }

        foreach (var saved in save.Relationships ?? [])
        {
            workshop.Relationships.ChangeFriendship(saved.Person, saved.Friendship);
            workshop.Relationships.RecordPickup(saved.Person, saved.LastPickupDay);
        }

        return workshop;
    }

    private static SavedOrder ToSaved(PartOrder order) =>
        new(order.Part.ModelId, order.Part.Component, order.Quantity, order.Cost);

    private static PartOrder FromSaved(SavedOrder order) =>
        new(new PartKey(order.ModelId, order.Component), order.Quantity, order.Cost);

    private static SavedJob ToSaved(DroppedOffJob droppedOff) => new(
        droppedOff.Job.CustomerName,
        droppedOff.Job.Complaint,
        droppedOff.Job.Price,
        droppedOff.PickupDay,
        droppedOff.PickupMinute,
        droppedOff.MissedPickups,
        ToSaved(droppedOff.Job.Device));

    private static SavedDevice ToSaved(Device device) => new(
        device.Model.Id,
        device.Components
            .Select(c => new SavedComponent(c.Type, c.IsBroken, c.IsDirty, c.IsTested, c.IsReplaced))
            .ToList(),
        device.Assembly.IsHeated,
        device.Assembly.IsOpen,
        device.Assembly.IsShieldOn,
        device.Assembly.Disconnected.ToList(),
        device.Assembly.Removed.ToList());

    private static Device FromSaved(SavedDevice saved)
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
