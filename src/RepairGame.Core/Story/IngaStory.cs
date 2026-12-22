using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Story;

/// <summary>Grandma Inga, the first customer. Her repair is also the tutorial.</summary>
public static class IngaStory
{
    public const string CustomerName = "Grandma Inga";
    public const string PickupDialogue = "inga_pickup";

    /// <summary>
    /// She is first in line every morning until she has got her phone back,
    /// so the story can't be lost by turning her away.
    /// </summary>
    public static bool ShouldVisit(Workshop workshop, IReadOnlySet<string> seenDialogues) =>
        !seenDialogues.Contains(PickupDialogue)
        && workshop.RepairShelf.All(d => d.Job.CustomerName != CustomerName);

    /// <summary>A charging port on the cheapest phone. Dad left exactly that part on the shelf.</summary>
    public static RepairJob CreateJob(PriceList priceList, double priceMultiplier)
    {
        var model = DeviceCatalog.Qelvo3;
        var device = Device.CreateWithFault(model, ComponentType.ChargingPort);
        var price = (int)Math.Round(priceList.GetRepairPrice(model, ComponentType.ChargingPort) * priceMultiplier);

        return new RepairJob(CustomerName, "It won't charge anymore, dear.", device, price);
    }
}
