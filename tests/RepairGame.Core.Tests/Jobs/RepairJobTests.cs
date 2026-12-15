using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Tests.Jobs;

public class RepairJobTests
{
    private static RepairJob CreateJobWithBrokenScreen() => new(
        "Agneta",
        "The screen flickers.",
        new Device(DeviceCatalog.PomeloX, new[]
        {
            new Component(ComponentType.Screen, isBroken: true),
            new Component(ComponentType.Battery)
        }),
        price: 899);

    [Fact]
    public void Complete_WhenDeviceIsBroken_Throws()
    {
        var job = CreateJobWithBrokenScreen();

        Assert.Throws<InvalidOperationException>(() => job.Complete());
    }

    [Fact]
    public void Complete_AfterRepair_MarksJobCompleted()
    {
        var job = CreateJobWithBrokenScreen();
        job.Device.ReplaceComponent(ComponentType.Screen);

        job.Complete();

        Assert.True(job.IsCompleted);
    }

    [Fact]
    public void Complete_Twice_Throws()
    {
        var job = CreateJobWithBrokenScreen();
        job.Device.ReplaceComponent(ComponentType.Screen);
        job.Complete();

        Assert.Throws<InvalidOperationException>(() => job.Complete());
    }

    [Fact]
    public void Job_IsQuickFixOnlyWhenDeviceIsDirtyButNotBroken()
    {
        var dirty = new RepairJob("Lisa", "It only charges sometimes.",
            Device.CreateWithFault(DeviceCatalog.PomeloX, ComponentType.ChargingPort, FaultType.Dirty), 149);
        var broken = new RepairJob("Kevin", "It dies after an hour.",
            Device.CreateWithFault(DeviceCatalog.PomeloX, ComponentType.Battery), 399);

        Assert.True(dirty.IsQuickFix);
        Assert.False(broken.IsQuickFix);
    }
}
