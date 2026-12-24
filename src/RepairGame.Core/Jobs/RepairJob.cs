using RepairGame.Core.Devices;

namespace RepairGame.Core.Jobs;

public class RepairJob
{
    /// <summary>Stands between the two problems when a customer has more than one.</summary>
    public const string OneMoreThing = "Oh, and one more thing.";

    public string CustomerName { get; }
    public string Complaint { get; }

    /// <summary>For the ticket on the bench, where there is only room for the first problem.</summary>
    public string ShortComplaint => Complaint.Split($" {OneMoreThing}")[0];
    public bool HasSecondComplaint => Complaint.Contains(OneMoreThing);

    public Device Device { get; }
    public int Price { get; private set; }
    public bool IsQuickFix { get; private init; }
    public bool IsCompleted { get; private set; }

    /// <summary>What was wrong when the customer came in, or null if nothing was. Remembered after the repair.</summary>
    public ComponentType? FirstFault { get; private init; }

    /// <summary>True when somebody else has already tried to repair it, and made it worse.</summary>
    public bool IsRescue { get; }

    public RepairJob(string customerName, string complaint, Device device, int price, bool isRescue = false)
    {
        IsRescue = isRescue;
        CustomerName = customerName;
        Complaint = complaint;
        Device = device;
        Price = price;
        IsQuickFix = device.Components.Any(c => c.IsDirty)
            && device.Components.All(c => !c.IsBroken);

        // A job from a save may already be repaired, so replaced parts count too.
        FirstFault = device.Components.FirstOrDefault(c => c.IsBroken || c.IsDirty || c.IsReplaced)?.Type;
    }

    /// <summary>
    /// A job from a save. What it was from the start can't be read from the device any more,
    /// because a port that has been cleaned looks like one that was never dirty.
    /// </summary>
    internal static RepairJob Restore(
        string customerName, string complaint, Device device, int price, bool isRescue, bool isQuickFix, ComponentType? firstFault) =>
        new(customerName, complaint, device, price, isRescue) { IsQuickFix = isQuickFix, FirstFault = firstFault };

    /// <summary>The player agreed to do it for less.</summary>
    internal void LowerPrice(int price) => Price = price;

    public void Complete()
    {
        if (IsCompleted)
            throw new InvalidOperationException("The job is already completed.");

        if (!Device.IsWorking)
            throw new InvalidOperationException("The device is not repaired yet.");

        IsCompleted = true;
    }
}
