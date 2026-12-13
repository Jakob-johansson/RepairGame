using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Shop;

public class Workshop
{
    private readonly PriceList _priceList;

    public Wallet Wallet { get; }
    public Reputation Reputation { get; }

    public Workshop(Wallet wallet, PriceList priceList, Reputation? reputation = null)
    {
        Wallet = wallet;
        _priceList = priceList;
        Reputation = reputation ?? new Reputation();
    }
    public int GetPartCost(ComponentType type) => _priceList.GetPartCost(type);

    public bool CanReplace(RepairJob job, ComponentType type) =>
        !job.Device.GetComponent(type).IsReplaced
        && Wallet.CanAfford(GetPartCost(type));

    public void ReplaceComponent(RepairJob job, ComponentType type)
    {
        var cost = GetPartCost(type);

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
}
