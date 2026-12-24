using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Repairs;

public class RepairGuideTests
{
    private static (RepairBench Bench, Workshop Workshop) CreateBench(
        DeviceModel model, ComponentType fault, FaultType type = FaultType.Broken, bool stocked = true)
    {
        var inventory = new Inventory();
        if (stocked)
            foreach (var component in model.Components)
                inventory.Add(PartKey.For(model, component), 5);

        var workshop = new Workshop(new Wallet(1000), PriceList.Default(), inventory: inventory);
        var job = new RepairJob("Inga", "", Device.CreateWithFault(model, fault, type), 100);
        return (new RepairBench(job, workshop, new Random(1)), workshop);
    }

    private static RepairStep Next(RepairBench bench) =>
        RepairGuide.NextStep(bench.Job.Device, type => bench.GetStock(type) > 0, bench.HasFetched);

    private static void FollowGuide(RepairBench bench)
    {
        for (var i = 0; i < 40 && !bench.Job.Device.IsWorking; i++)
        {
            var step = Next(bench);
            if (step.Fetch is { } part)
            {
                bench.Fetch(part);
                continue;
            }

            Assert.NotNull(step.Tool);
            Assert.Equal(RepairOutcome.Done, bench.Use(step.Tool.Value, step.Target).Outcome);
        }

        Assert.True(bench.Job.Device.IsWorking);
    }

    public static TheoryData<string, ComponentType> EveryRepair()
    {
        var data = new TheoryData<string, ComponentType>();
        foreach (var model in DeviceCatalog.All)
            foreach (var type in model.Components)
                data.Add(model.Id, type);
        return data;
    }

    [Theory]
    [MemberData(nameof(EveryRepair))]
    public void FollowingTheGuide_FixesEveryRepairWithoutMistakes(string modelId, ComponentType fault)
    {
        var (bench, _) = CreateBench(DeviceCatalog.Get(modelId), fault);

        FollowGuide(bench);

        Assert.Single(bench.Job.Device.Components, c => c.IsReplaced);
    }

    [Fact]
    public void FollowingTheGuide_CleansLintWithoutOpeningThePhone()
    {
        var (bench, _) = CreateBench(DeviceCatalog.Qelvo3, ComponentType.ChargingPort, FaultType.Dirty);

        Assert.Equal(Tool.Brush, Next(bench).Tool);
        FollowGuide(bench);
    }

    [Fact]
    public void Guide_RecoversWhenThePlayerTookOutTheWrongParts()
    {
        var (bench, _) = CreateBench(DeviceCatalog.Qelvo3, ComponentType.ChargingPort);
        bench.Use(Tool.HeatGun);
        bench.Use(Tool.PryTool);
        bench.Use(Tool.Screwdriver);
        bench.Use(Tool.Spudger, ComponentType.Battery);
        bench.Use(Tool.Tweezers, ComponentType.Battery);
        bench.Use(Tool.Spudger, ComponentType.Screen);
        bench.Use(Tool.Screwdriver);

        FollowGuide(bench);
    }

    [Fact]
    public void MissingPart_TellsThePlayerToOrderIt()
    {
        var (bench, _) = CreateBench(DeviceCatalog.Qelvo3, ComponentType.Battery, stocked: false);
        bench.Use(Tool.HeatGun);
        bench.Use(Tool.PryTool);
        bench.Use(Tool.Screwdriver);
        bench.Use(Tool.Multimeter, ComponentType.Battery);

        var step = Next(bench);

        Assert.Null(step.Tool);
        Assert.Contains("Order one", step.Text);
    }
}
