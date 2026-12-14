using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Shop;

public class Workshop
{
    private readonly PriceList _priceList;

    public Wallet Wallet { get; }
    public Reputation Reputation { get; }
    public ShopUpgrades Upgrades { get; } = new();

    public double PriceMultiplier => Reputation.PriceMultiplier * Upgrades.PriceMultiplier;
    public double ArrivalGapMultiplier => Reputation.ArrivalGapMultiplier * Upgrades.ArrivalGapMultiplier;

    public Workshop(Wallet wallet, PriceList priceList, Reputation? reputation = null)
    {
        Wallet = wallet;
        _priceList = priceList;
        Reputation = reputation ?? new Reputation();
    }

    public int GetPartCost(DeviceModel model, ComponentType type) =>
    (int)Math.Round(_priceList.GetPartCost(model, type) * Upgrades.PartCostMultiplier);

    public bool CanReplace(RepairJob job, ComponentType type) =>
        !job.Device.GetComponent(type).IsReplaced
        && Wallet.CanAfford(GetPartCost(job.Device.Model, type));

    public void ReplaceComponent(RepairJob job, ComponentType type)
    {
        var cost = GetPartCost(job.Device.Model, type);

        if (!Wallet.CanAfford(cost))
            throw new InvalidOperationException("Not enough money for that part.");

        job.Device.ReplaceComponent(type);
        Wallet.Spend(cost);
    }

    public void CompleteJob(RepairJob job)
    {
        job.Complete();
        Wallet.Earn(job.Price);
    }

    public bool CanBuy(UpgradeType type)
    {
        var upgrade = UpgradeCatalog.Get(type);

        return !Upgrades.Has(type)
            && Reputation.Value >= upgrade.RequiredReputation
            && Wallet.CanAfford(upgrade.Cost);
    }

    public void BuyUpgrade(UpgradeType type)
    {
        var upgrade = UpgradeCatalog.Get(type);

        if (!CanBuy(type))
            throw new InvalidOperationException($"Cannot buy {upgrade.Name}.");

        Wallet.Spend(upgrade.Cost);
        Upgrades.Add(type);
    }
}
