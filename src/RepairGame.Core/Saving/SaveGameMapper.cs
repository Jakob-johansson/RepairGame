using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Player;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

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
        ToSaved(workshop.Inventory.Stock),
        workshop.PendingOrders.Select(ToSaved).ToList(),
        workshop.Storage.Select(ToSaved).ToList(),
        workshop.RepairShelf.Select(ToSaved).ToList(),
        seenDialogues?.ToList(),
        workshop.Relationships.People
            .Select(p => new SavedRelationship(
                p, workshop.Relationships.GetFriendship(p), workshop.Relationships.GetLastPickupDay(p)))
            .ToList(),
        workshop.OwnPhones
            .Select(p => new SavedOwnPhone(p.Job.Complaint, p.BoughtFor, p.IsInWindow, ToSaved(p.Device), p.Asking, p.MemoryId))
            .ToList(),
        workshop.RentDebt,
        workshop.ActiveErrand?.Id,
        workshop.CompletedErrands.ToList(),
        workshop.HasCoffee,
        workshop.Golfen.Visits,
        AccessoryCatalog.All
            .Select(a => new SavedAccessory(
                a.Type, workshop.Accessories.GetCount(a.Type), workshop.Accessories.GetOrdered(a.Type)))
            .ToList(),
        workshop.Bookings.All
            .Select(b => new SavedBooking(
                b.Job.CustomerName, b.Job.Complaint, b.Job.Price, b.Day, b.Minute, b.IsAccepted, ToSaved(b.Job.Device)))
            .ToList(),
        workshop.Golfen.LastPettedDay,
        BalderVisits: workshop.Balder.Visits,
        BalderPettedOnDay: workshop.Balder.LastPettedDay,
        LongTableDay: workshop.LongTableDay,
        DaysOff: workshop.DaysOff.All.ToList(),
        NotedParts: workshop.Notes.Parts.Select(p => new SavedPart(p.Key.ModelId, p.Key.Component, p.Value)).ToList(),
        Notes: workshop.Notes.Texts.ToList(),
        ScrapParts: workshop.ScrapParts,
        Experience: workshop.Experience.Select(e => new SavedExperience(e.Key, e.Value)).ToList(),
        AppExperience: workshop.AppExperience.Select(e => new SavedAppExperience(e.Key, e.Value)).ToList(),
        Furniture: workshop.Home.Owned.ToList(),
        UsedParts: ToSaved(workshop.Inventory.Used),
        Look: new SavedLook(workshop.Look.Name, workshop.Look.Owned.ToList(), workshop.Look.Used.ToDictionary()),
        ForgottenPhone: workshop.ForgottenJob is { } job ? new SavedForgottenPhone(job.CustomerName, ToSaved(job.Device)) : null,
        Customers: workshop.Customers.Cards.ToList(),
        Diary: workshop.Diary.Entries.ToList(),
        Keepsakes: workshop.Keepsakes.ToList(),
        FoundMemories: workshop.FoundMemories.ToList(),
        PresentsGiven: workshop.PresentsGiven.ToList(),
        LastYouthDay: workshop.LastYouthDay,
        YouthEvenings: workshop.YouthEvenings,
        ActiveOrder: workshop.ActiveOrder is { } order
            ? new SavedActiveOrder(order.Order.Id, order.DueDay, order.Jobs[0].Price, order.Jobs.Select(j => ToSaved(j.Device)).ToList())
            : null,
        LastOrderDay: workshop.LastOrderDay,
        CompletedOrders: workshop.CompletedOrders.ToList(),
        CleanedParts: workshop.Cleaned.ToList(),
        Player: workshop.Player,
        Chips: Enum.GetValues<BoardChip>()
            .Select(c => new SavedChips(c, workshop.Chips.GetCount(c), workshop.Chips.GetOrdered(c)))
            .ToList(),
        OldBoards: workshop.OldBoards.Select(b => new SavedOldBoard(b.Model.Id, ToSaved(b.Board))).ToList(),
        BoughtAds: workshop.BoughtAds
            .Select(a => new SavedAd(a.Model.Id, a.Kind, a.Title, a.Text, a.Seller, a.SellerInfo, a.Price, a.Sign, a.Device is null ? null : ToSaved(a.Device)))
            .ToList(),
        KnownModels: workshop.KnownModels.ToList(),
        Apps: workshop.Apps.Installed.ToList(),
        NotScanned: workshop.Apps.NotScanned.ToList(),
        Collected: workshop.Collected.ToDictionary(),
        BuiltProjects: workshop.BuiltProjects.ToList(),
        BuiltLastNight: workshop.BuiltLastNight,
        FinishedVisits: workshop.FinishedVisits.ToList(),
        LastStoryDay: workshop.LastStoryDay,
        TownJobs: workshop.TownJobs
            .Select(j => new SavedTownJob(
                j.Request.Id, j.Person, j.DueDay, j.Job.Price, j.IsPickedUp, ToSaved(j.Job.Device), j.Job.WastedParts, j.Job.Accidents))
            .ToList(),
        CompletedRequests: workshop.CompletedRequests.ToList(),
        LastNoteDay: workshop.LastNoteDay,
        ReadNotes: workshop.ReadNotes.ToList());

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
                ?? device.Components.FirstOrDefault(c => c.IsBroken || c.IsDirty || c.IsReplaced || c.IsUsed)?.Type;
            var job = RepairJob.Restore(
                saved.CustomerName, saved.Complaint, device, saved.Price, saved.IsRescue, isQuickFix: false, firstFault, saved.IsTricky,
                saved.StoryId);
            job.WastedParts = saved.WastedParts;
            job.Accidents = saved.Accidents;
            job.IsLieFound = saved.IsLieFound;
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
            phone.MemoryId = saved.MemoryId;
        }

        workshop.Player = Wardrobe.Renew(save.Player ?? workshop.Player);
        workshop.RentDebt = save.RentDebt;
        workshop.HasCoffee = save.HasCoffee;
        workshop.LongTableDay = save.LongTableDay;
        workshop.Golfen.Visits = save.CatVisits;
        workshop.Golfen.LastPettedDay = save.CatPettedOnDay;
        // There was only one cat before, so in an old save Balder has come just as far as that one.
        workshop.Balder.Visits = save.BalderVisits ?? save.CatVisits;
        workshop.Balder.LastPettedDay = save.BalderPettedOnDay ?? save.CatPettedOnDay;

        // What an older save doesn't know about is still there, just like Dad left it.
        if (save.Accessories is { } accessories)
            workshop.Accessories = AccessoryShelf.Restore(
                AccessoryCatalog.All.ToDictionary(
                    a => a.Type, a => accessories.FirstOrDefault(s => s.Type == a.Type)?.InStock ?? (a.IsForPhotos ? 0 : AccessoryShelf.StartingCount)),
                accessories.ToDictionary(a => a.Type, a => a.Ordered));

        foreach (var saved in save.Chips ?? [])
        {
            workshop.Chips.Add(saved.Chip, saved.InStock);
            workshop.Chips.Order(saved.Chip, saved.Ordered);
        }

        // Whoever bought the station before there were any chips gets the ones that are included now.
        if (save.Chips is null && workshop.Upgrades.Has(UpgradeType.MicroSolderingStation))
            workshop.Chips.AddStarterChips();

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

        workshop.ScrapParts = save.ScrapParts;
        foreach (var ad in save.BoughtAds ?? [])
            workshop.AddBoughtAd(new UsedAd(DeviceCatalog.Get(ad.ModelId), ad.Kind, ad.Title, ad.Text, ad.Seller, ad.SellerInfo, ad.Price, ad.Sign,
                ad.Device is null ? null : FromSaved(ad.Device)));
        foreach (var old in save.OldBoards ?? [])
            workshop.AddOldBoard(new OldBoard(DeviceCatalog.Get(old.ModelId), FromSaved(old.Board)));
        foreach (var model in save.KnownModels ?? [])
            workshop.Learn(model);
        foreach (var app in save.Apps ?? [])
            workshop.Apps.Add(app);
        foreach (var category in save.NotScanned ?? [])
            workshop.Apps.SetScanning(category, false);
        workshop.RestoreExperience(save.Experience ?? []);
        workshop.RestoreAppExperience(save.AppExperience ?? []);

        foreach (var furniture in save.Furniture ?? [])
            workshop.Home.Add(furniture);

        foreach (var part in save.UsedParts ?? [])
            workshop.Inventory.AddUsed(new PartKey(part.ModelId, part.Component), part.Quantity);

        if (save.Look is { } look)
        {
            workshop.Look.Rename(look.Name);
            foreach (var item in look.Owned.Select(DecorCatalog.Find).OfType<DecorItem>())
                workshop.Look.Add(item);
            foreach (var (spot, id) in look.Used)
                if (DecorCatalog.Find(id) is { } item && workshop.Look.Has(item))
                    workshop.Look.Use(spot, item);
        }
        if (save.ForgottenPhone is { } forgotten)
            workshop.ForgottenJob = ForgottenBox.CreateJob(forgotten.Owner, FromSaved(forgotten.Device));

        foreach (var card in save.Customers ?? [])
            workshop.Customers.Restore(card);
        workshop.Diary.Restore(save.Diary ?? []);
        foreach (var id in save.Keepsakes ?? [])
            workshop.AddKeepsake(id);
        foreach (var id in save.FoundMemories ?? [])
            workshop.AddFoundMemory(id);
        foreach (var id in save.PresentsGiven ?? [])
            workshop.AddPresent(id);
        foreach (var type in save.CleanedParts ?? [])
            workshop.RecordCleaned(type);
        foreach (var (project, amount) in save.Collected ?? new Dictionary<string, int>())
            workshop.Collect(project, amount);
        foreach (var project in save.BuiltProjects ?? [])
            workshop.FinishProject(project);
        workshop.BuiltLastNight = save.BuiltLastNight;
        workshop.RestoreVisits(save.FinishedVisits ?? []);
        workshop.LastStoryDay = save.LastStoryDay;
        workshop.LastYouthDay = save.LastYouthDay;
        workshop.YouthEvenings = save.YouthEvenings;
        workshop.LastOrderDay = save.LastOrderDay;
        workshop.RestoreCompletedOrders(save.CompletedOrders ?? []);
        if (save.ActiveOrder is { } active && WeeklyOrders.Find(active.Id) is { } order)
            workshop.ActiveOrder = new ActiveOrder(order, active.DueDay,
                active.Devices.Select((device, i) => WeeklyOrders.CreateJob(order, i, active.PricePerDevice, FromSaved(device))).ToList());

        foreach (var saved in save.TownJobs ?? [])
        {
            if (TownRequests.Find(saved.Id) is not { } request)
                continue;

            var job = TownRequests.CreateJob(request, saved.Person, FromSaved(saved.Device), saved.Pay);
            job.WastedParts = saved.WastedParts;
            job.Accidents = saved.Accidents;
            workshop.AddTownJob(new TownJob(request, saved.DueDay, job, saved.IsPickedUp));
        }
        workshop.RestoreCompletedRequests(save.CompletedRequests ?? []);
        workshop.LastNoteDay = save.LastNoteDay;
        workshop.SetReadNotes(save.ReadNotes ?? []);

        workshop.RestoreErrands(save.ActiveErrand, save.CompletedErrands ?? []);

        return workshop;
    }

    private static SavedOrder ToSaved(PartOrder order) =>
        new(order.Part.ModelId, order.Part.Component, order.Quantity, order.Cost);

    private static List<SavedPart> ToSaved(IReadOnlyDictionary<PartKey, int> parts) =>
        parts.Where(p => p.Value > 0).Select(p => new SavedPart(p.Key.ModelId, p.Key.Component, p.Value)).ToList();

    private static PartOrder FromSaved(SavedOrder order) =>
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
        droppedOff.Job.FirstFault,
        droppedOff.Job.WastedParts,
        droppedOff.Job.Accidents,
        droppedOff.Job.IsTricky,
        droppedOff.Job.StoryId,
        droppedOff.Job.IsLieFound);

    internal static SavedDevice ToSaved(Device device) => new(
        device.Model.Id,
        device.Components
            .Select(c => new SavedComponent(c.Type, c.IsBroken, c.IsDirty, c.IsTested, c.IsReplaced, c.IsMeasured, c.IsCorroded, c.IsCracked, c.IsMended, c.Need, c.IsUsed))
            .ToList(),
        device.Assembly.IsHeated,
        device.Assembly.IsOpen,
        device.Assembly.IsShieldOn,
        device.Assembly.Disconnected.ToList(),
        device.Assembly.Removed.ToList(),
        device.Board is { } board ? ToSaved(board) : null);

    private static SavedBoard ToSaved(Board board) => new(
        board.Faulty,
        board.LooksBurnt,
        Enum.GetValues<BoardChip>()
            .Select(chip => (Chip: chip, Spot: board.Get(chip)))
            .Select(p => new SavedChipSpot(p.Chip, p.Spot.IsEmpty, p.Spot.IsNew, p.Spot.SolderedLegs.ToList(), p.Spot.IsTurned, p.Spot.BurntLegs.ToList()))
            .ToList(),
        board.Damage);

    private static Board FromSaved(SavedBoard saved) => new(
        saved.Faulty,
        saved.LooksBurnt,
        saved.Spots.Select(s => (s.Chip, new ChipSpot(s.IsEmpty, s.IsNew, s.SolderedLegs, s.IsTurned, s.BurntLegs))))
        { Damage = saved.Damage };

    internal static Device FromSaved(SavedDevice saved)
    {
        var device = new Device(
            DeviceCatalog.Get(saved.ModelId),
            saved.Components.Select(c =>
                Component.Restore(c.Type, c.IsBroken, c.IsDirty, c.IsTested, c.IsReplaced, c.IsMeasured, c.IsCorroded, c.IsCracked, c.IsMended, c.Need, c.IsUsed)));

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
        if (saved.Board is { } board)
            device.Board = FromSaved(board);

        return device;
    }
}
