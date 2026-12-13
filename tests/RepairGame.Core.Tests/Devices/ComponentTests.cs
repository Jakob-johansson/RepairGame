using RepairGame.Core.Devices;

namespace RepairGame.Core.Tests.Devices;

public class ComponentTests
{
    [Fact]
    public void Test_OnBrokenComponent_ReturnsFalseAndMarksTested()
    {
        var component = new Component(ComponentType.Battery, isBroken: true);

        var works = component.Test();

        Assert.False(works);
        Assert.True(component.IsTested);
    }

    [Fact]
    public void Test_OnWorkingComponent_ReturnsTrue()
    {
        var component = new Component(ComponentType.Screen);

        Assert.True(component.Test());
    }

    [Fact]
    public void Replace_MakesComponentWork()
    {
        var component = new Component(ComponentType.ChargingPort, isBroken: true);

        component.Replace();

        Assert.False(component.IsBroken);
    }

    [Fact]
    public void Replace_Twice_Throws()
    {
        var component = new Component(ComponentType.Battery, isBroken: true);
        component.Replace();

        Assert.Throws<InvalidOperationException>(() => component.Replace());
    }
}