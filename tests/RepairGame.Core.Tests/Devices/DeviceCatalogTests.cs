using RepairGame.Core.Devices;

namespace RepairGame.Core.Tests.Devices;

public class DeviceCatalogTests
{
    [Fact]
    public void AllModels_HaveUniqueIds()
    {
        var ids = DeviceCatalog.All.Select(m => m.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Get_ReturnsModelById()
    {
        Assert.Same(DeviceCatalog.PomeloX, DeviceCatalog.Get("pomelo-x"));
    }

    [Fact]
    public void AllModels_HaveBatteryAndScreen()
    {
        Assert.All(DeviceCatalog.All, model =>
        {
            Assert.Contains(ComponentType.Battery, model.Components);
            Assert.Contains(ComponentType.Screen, model.Components);
        });
    }
}
