using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Story;

/// <summary>Viggo runs FixItFast. His own old phone is a model that head office doesn't allow him to repair.</summary>
public static class ViggoStory
{
    public const string Name = "Viggo";

    /// <summary>Here he asks whether he can come by with his phone.</summary>
    public const string PhoneDialogue = "viggo_phone";

    /// <summary>He comes back every morning until the phone is fixed, so the story can't be lost by turning him away.</summary>
    public static bool ShouldVisit(Workshop workshop, IReadOnlySet<string> seenDialogues) =>
        seenDialogues.Contains(PhoneDialogue)
        && workshop.Relationships.GetLastPickupDay(Name) == 0
        && workshop.RepairShelf.All(d => d.Job.CustomerName != Name);

    public static RepairJob CreateJob(PriceList priceList, double priceMultiplier)
    {
        var model = DeviceCatalog.Qelvo3;
        var price = (int)Math.Round(priceList.GetRepairPrice(model, ComponentType.Battery) * priceMultiplier);

        return new RepairJob(Name, "It dies in the middle of a call.",
            Device.CreateWithFault(model, ComponentType.Battery), price);
    }
}
