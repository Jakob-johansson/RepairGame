using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Story;

/// <summary>Grandma Inga, the first customer and the first regular. Her first repair is also the tutorial.</summary>
public static class IngaStory
{
    public const string CustomerName = "Grandma Inga";
    public const int DaysBetweenVisits = 2;

    public const string PickupDialogue = "inga_pickup";
    public const string SecondPickupDialogue = "inga_second_pickup";
    public const string ThirdVisitDialogue = "inga_third_visit";

    /// <summary>Here she tells the player about Sune, who sells used phones.</summary>
    public const string SellerDialogue = "inga_seller";

    /// <summary>
    /// She comes back every morning until she has got her phone back, so the story can't be lost by
    /// turning her away. After that she returns a couple of days after each pickup.
    /// </summary>
    public static bool ShouldVisit(Workshop workshop, int dayNumber, IReadOnlySet<string> seenDialogues)
    {
        if (workshop.RepairShelf.Any(d => d.Job.CustomerName == CustomerName))
            return false;

        return !seenDialogues.Contains(PickupDialogue)
            || dayNumber >= workshop.Relationships.GetLastPickupDay(CustomerName) + DaysBetweenVisits;
    }

    /// <summary>Always the same old phone, but a new problem each time.</summary>
    public static RepairJob CreateJob(PriceList priceList, double priceMultiplier, IReadOnlySet<string> seenDialogues)
    {
        // The first repair only needs a part that Dad left on the shelf.
        var (fault, complaint) =
            !seenDialogues.Contains(PickupDialogue) ? (ComponentType.ChargingPort, "It won't charge anymore, dear.")
            : !seenDialogues.Contains(SecondPickupDialogue) ? (ComponentType.Battery, "It falls asleep when I'm talking.")
            : !seenDialogues.Contains(ThirdVisitDialogue) ? (ComponentType.Screen, "It fell in the dough. Half of it is black.")
            : (ComponentType.Battery, "It's tired again, just like me.");

        var model = DeviceCatalog.Qelvo3;
        var price = (int)Math.Round(priceList.GetRepairPrice(model, fault) * priceMultiplier);

        return new RepairJob(CustomerName, complaint, Device.CreateWithFault(model, fault), price);
    }
}
