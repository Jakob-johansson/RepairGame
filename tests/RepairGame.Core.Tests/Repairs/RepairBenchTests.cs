using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Repairs;

public class RepairBenchTests
{
    private const double Unlucky = 0.0;
    private const double Lucky = 0.99;

    private sealed class FixedRandom(double value) : Random
    {
        public override double NextDouble() => value;
    }

    private static (RepairBench Bench, RepairJob Job, Workshop Workshop) CreateBench(
        ComponentType faulty = ComponentType.Battery,
        double roll = Lucky,
        int stock = 2)
    {
        var model = DeviceCatalog.PomeloX;
        var inventory = new Inventory();
        if (stock > 0)
            foreach (var type in model.Components)
                inventory.Add(PartKey.For(model, type), stock);

        var workshop = new Workshop(new Wallet(1000), PriceList.Default(), inventory: inventory);
        var job = new RepairJob("Kevin", "Something is wrong.", Device.CreateWithFault(model, faulty), 399);

        return (new RepairBench(job, workshop, new FixedRandom(roll)), job, workshop);
    }

    private static void OpenAndUnscrew(RepairBench bench)
    {
        bench.Use(Tool.HeatGun);
        bench.Use(Tool.PryTool);
        bench.Use(Tool.Screwdriver);
    }

    private static RepairResult FetchThenUse(RepairBench bench, Tool tool, ComponentType type)
    {
        bench.Fetch(type);
        return bench.Use(tool, type);
    }

    // --- Opening and closing ---

    [Fact]
    public void NewDevice_IsClosedAndWorksIfNothingIsBroken()
    {
        var device = new Device(DeviceCatalog.PomeloX, new[] { new Component(ComponentType.Battery) });

        Assert.True(device.Assembly.IsClosed);
        Assert.True(device.IsWorking);
    }

    [Fact]
    public void Pry_WithoutHeat_IsNotPossible()
    {
        var (bench, job, _) = CreateBench();

        var result = bench.Use(Tool.PryTool);

        Assert.Equal(RepairOutcome.NotPossible, result.Outcome);
        Assert.True(job.Device.Assembly.IsClosed);
    }

    [Fact]
    public void HeatThenPry_OpensDevice_AndOpenDeviceIsNotWorking()
    {
        var (bench, job, _) = CreateBench();

        bench.Use(Tool.HeatGun);
        var result = bench.Use(Tool.PryTool);

        Assert.Equal(RepairOutcome.Done, result.Outcome);
        Assert.True(job.Device.Assembly.IsOpen);
        Assert.False(job.Device.IsWorking);
    }

    [Fact]
    public void WrongTool_OnCase_DoesNothing()
    {
        var (bench, job, _) = CreateBench();

        var result = bench.Use(Tool.Tweezers);

        Assert.Equal(RepairOutcome.WrongTool, result.Outcome);
        Assert.True(job.Device.Assembly.IsClosed);
    }

    [Fact]
    public void Seal_WithComponentDisconnected_IsNotPossible()
    {
        var (bench, job, _) = CreateBench();
        OpenAndUnscrew(bench);
        bench.Use(Tool.Spudger, ComponentType.Battery);
        bench.Use(Tool.Screwdriver);

        var result = bench.Use(Tool.Adhesive);

        Assert.Equal(RepairOutcome.NotPossible, result.Outcome);
        Assert.True(job.Device.Assembly.IsOpen);
    }

    // --- Working on components ---

    [Fact]
    public void ComponentWork_BeforeShieldIsRemoved_IsNotPossible()
    {
        var (bench, _, _) = CreateBench();
        bench.Use(Tool.HeatGun);
        bench.Use(Tool.PryTool);

        var result = bench.Use(Tool.Spudger, ComponentType.Battery);

        Assert.Equal(RepairOutcome.NotPossible, result.Outcome);
    }

    [Fact]
    public void Remove_WhileConnected_IsNotPossible()
    {
        var (bench, job, _) = CreateBench();
        OpenAndUnscrew(bench);

        var result = bench.Use(Tool.Tweezers, ComponentType.Battery);

        Assert.Equal(RepairOutcome.NotPossible, result.Outcome);
        Assert.True(job.Device.Assembly.IsInstalled(ComponentType.Battery));
    }

    [Fact]
    public void Multimeter_RevealsBrokenComponent()
    {
        var (bench, job, _) = CreateBench(faulty: ComponentType.Battery);
        OpenAndUnscrew(bench);

        var result = bench.Use(Tool.Multimeter, ComponentType.Battery);

        Assert.Equal(RepairOutcome.Done, result.Outcome);
        Assert.True(job.Device.GetComponent(ComponentType.Battery).IsTested);
        Assert.Contains("broken", result.Message);
    }

    [Fact]
    public void FullBatteryReplacement_MakesDeviceWork()
    {
        var (bench, job, workshop) = CreateBench(faulty: ComponentType.Battery);

        var results = new[]
        {
            bench.Use(Tool.HeatGun),
            bench.Use(Tool.PryTool),
            bench.Use(Tool.Screwdriver),
            bench.Use(Tool.Spudger, ComponentType.Battery),
            bench.Use(Tool.Tweezers, ComponentType.Battery),
            FetchThenUse(bench, Tool.Tweezers, ComponentType.Battery),
            bench.Use(Tool.Spudger, ComponentType.Battery),
            bench.Use(Tool.Screwdriver),
            bench.Use(Tool.Adhesive)
        };

        Assert.All(results, r => Assert.Equal(RepairOutcome.Done, r.Outcome));
        Assert.True(job.Device.IsWorking);
        Assert.Equal(1, workshop.Inventory.GetCount(PartKey.For(DeviceCatalog.PomeloX, ComponentType.Battery)));
    }

    [Fact]
    public void Install_WithoutStock_PutsOriginalBack()
    {
        var (bench, job, _) = CreateBench(faulty: ComponentType.Battery, stock: 0);
        OpenAndUnscrew(bench);
        bench.Use(Tool.Spudger, ComponentType.Battery);
        bench.Use(Tool.Tweezers, ComponentType.Battery);

        var result = bench.Use(Tool.Tweezers, ComponentType.Battery);

        Assert.Equal(RepairOutcome.Done, result.Outcome);
        Assert.True(job.Device.Assembly.IsInstalled(ComponentType.Battery));
        Assert.True(job.Device.GetComponent(ComponentType.Battery).IsBroken);
    }

    // --- The tray with new parts ---

    private static void TakeOutBattery(RepairBench bench)
    {
        OpenAndUnscrew(bench);
        bench.Use(Tool.Spudger, ComponentType.Battery);
        bench.Use(Tool.Tweezers, ComponentType.Battery);
    }

    [Fact]
    public void Install_NeedsTheNewPartOnTheTray()
    {
        var (bench, job, workshop) = CreateBench(faulty: ComponentType.Battery);
        OpenAndUnscrew(bench);
        bench.Use(Tool.Multimeter, ComponentType.Battery);
        bench.Use(Tool.Spudger, ComponentType.Battery);
        bench.Use(Tool.Tweezers, ComponentType.Battery);

        var result = bench.Use(Tool.Tweezers, ComponentType.Battery);

        Assert.Equal(RepairOutcome.NotPossible, result.Outcome);
        Assert.Contains("shelf", result.Message);
        Assert.False(job.Device.Assembly.IsInstalled(ComponentType.Battery));

        bench.Fetch(ComponentType.Battery);
        bench.Use(Tool.Tweezers, ComponentType.Battery);

        Assert.True(job.Device.GetComponent(ComponentType.Battery).IsReplaced);
        Assert.Empty(workshop.Tray);
        Assert.Equal(1, workshop.ScrapParts);
    }

    [Fact]
    public void PartThatWorks_GoesBackInsteadOfTheNewOne()
    {
        var (bench, job, workshop) = CreateBench(faulty: ComponentType.Screen);
        OpenAndUnscrew(bench);
        bench.Use(Tool.Multimeter, ComponentType.Battery);
        bench.Use(Tool.Spudger, ComponentType.Battery);
        bench.Use(Tool.Tweezers, ComponentType.Battery);
        bench.Fetch(ComponentType.Battery);

        bench.Use(Tool.Tweezers, ComponentType.Battery);

        Assert.False(job.Device.GetComponent(ComponentType.Battery).IsReplaced);
        Assert.Single(workshop.Tray);
        Assert.Equal(0, workshop.ScrapParts);
    }

    [Fact]
    public void PartForAnotherModel_DoesNotFit()
    {
        var (bench, job, workshop) = CreateBench(stock: 0);
        var other = PartKey.For(DeviceCatalog.Qelvo3, ComponentType.Battery);
        workshop.Inventory.Add(other, 1);
        workshop.Fetch(other);
        TakeOutBattery(bench);

        bench.Use(Tool.Tweezers, ComponentType.Battery);

        Assert.False(bench.HasFetched(ComponentType.Battery));
        Assert.False(job.Device.GetComponent(ComponentType.Battery).IsReplaced);
        Assert.Equal([other], workshop.Tray);
    }

    // --- Risky mistakes ---

    [Fact]
    public void DisconnectingWithBatteryConnected_WhenUnlucky_FriesMotherboard()
    {
        var (bench, job, _) = CreateBench(faulty: ComponentType.Screen, roll: Unlucky);
        OpenAndUnscrew(bench);

        var result = bench.Use(Tool.Spudger, ComponentType.Screen);

        Assert.Equal(RepairOutcome.Damaged, result.Outcome);
        Assert.True(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
    }

    [Fact]
    public void DisconnectingWithBatteryConnected_WhenLucky_OnlyWarns()
    {
        var (bench, job, _) = CreateBench(faulty: ComponentType.Screen, roll: Lucky);
        OpenAndUnscrew(bench);

        var result = bench.Use(Tool.Spudger, ComponentType.Screen);

        Assert.Equal(RepairOutcome.Done, result.Outcome);
        Assert.Contains("battery is still connected", result.Message);
        Assert.False(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
    }

    [Fact]
    public void PryingWithScrewdriver_WhenUnlucky_CracksScreen()
    {
        var (bench, job, _) = CreateBench(faulty: ComponentType.Battery, roll: Unlucky);

        var result = bench.Use(Tool.Screwdriver);

        Assert.Equal(RepairOutcome.Damaged, result.Outcome);
        Assert.True(job.Device.GetComponent(ComponentType.Screen).IsBroken);
    }

    // --- Cleaning ---

    [Fact]
    public void Brush_CleansDirtyPort_WithoutOpening()
    {
        var model = DeviceCatalog.PomeloX;
        var workshop = new Workshop(new Wallet(1000), PriceList.Default(), inventory: new Inventory());
        var device = Device.CreateWithFault(model, ComponentType.ChargingPort, FaultType.Dirty);
        var job = new RepairJob("Lisa", "It only charges sometimes.", device, 149);
        var bench = new RepairBench(job, workshop, new FixedRandom(Lucky));

        var result = bench.Use(Tool.Brush, ComponentType.ChargingPort);

        Assert.Equal(RepairOutcome.Done, result.Outcome);
        Assert.True(device.Assembly.IsClosed);
        Assert.True(device.IsWorking);
    }

    [Fact]
    public void Brush_OnCleanComponent_IsNotPossible()
    {
        var (bench, _, _) = CreateBench(faulty: ComponentType.Battery);

        var result = bench.Use(Tool.Brush, ComponentType.ChargingPort);

        Assert.Equal(RepairOutcome.NotPossible, result.Outcome);
    }
}
