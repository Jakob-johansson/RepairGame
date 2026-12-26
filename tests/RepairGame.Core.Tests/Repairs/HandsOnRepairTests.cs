using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Repairs;

public class HandsOnRepairTests
{
    private static readonly DeviceModel Model = DeviceCatalog.Qelvo4Pro;

    private readonly Workshop _workshop = CreateWorkshop();

    private static Workshop CreateWorkshop()
    {
        var inventory = new Inventory();
        foreach (var type in Model.Components)
            inventory.Add(PartKey.For(Model, type), 5);
        return new Workshop(new Wallet(1000), PriceList.Default(), inventory: inventory);
    }

    private static RepairJob CreateJob(ComponentType fault, FaultType type = FaultType.Broken) =>
        new("Kevin", "It won't turn on.", Device.CreateWithFault(Model, fault, type), 500);

    private HandsOnRepair CreateOpened(RepairJob job, int seed = 1)
    {
        var repair = new HandsOnRepair(job, _workshop, new Random(seed));
        repair.Heat();
        repair.Open();
        repair.RemoveShield();
        return repair;
    }

    [Fact]
    public void PuttingItTogether_NeedsTheShieldAndTheGlue()
    {
        var job = CreateJob(ComponentType.Battery);
        var repair = CreateOpened(job);
        repair.TakeOut(ComponentType.Battery);
        Assert.Contains("hole", repair.AttachShield().Message);
        repair.Fit(ComponentType.Battery);

        Assert.Contains("shield", repair.Close().Message);
        Assert.Contains("shield", repair.Glue().Message);
        Assert.Equal(RepairOutcome.Done, repair.AttachShield().Outcome);
        Assert.True(job.Device.Assembly.IsShieldBack);
        Assert.Contains("glue", repair.Close().Message);
        Assert.False(job.Device.IsWorking);

        repair.Glue();
        repair.RemoveShield(); // starts over with the glue
        repair.AttachShield();
        Assert.Contains("glue", repair.Close().Message);
        repair.Glue();
        Assert.Contains("works", repair.Close().Message);
        Assert.False(job.Device.Assembly.IsGlued);
    }

    [Fact]
    public void Laptop_IsClosedByItsScrews()
    {
        var device = Device.CreateWithFault(DeviceCatalog.LumoBook, ComponentType.Battery);
        var repair = new HandsOnRepair(new RepairJob("Kevin", "Dead.", device, 500), _workshop, new Random(1));
        repair.RemoveCover();

        Assert.Contains("cover", repair.Close().Message);
        repair.PutCoverOn();
        Assert.Equal(RepairOutcome.NotPossible, repair.TakeOut(ComponentType.Battery).Outcome);
        repair.LiftCover();
        Assert.Equal(RepairOutcome.Done, repair.TakeOut(ComponentType.Battery).Outcome);
        repair.PutBack(ComponentType.Battery);
        repair.PutCoverOn();
        Assert.Equal(RepairOutcome.Done, repair.Close().Outcome);
        Assert.True(device.Assembly.IsClosed);
    }

    private void Swap(HandsOnRepair repair, ComponentType type)
    {
        if (type != ComponentType.Battery)
            repair.TakeOut(ComponentType.Battery);
        repair.TakeOut(type);
        Assert.Equal(RepairOutcome.Done, repair.Fit(type).Outcome);
        if (type != ComponentType.Battery)
            repair.PutBack(ComponentType.Battery);
    }

    [Theory]
    [InlineData(ComponentType.Battery)]
    [InlineData(ComponentType.Screen)]
    [InlineData(ComponentType.ChargingPort)]
    [InlineData(ComponentType.Motherboard)]
    [InlineData(ComponentType.Camera)]
    public void SwappingTheBrokenPart_FixesThePhone(ComponentType fault)
    {
        var job = CreateJob(fault);
        var repair = CreateOpened(job);

        Swap(repair, fault);
        var result = TestRepairs.PutTogether(repair);

        Assert.Contains("works", result.Message);
        Assert.True(job.Device.IsWorking);
        Assert.Equal(4, _workshop.Inventory.GetCount(PartKey.For(Model, fault)));
        // Broken boards are worth keeping, because a new chip can mend them.
        Assert.Equal(fault == ComponentType.Motherboard ? 0 : 1, _workshop.ScrapParts);
        Assert.Equal(1 - _workshop.ScrapParts, _workshop.OldBoards.Count);
        Assert.Equal(1, _workshop.GetExperience(fault));
    }

    public static TheoryData<string, ComponentType> BigDeviceFaults
    {
        get
        {
            var data = new TheoryData<string, ComponentType>();
            foreach (var model in new[] { DeviceCatalog.PomeloSlate, DeviceCatalog.LumoBook })
                foreach (var type in model.Components)
                    data.Add(model.Id, type);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(BigDeviceFaults))]
    public void TabletsAndLaptops_AreRepairedByHandToo(string modelId, ComponentType fault)
    {
        var model = DeviceCatalog.Get(modelId);
        _workshop.Inventory.Add(PartKey.For(model, fault), 1);
        var job = new RepairJob("Kevin", "It won't turn on.", Device.CreateWithFault(model, fault), 500);
        var repair = new HandsOnRepair(job, _workshop, new Random(1));

        if (model.IsScrewed)
        {
            Assert.Contains("screws", repair.Heat().Message);
            Assert.Contains("screws", repair.Open().Message);
            repair.RemoveCover();
        }
        else
        {
            Assert.Equal(RepairOutcome.NotPossible, repair.RemoveCover().Outcome);
            repair.Heat();
            repair.Open();
            repair.RemoveShield();
        }

        Assert.Equal(RepairOutcome.Done, repair.Measure(fault).Outcome);
        Swap(repair, fault);
        TestRepairs.PutTogether(repair);

        Assert.True(job.Device.IsWorking);
        Assert.Contains(HandsOnRepair.CoverOf(model), model.Components);
        Assert.Contains(HandsOnRepair.DustyPartOf(model), model.Components);
    }

    [Fact]
    public void SwappingTheWrongPart_CostsAPartAndTeachesNothing()
    {
        var job = CreateJob(ComponentType.Motherboard);
        var repair = CreateOpened(job);

        Swap(repair, ComponentType.Battery);
        TestRepairs.PutTogether(repair);

        Assert.False(job.Device.IsWorking);
        Assert.Equal(4, _workshop.Inventory.GetCount(PartKey.For(Model, ComponentType.Battery)));
        Assert.Equal(0, _workshop.GetExperience(ComponentType.Battery));
    }

    [Fact]
    public void Steps_MustComeInOrder()
    {
        var repair = new HandsOnRepair(CreateJob(ComponentType.Battery), _workshop, new Random(1));

        Assert.Equal(RepairOutcome.NotPossible, repair.Open().Outcome);
        Assert.Equal(RepairOutcome.NotPossible, repair.TakeOut(ComponentType.Battery).Outcome);
        repair.Heat();
        repair.Open();
        Assert.Contains("shield", repair.TakeOut(ComponentType.Battery).Message);
        repair.RemoveShield();
        Assert.Contains("old", repair.Fit(ComponentType.Battery).Message);
        repair.TakeOut(ComponentType.Battery);
        Assert.Contains("hole", repair.Close().Message);
    }

    [Fact]
    public void PartForAnotherModel_DoesNotFit()
    {
        var job = new RepairJob("Kevin", "", Device.CreateWithFault(DeviceCatalog.PomeloX, ComponentType.Battery), 500);
        var repair = CreateOpened(job);
        repair.TakeOut(ComponentType.Battery);

        Assert.Equal(0, repair.GetStock(ComponentType.Battery));
        Assert.Equal(RepairOutcome.NotPossible, repair.Fit(ComponentType.Battery).Outcome);
    }

    [Fact]
    public void Fit_WithoutStock_LeavesTheHole()
    {
        var job = CreateJob(ComponentType.Battery);
        var repair = CreateOpened(job);
        for (var i = 0; i < 5; i++)
            _workshop.Inventory.Take(PartKey.For(Model, ComponentType.Battery));
        repair.TakeOut(ComponentType.Battery);

        Assert.Equal(RepairOutcome.NotPossible, repair.Fit(ComponentType.Battery).Outcome);
        Assert.False(job.Device.Assembly.IsInstalled(ComponentType.Battery));
    }

    [Fact]
    public void BatteryStillIn_CanFryTheMotherboard_ButNeverWhenItIsOut()
    {
        var fried = 0;
        for (var seed = 0; seed < 100; seed++)
        {
            var careless = CreateJob(ComponentType.Screen);
            CreateOpened(careless, seed).TakeOut(ComponentType.Screen);
            fried += careless.Device.GetComponent(ComponentType.Motherboard).IsBroken ? 1 : 0;

            var careful = CreateJob(ComponentType.Screen);
            var repair = CreateOpened(careful, seed);
            repair.TakeOut(ComponentType.Battery);
            repair.TakeOut(ComponentType.Screen);
            Assert.False(careful.Device.GetComponent(ComponentType.Motherboard).IsBroken);
        }

        Assert.InRange(fried, 15, 45);
    }

    [Fact]
    public void Lint_IsBrushedOutOfAClosedPhone()
    {
        var job = CreateJob(ComponentType.ChargingPort, FaultType.Dirty);
        new HandsOnRepair(job, _workshop, new Random(1)).Clean(ComponentType.ChargingPort);
        Assert.True(job.Device.IsWorking);
    }

    [Fact]
    public void Meter_ShowsANumber_AndOnlyExperienceExplainsIt()
    {
        var job = CreateJob(ComponentType.Battery);
        var repair = CreateOpened(job);

        repair.Measure(ComponentType.Battery);
        Assert.True(job.Device.GetComponent(ComponentType.Battery).IsMeasured);
        Assert.False(job.Device.GetComponent(ComponentType.Battery).IsTested);

        for (var i = 0; i < Diagnosis.RepairsToLearn; i++)
            Swap(CreateOpened(CreateJob(ComponentType.Battery)), ComponentType.Battery);

        Assert.Contains("broken", repair.Measure(ComponentType.Battery).Message);
        Assert.True(job.Device.GetComponent(ComponentType.Battery).IsTested);
        repair.Measure(ComponentType.Screen);
        Assert.False(job.Device.GetComponent(ComponentType.Screen).IsTested);
    }

    [Fact]
    public void SmartMeter_ExplainsTheNumberFromTheStart()
    {
        _workshop.Upgrades.Add(UpgradeType.SmartMeter);
        var job = CreateJob(ComponentType.Screen);

        Assert.Contains("fine", CreateOpened(job).Measure(ComponentType.Battery).Message);
        Assert.Contains("broken", CreateOpened(job).Measure(ComponentType.Screen).Message);
    }

    [Fact]
    public void Readings_AreAlwaysInsideTheRangeWhenThePartWorks_AndOutsideWhenItIsBroken()
    {
        static double Number(string text) => double.Parse(
            string.Concat(text.TakeWhile(c => char.IsDigit(c) || c == '.')), System.Globalization.CultureInfo.InvariantCulture);

        foreach (var model in DeviceCatalog.All)
        foreach (var fault in model.Components)
        for (var price = 100; price < 130; price++)
        {
            var job = new RepairJob("Lisa", "", Device.CreateWithFault(model, fault), price);
            foreach (var type in model.Components)
            {
                var limits = Diagnosis.HealthyRange(type).Split(" to ");
                var isInside = Number(Diagnosis.Measure(job, type)) >= Number(limits[0])
                    && Number(Diagnosis.Measure(job, type)) <= Number(limits[1]);
                Assert.Equal(type != fault, isInside);
            }
        }
    }

    [Fact]
    public void DadsJournal_KnowsEveryRange()
    {
        var pages = Story.JournalText();
        foreach (var type in Enum.GetValues<ComponentType>())
            Assert.Contains(Diagnosis.HealthyRange(type), pages);
    }

    [Fact]
    public void Experience_IsSaved()
    {
        Swap(CreateOpened(CreateJob(ComponentType.Screen)), ComponentType.Screen);

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 1, 0, []));
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default());

        Assert.Equal(1, loaded.GetExperience(ComponentType.Screen));
        Assert.Equal(0, loaded.GetExperience(ComponentType.Battery));
    }

    [Fact]
    public void VagueCustomers_FitMoreThanOneFault_AndTheirSymbolDoesNotGiveItAway()
    {
        var generator = new RepairJobGenerator(new Random(4), PriceList.Default(), quickFixChance: 0) { VagueChance = 1 };
        var faults = new Dictionary<string, HashSet<ComponentType>>();

        for (var i = 0; i < 400; i++)
        {
            var job = generator.Generate(offeredModels: DeviceCatalog.Phones);
            faults.TryAdd(job.Complaint, []);
            faults[job.Complaint].Add(job.FirstFault!.Value);
        }

        Assert.All(faults.Values, f => Assert.True(f.Count > 1));
        Assert.Equal(CustomerWish.NoPower, CustomerWishes.Of(new WaitingCustomer(CreateJob(ComponentType.Screen), 0, 10)));
    }

    [Fact]
    public void BookedCustomers_CanStillBeClear()
    {
        var generator = new RepairJobGenerator(new Random(4), PriceList.Default(), quickFixChance: 0) { VagueChance = 1 };
        Assert.DoesNotContain(
            generator.Generate(offeredModels: DeviceCatalog.Phones, canBeVague: false).Complaint,
            new[] { "It won't turn on.", "It just shuts down.", "It's always out of battery.", "The camera app crashes." });
    }

    private static class Story
    {
        public static string JournalText() => File.ReadAllText("journal.json");
    }
}
