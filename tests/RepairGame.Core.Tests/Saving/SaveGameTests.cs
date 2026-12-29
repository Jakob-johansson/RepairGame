using System.Text.Json;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Player;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Tests.Repairs;

namespace RepairGame.Core.Tests.Saving;

public class SaveGameTests
{
    private static readonly PartKey Battery = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Battery);
    private static readonly PartKey Screen = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);

    private static Workshop CreateWorkshop(int reputation = 50) =>
        new(new Wallet(10_000), PriceList.Default(), new Reputation(reputation));

    private static WorkDay CreateDay(Workshop workshop, int dayNumber = 1)
    {
        var random = new Random(1);
        var generator = new RepairJobGenerator(random, PriceList.Default(), quickFixChance: 0);
        var day = new WorkDay(dayNumber, workshop, generator, random);
        day.OpenShop();
        return day;
    }

    // Goes through JSON, so the file format is covered by every test.
    private static Workshop SaveAndLoad(Workshop workshop)
    {
        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 1, 0));
        return SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());
    }

    [Fact]
    public void DayAndNotebookProgress_AreKept()
    {
        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(CreateWorkshop(), 7, 3));

        var save = SaveGameSerializer.FromJson(json);

        Assert.Equal(7, save.CompletedDays);
        Assert.Equal(3, save.NotebookPagesRead);
    }

    [Fact]
    public void SeenDialogues_AreKept()
    {
        var json = SaveGameSerializer.ToJson(
            SaveGameMapper.Capture(CreateWorkshop(), 1, 0, new[] { "inga_first_visit" }));

        Assert.Equal(new[] { "inga_first_visit" }, SaveGameSerializer.FromJson(json).SeenDialogues);
    }

    [Fact]
    public void Relationships_AreKept()
    {
        var workshop = CreateWorkshop();
        workshop.Relationships.ChangeFriendship("Grandma Inga", 4);

        Assert.Equal(4, SaveAndLoad(workshop).Relationships.GetFriendship("Grandma Inga"));
    }

    [Fact]
    public void SomebodyWithANewName_IsStillTheSamePerson()
    {
        var workshop = CreateWorkshop();
        workshop.Relationships.ChangeFriendship("Axel", 4);
        workshop.Player = new PlayerProfile("Axel");

        var loaded = SaveAndLoad(workshop);

        Assert.Equal(4, loaded.Relationships.GetFriendship("Elliot"));
        Assert.Equal("Axel", loaded.Player.Name);
    }

    [Fact]
    public void SaveFromBeforeDialogues_StillLoads()
    {
        const string json = """
            { "Version": 1, "CompletedDays": 2, "NotebookPagesRead": 1, "Balance": 500, "Reputation": 40,
              "Upgrades": [], "Stock": [], "PendingOrders": [], "Storage": [], "RepairShelf": [] }
            """;

        var save = SaveGameSerializer.FromJson(json);

        Assert.Equal(2, save.CompletedDays);
        Assert.Null(save.SeenDialogues);
        var restored = SaveGameMapper.RestoreWorkshop(save, PriceList.Default());
        Assert.Empty(restored.Relationships.People);
        Assert.Empty(restored.OwnPhones);
    }

    [Fact]
    public void MoneyReputationAndUpgrades_AreKept()
    {
        var workshop = CreateWorkshop();
        workshop.BuyUpgrade(UpgradeType.WaitingChairs);
        workshop.BuyUpgrade(UpgradeType.MicroSolderingStation);

        var loaded = SaveAndLoad(workshop);

        Assert.Equal(workshop.Wallet.Balance, loaded.Wallet.Balance);
        Assert.Equal(50, loaded.Reputation.Value);
        Assert.Equal(workshop.Upgrades.Owned.Order(), loaded.Upgrades.Owned.Order());
    }

    [Fact]
    public void Stock_IsKept_AndUsedUpPartsStayEmpty()
    {
        var workshop = CreateWorkshop();
        workshop.Inventory.Take(Battery);
        workshop.Inventory.Add(Screen, 4);

        var loaded = SaveAndLoad(workshop);

        Assert.Equal(0, loaded.Inventory.GetCount(Battery));
        Assert.Equal(4, loaded.Inventory.GetCount(Screen));
    }

    [Fact]
    public void UnpackedBoxesAndPendingOrders_StayInTheirOwnPlace()
    {
        var workshop = CreateWorkshop();
        var inStorage = workshop.OrderParts(Battery, 2);
        workshop.DeliverPendingOrders();
        var pending = workshop.OrderParts(Screen, 1);

        var loaded = SaveAndLoad(workshop);

        Assert.Equal(inStorage, Assert.Single(loaded.Storage));
        Assert.Equal(pending, Assert.Single(loaded.PendingOrders));
        Assert.Equal(workshop.Wallet.Balance, loaded.Wallet.Balance);
    }

    [Fact]
    public void PendingOrder_ArrivesTheMorningAfterLoading()
    {
        var workshop = CreateWorkshop();
        var order = workshop.OrderParts(Battery, 2);

        var loaded = SaveAndLoad(workshop);
        var day = CreateDay(loaded, dayNumber: 2);

        Assert.Equal(order, Assert.Single(day.DeliveredThisMorning));
        Assert.Empty(loaded.PendingOrders);
    }

    [Fact]
    public void DroppedOffJob_KeepsCustomerPriceAndPickup()
    {
        var workshop = CreateWorkshop();
        var original = CreateDay(workshop).AcceptDropOff(PickupPromise.Tomorrow);

        var loaded = Assert.Single(SaveAndLoad(workshop).RepairShelf);

        Assert.Equal(original.Job.CustomerName, loaded.Job.CustomerName);
        Assert.Equal(original.Job.Complaint, loaded.Job.Complaint);
        Assert.Equal(original.Job.Price, loaded.Job.Price);
        Assert.Equal(original.Job.Device.Model, loaded.Job.Device.Model);
        Assert.Equal(original.PickupDay, loaded.PickupDay);
        Assert.Equal(original.PickupMinute, loaded.PickupMinute);
    }

    [Fact]
    public void CrackedGlass_IsKept()
    {
        var workshop = CreateWorkshop();
        var screen = CreateDay(workshop).AcceptDropOff(PickupPromise.Tomorrow).Job.Device.GetComponent(ComponentType.Screen);
        screen.Break();

        var loaded = Assert.Single(SaveAndLoad(workshop).RepairShelf).Job.Device.GetComponent(ComponentType.Screen);

        Assert.True(loaded.IsCracked);
    }

    [Fact]
    public void MissedPickup_IsRemembered()
    {
        var workshop = CreateWorkshop();
        CreateDay(workshop).AcceptDropOff(PickupPromise.Tomorrow);

        var nextDay = CreateDay(workshop, dayNumber: 2);
        while (nextDay.NextCustomer is not { IsPickup: true })
        {
            if (nextDay.CanTurnAwayNextCustomer)
                nextDay.TurnAwayNextCustomer();
            else
                nextDay.Advance(1);
        }
        nextDay.ExplainNotReady();

        var loaded = Assert.Single(SaveAndLoad(workshop).RepairShelf);

        Assert.Equal(1, loaded.MissedPickups);
        Assert.Equal(3, loaded.PickupDay);
    }

    [Fact]
    public void HalfTakenApartDevice_StaysTakenApart()
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(workshop);
        var job = day.AcceptDropOff(PickupPromise.Tomorrow).Job;
        var bench = TestRepairs.TakeApart(day.OpenBench(job));
        bench.Measure(ComponentType.Screen);
        bench.TakeOut(ComponentType.Battery);
        bench.TakeOut(ComponentType.Screen);

        var device = Assert.Single(SaveAndLoad(workshop).RepairShelf).Job.Device;

        Assert.True(device.Assembly.IsOpen);
        Assert.False(device.Assembly.IsShieldOn);
        Assert.False(device.Assembly.IsInstalled(ComponentType.Battery));
        Assert.False(device.Assembly.IsInstalled(ComponentType.Screen));
        Assert.True(device.Assembly.IsConnected(ComponentType.Motherboard));
        Assert.Equal(
            job.Device.Components.Select(c => (c.Type, c.IsBroken, c.IsDirty, c.IsMeasured, c.IsReplaced)),
            device.Components.Select(c => (c.Type, c.IsBroken, c.IsDirty, c.IsMeasured, c.IsReplaced)));
    }

    /// <summary>Older versions wrote more, like the day the player was in the middle of. That is skipped.</summary>
    [Fact]
    public void SaveWithThingsThatNoLongerExist_StillLoads()
    {
        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(CreateWorkshop(), 7, 3));
        var old = json.Insert(json.IndexOf('{') + 1, "\"Day\": { \"CurrentTime\": 700, \"HasOpened\": true }, \"Scene\": \"shop\", \"Tray\": [],");

        Assert.Equal(7, SaveGameSerializer.FromJson(old).CompletedDays);
    }

    [Fact]
    public void HeatedDevice_StaysHeated()
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(workshop);
        day.OpenBench(day.AcceptDropOff(PickupPromise.Tomorrow).Job).Heat();

        var device = Assert.Single(SaveAndLoad(workshop).RepairShelf).Job.Device;

        Assert.True(device.Assembly.IsHeated);
        Assert.True(device.Assembly.IsClosed);
    }

    [Fact]
    public void RepairedDevice_KeepsItsNewPartAndStillWorks()
    {
        var workshop = CreateWorkshop();
        foreach (var model in DeviceCatalog.All)
            foreach (var type in model.Components)
                workshop.Inventory.Add(PartKey.For(model, type), 1);

        var day = CreateDay(workshop);
        TestRepairs.RepairFully(day.OpenBench(day.AcceptDropOff(PickupPromise.Tomorrow).Job));

        var device = Assert.Single(SaveAndLoad(workshop).RepairShelf).Job.Device;

        Assert.True(device.IsWorking);
        Assert.Single(device.Components, c => c.IsReplaced);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "Version": 1, "CompletedDays": 4 }""")]
    public void IncompleteSave_IsRejected(string json)
    {
        Assert.Throws<JsonException>(() => SaveGameSerializer.FromJson(json));
    }

    [Fact]
    public void SaveFromAnotherVersion_IsRejected()
    {
        var save = SaveGameMapper.Capture(CreateWorkshop(), 1, 0) with { Version = 999 };

        Assert.Throws<NotSupportedException>(
            () => SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(save)));
    }
}
