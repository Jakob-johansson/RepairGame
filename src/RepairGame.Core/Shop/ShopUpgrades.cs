namespace RepairGame.Core.Shop;

public class ShopUpgrades
{

    private readonly HashSet<UpgradeType> _owned = new();

    public IReadOnlyCollection<UpgradeType> Owned => _owned;

    public double PatienceMultiplier => (Has(UpgradeType.WaitingChairs) ? 1.3 : 1.0) * (Has(UpgradeType.GrandShop) ? 1.2 : 1.0);
    public double ArrivalGapMultiplier => (Has(UpgradeType.ShopSign) ? 0.9 : 1.0) * (Has(UpgradeType.Expansion) ? 0.95 : 1.0);
    public double PartCostMultiplier => Has(UpgradeType.BulkSupplier) ? 0.8 : 1.0;
    public double PriceMultiplier => (Has(UpgradeType.Renovation) ? 1.1 : 1.0) * (Has(UpgradeType.GrandShop) ? 1.1 : 1.0);

    /// <summary>How far the shop has come: 0 is Dad's old shop, 1 renovated, 2 expanded, 3 the grand shop.</summary>
    public int ShopStage =>
        Has(UpgradeType.GrandShop) ? 3 : Has(UpgradeType.Expansion) ? 2 : Has(UpgradeType.Renovation) ? 1 : 0;

    public bool Has(UpgradeType type) => _owned.Contains(type);

    internal void Add(UpgradeType type)
    {
        if (!_owned.Add(type))
        {
            throw new InvalidOperationException($"{type} is already owned.");
        }
    }
}
