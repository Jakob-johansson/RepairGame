using RepairGame.Core.Devices;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Stock;

public class PartKeyTests
{
    [Fact]
    public void For_UsesModelIdAndComponent()
    {
        var part = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);

        Assert.Equal(DeviceCatalog.PomeloX.Id, part.ModelId);
        Assert.Equal(ComponentType.Screen, part.Component);
    }

    [Fact]
    public void DisplayName_CombinesModelNameAndComponent()
    {
        var part = PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen);

        Assert.Equal($"{DeviceCatalog.PomeloX.Name} Screen", part.DisplayName);
    }
}
