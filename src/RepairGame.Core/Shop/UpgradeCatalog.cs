namespace RepairGame.Core.Shop;

public static class UpgradeCatalog
{
    public static IReadOnlyList<Upgrade> All { get; } = new[]
    {
            new Upgrade(UpgradeType.WaitingChairs, "Waiting chairs","Customers wait 30% longer.", 800, 0),
            new Upgrade(UpgradeType.ShopSign, "New shop sign", "20% more customers.", 1200, 35),
            new Upgrade(UpgradeType.BulkSupplier, "Bulk supplier deal","Parts cost 20% less.", 1500, 40),
            new Upgrade(UpgradeType.Renovation, "Renovation","Customers pay 10% more.",2500,50),
            new Upgrade(UpgradeType.MicroSolderingStation, "Micro-soldering station", "Take on motherboard repairs.", 3000, 40)
        };

    public static Upgrade Get(UpgradeType type) => All.Single(u => u.Type == type);
}
