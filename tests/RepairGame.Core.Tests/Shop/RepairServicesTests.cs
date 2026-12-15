using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Shop;

public class RepairServicesTests
{
    private static Workshop CreateWorkshop(int reputation = Reputation.StartingValue) =>
        new(new Wallet(10_000), PriceList.Default(), new Reputation(reputation));

    [Fact]
    public void FirstDay_OffersOnlyBatteryAndChargingPort()
    {
        var offered = RepairServices.Offered(1, CreateWorkshop());

        Assert.Equal(
            new[] { ComponentType.Battery, ComponentType.ChargingPort }.OrderBy(t => t),
            offered.OrderBy(t => t));
    }

    [Fact]
    public void Screen_UnlocksOnDayThree()
    {
        var workshop = CreateWorkshop();

        Assert.False(RepairServices.IsOffered(ComponentType.Screen, RepairServices.ScreenUnlockDay - 1, workshop));
        Assert.True(RepairServices.IsOffered(ComponentType.Screen, RepairServices.ScreenUnlockDay, workshop));
    }

    [Fact]
    public void Screen_UnlocksEarlyWithReputation()
    {
        var workshop = CreateWorkshop(reputation: RepairServices.ScreenUnlockReputation);

        Assert.True(RepairServices.IsOffered(ComponentType.Screen, 1, workshop));
    }

    [Fact]
    public void Camera_NeedsReputation()
    {
        Assert.False(RepairServices.IsOffered(ComponentType.Camera, 10,
            CreateWorkshop(reputation: RepairServices.CameraUnlockReputation - 1)));
        Assert.True(RepairServices.IsOffered(ComponentType.Camera, 10,
            CreateWorkshop(reputation: RepairServices.CameraUnlockReputation)));
    }

    [Fact]
    public void Motherboard_NeedsMicroSolderingStation()
    {
        var workshop = CreateWorkshop(reputation: 100);

        Assert.False(RepairServices.IsOffered(ComponentType.Motherboard, 10, workshop));

        workshop.BuyUpgrade(UpgradeType.MicroSolderingStation);

        Assert.True(RepairServices.IsOffered(ComponentType.Motherboard, 10, workshop));
    }
}
