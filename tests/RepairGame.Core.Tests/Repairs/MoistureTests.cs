using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Repairs;

public class MoistureTests
{
    private readonly Workshop _workshop = new(new Wallet(5000), PriceList.Default());

    private static RepairJob CreateJob(ComponentType wet) =>
        new("Oskar", "It was in my pocket. So was the rain.", Device.CreateWithFault(DeviceCatalog.Phones[0], wet, FaultType.Corroded), 1000);

    private HandsOnRepair Open(RepairJob job)
    {
        var repair = new HandsOnRepair(job, _workshop, new Random(1));
        repair.Heat();
        repair.Open();
        repair.RemoveShield();
        return repair;
    }

    [Fact]
    public void GreenContacts_OnlyNeedABrush()
    {
        var job = CreateJob(ComponentType.Battery);
        Assert.False(job.IsQuickFix);

        var repair = Open(job);
        Assert.Equal(RepairOutcome.Done, repair.Clean(ComponentType.Battery).Outcome);
        HandsOnRepairTests.PutTogether(repair);

        Assert.True(job.IsDone);
        Assert.True(job.IsCleanJob);
        Assert.Equal(100, job.Tip);
        Assert.True(_workshop.HasCleaned(ComponentType.Battery));
        Assert.Contains("Green contacts", Assert.Single(RepairLog.Lines(_workshop)));
    }

    [Fact]
    public void GreenContacts_CannotBeReachedThroughTheCase()
    {
        var job = CreateJob(ComponentType.ChargingPort);
        Assert.Equal(RepairOutcome.NotPossible, new HandsOnRepair(job, _workshop, new Random(1)).Clean(ComponentType.ChargingPort).Outcome);
        Assert.False(job.Device.IsWorking);
    }

    [Fact]
    public void SwappingThePart_AlsoWorks_ButWastesIt()
    {
        var job = CreateJob(ComponentType.Battery);
        var repair = Open(job);
        repair.TakeOut(ComponentType.Battery);
        repair.Fit(ComponentType.Battery);
        HandsOnRepairTests.PutTogether(repair);

        Assert.True(job.IsDone);
        Assert.Equal(1, job.WastedParts);
        Assert.Equal(0, job.Tip);
        Assert.Equal(0, _workshop.GetExperience(ComponentType.Battery));
    }

    [Theory]
    [InlineData(ComponentType.Battery)]
    [InlineData(ComponentType.Screen)]
    [InlineData(ComponentType.ChargingPort)]
    [InlineData(ComponentType.Motherboard)]
    [InlineData(ComponentType.Camera)]
    [InlineData(ComponentType.Keyboard)]
    [InlineData(ComponentType.Fan)]
    public void TheMeter_ShowsThreeDifferentThings(ComponentType type)
    {
        var model = DeviceCatalog.All.First(m => m.Components.Contains(type));
        double Read(Device device) => double.Parse(
            new string(Diagnosis.Measure(new RepairJob("Oskar", "?", device, 500), type).TakeWhile(c => char.IsDigit(c) || c == '.').ToArray()),
            System.Globalization.CultureInfo.InvariantCulture);

        var broken = Read(Device.CreateWithFault(model, type));
        var green = Read(Device.CreateWithFault(model, type, FaultType.Corroded));
        var healthy = Read(Device.CreateWorking(model));
        Assert.True(broken < green && green < healthy, $"{broken} {green} {healthy}");
    }

    [Fact]
    public void Brushing_MakesTheOldReadingWorthless()
    {
        var job = CreateJob(ComponentType.Battery);
        var repair = Open(job);
        repair.Measure(ComponentType.Battery);
        repair.Clean(ComponentType.Battery);
        Assert.False(job.Device.GetComponent(ComponentType.Battery).IsMeasured);
    }

    [Fact]
    public void TheOldWay_CanBrushToo_AndTheGuideKnows()
    {
        var job = CreateJob(ComponentType.Battery);
        var bench = new RepairBench(job, _workshop, new Random(1));
        for (var i = 0; i < 30 && !job.Device.IsWorking; i++)
        {
            var step = RepairGuide.NextStep(job.Device, _ => false, _ => false);
            Assert.NotNull(step.Tool);
            bench.Use(step.Tool!.Value, step.Target);
        }

        Assert.True(job.IsDone);
        Assert.Equal(1, _workshop.Inventory.GetCount(PartKey.For(job.Device.Model, ComponentType.Battery)));
    }

    [Fact]
    public void Accidents_CostTheTip()
    {
        var job = CreateJob(ComponentType.ChargingPort);
        for (var seed = 0; job.Accidents == 0; seed++)
        {
            job = CreateJob(ComponentType.ChargingPort);
            var repair = new HandsOnRepair(job, _workshop, new Random(seed));
            repair.Heat();
            repair.Open();
            repair.RemoveShield();
            repair.TakeOut(ComponentType.ChargingPort);
        }

        Assert.False(job.IsCleanJob);
        Assert.Equal(0, job.Tip);
    }

    [Fact]
    public void AnEverydayFault_GivesNoTip()
    {
        var job = new RepairJob("Oskar", "It dies after an hour.", Device.CreateWithFault(DeviceCatalog.Phones[0], ComponentType.Battery), 1000);
        Assert.Equal(0, job.Tip);
    }
}
