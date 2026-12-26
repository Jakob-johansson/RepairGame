using RepairGame.Core.Repairs;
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
    public void AllModels_HavePowerAndACover()
    {
        Assert.All(DeviceCatalog.All, model =>
        {
            Assert.Contains(model.PowerPart, model.Components);
            Assert.Contains(HandsOnRepair.CoverOf(model), model.Components);
            Assert.Contains(HandsOnRepair.DustyPartOf(model), model.Components);
        });
    }
}
