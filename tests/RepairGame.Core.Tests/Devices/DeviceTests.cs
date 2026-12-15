using RepairGame.Core.Devices;

namespace RepairGame.Core.Tests.Devices;

public class DeviceTests
{
    private static Device CreatePhoneWithBrokenBattery() => new(DeviceCatalog.PomeloX, new[]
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

    [Fact]
    public void Constructor_WithComponentTheModelDoesNotHave_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Device(DeviceCatalog.Qelvo3, new[]
        {
            new Component(ComponentType.Camera)
        }));
    }

    [Fact]
    public void CreateWithFault_HasAllModelComponentsAndBreaksOnlyOne()
    {
        var phone = Device.CreateWithFault(DeviceCatalog.Qelvo4Pro, ComponentType.Camera);

        Assert.Equal(DeviceCatalog.Qelvo4Pro.Components.Count, phone.Components.Count);
        Assert.Single(phone.Components, c => c.IsBroken);
        Assert.True(phone.GetComponent(ComponentType.Camera).IsBroken);
    }

    [Fact]
    public void CreateWithFault_WithComponentTheModelDoesNotHave_Throws()
    {
        Assert.Throws<ArgumentException>(
     () => Device.CreateWithFault(DeviceCatalog.Qelvo3, ComponentType.Camera));
    }

    [Fact]
    public void DirtyComponent_StopsDeviceWorkingButIsNotBroken()
    {
        var phone = Device.CreateWithFault(DeviceCatalog.PomeloX, ComponentType.ChargingPort, FaultType.Dirty);
        var port = phone.GetComponent(ComponentType.ChargingPort);

        Assert.True(port.IsDirty);
        Assert.False(port.IsBroken);
        Assert.False(phone.IsWorking);
    }
}
