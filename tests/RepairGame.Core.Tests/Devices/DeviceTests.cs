using RepairGame.Core.Devices;

namespace RepairGame.Core.Tests.Devices;

public class DeviceTests
{
    private static Device CreatePhoneWithBrokenBattery() => new("Fyxa 3", new[]
    {
        new Component(ComponentType.Battery, isBroken: true),
        new Component(ComponentType.Screen),
        new Component(ComponentType.ChargingPort)
    });

    [Fact]
    public void Device_WithBrokenComponent_IsNotWorking()
    {
        var phone = CreatePhoneWithBrokenBattery();

        Assert.False(phone.IsWorking);
    }

    [Fact]
    public void ReplacingBrokenComponent_MakesDeviceWork()
    {
        var phone = CreatePhoneWithBrokenBattery();

        phone.ReplaceComponent(ComponentType.Battery);

        Assert.True(phone.IsWorking);
    }

    [Fact]
    public void ReplacingMissingComponent_Throws()
    {
        var phone = CreatePhoneWithBrokenBattery();

        Assert.Throws<InvalidOperationException>(
            () => phone.ReplaceComponent(ComponentType.Motherboard));
    }
}