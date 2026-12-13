namespace RepairGame.Core.Shop;

public class ShopUpgrades
{

    private readonly HashSet<UpgradeType> _owned = new();

    public IReadOnlyCollection<UpgradeType> Owned => _owned;

    public double PatienceMultiplier => Has(UpgradeType.WaitingChairs) ? 1.3 : 1.0;
    public double ArrivalGapMultiplier => Has(UpgradeType.ShopSign) ? 0.8 : 1.0;
    public double PartCostMultiplier => Has(UpgradeType.BulkSupplier) ? 0.8 : 1.0;
    public double PriceMultiplier => Has(UpgradeType.Renovation) ? 1.1 : 1.0;

    public bool Has(UpgradeType type) => _owned.Contains(type);

    internal void Add(UpgradeType type)
    {
        if (!_owned.Add(type))
        {
            throw new InvalidOperationException($"{type} is already woned.");
        }
    }
}
