using RepairGame.Core.Apps;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

namespace RepairGame.Core.Jobs;

public class RepairJob
{
    /// <summary>Stands between the two problems when a customer has more than one.</summary>
    public const string OneMoreThing = "Oh, and one more thing.";

    public string CustomerName { get; }
    public string Complaint { get; }

    /// <summary>Stands before what the customer believes is wrong. They are right about half the time.</summary>
    public const string Guess = "I think it's";

    /// <summary>For the ticket on the bench, where there is only room for the first problem.</summary>
    public string ShortComplaint => (Lie is null ? Complaint : Complaint[..^(Lie.Claim.Length + 1)]).Split($" {OneMoreThing}")[0].Split($" {Guess}")[0];
    public bool HasSecondComplaint => Complaint.Contains(OneMoreThing);

    public Device Device { get; }
    public int Price { get; private set; }
    public bool IsQuickFix { get; private init; }
    public bool IsCompleted { get; private set; }

    /// <summary>New parts that replaced something that still worked.</summary>
    public int WastedParts { get; internal set; }

    /// <summary>Parts the player broke along the way.</summary>
    public int Accidents { get; internal set; }

    /// <summary>The right diagnosis and nothing broken on the way.</summary>
    public bool IsCleanJob => WastedParts == 0 && Accidents == 0;

    /// <summary>There are scratches on it from its last life, and the customer notices.</summary>
    public bool HasUsedParts => Device.Components.Any(c => c.IsUsed);

    /// <summary>The customer couldn't say exactly what was wrong, so it took a real diagnosis.</summary>
    public bool IsTricky { get; private init; }

    /// <summary>A little extra for finding a tricky fault without guessing.</summary>
    public const double TipShare = 0.1;

    /// <summary>What the customer pays on top of the price, in whole tens.</summary>
    public int Tip => IsTricky && IsCleanJob && !HasUsedParts ? (int)Math.Round(Price * TipShare / 10) * 10 : 0;

    /// <summary>What was wrong when the customer came in, or null if nothing was. Remembered after the repair.</summary>
    public ComponentType? FirstFault { get; private init; }

    /// <summary>True when somebody else has already tried to repair it, and made it worse.</summary>
    public bool IsRescue { get; }

    /// <summary>The visit in <see cref="Story.CustomerStories"/> that this job belongs to, or null for everyday jobs.</summary>
    public string? StoryId { get; internal init; }

    /// <summary>What the customer said that isn't true, or null for all the honest ones.</summary>
    public WhiteLie? Lie { get; }

    /// <summary>The device has been open, so the player knows better.</summary>
    public bool IsLieFound { get; internal set; }

    /// <summary>What is confusing on the phone, or null when it's the phone itself that needs repairing.</summary>
    public AppHelp? AppHelp { get; }

    /// <summary>The device works, and the customer has said yes if it was about apps.</summary>
    public bool IsDone => Device.IsWorking && AppHelp is null or { IsApproved: true };

    public RepairJob(string customerName, string complaint, Device device, int price, bool isRescue = false, AppHelp? appHelp = null)
    {
        AppHelp = appHelp;
        IsRescue = isRescue;
        CustomerName = customerName;
        Complaint = complaint;
        Lie = WhiteLies.In(complaint);
        Device = device;
        Price = price;
        IsQuickFix = appHelp is not null
            || device.Components.Any(c => c.IsDirty || c.Need is FaultType.OffCentre or FaultType.StuckDisc)
                && device.Components.All(c => !c.IsFaulty && !c.IsReplaced && !c.IsUsed && c.Need != FaultType.DryPaste);

        IsTricky = isRescue || HasSecondComplaint || Diagnosis.VagueWish(this) is not null
            || device.Components.Any(c => c.IsCorroded || c.Need is FaultType.DryPaste or FaultType.Leaking);

        // A job from a save may already be repaired, so replaced parts count too.
        FirstFault = device.Components.FirstOrDefault(c => c.HasFault || c.IsChanged)?.Type;
    }

    /// <summary>
    /// A job from a save. What it was from the start can't be read from the device any more,
    /// because a port that has been cleaned looks like one that was never dirty.
    /// </summary>
    internal static RepairJob Restore(
        string customerName, string complaint, Device device, int price, bool isRescue, bool isQuickFix, ComponentType? firstFault,
        bool isTricky = false, string? storyId = null) =>
        new(customerName, complaint, device, price, isRescue) { IsQuickFix = isQuickFix, FirstFault = firstFault, IsTricky = isTricky, StoryId = storyId };

    /// <summary>Breaks a part by accident.</summary>
    internal void Break(ComponentType type)
    {
        Device.GetComponent(type).Break();
        Accidents++;
        if (type == ComponentType.Motherboard)
            Device.Board = null; // something new has broken on it
    }

    /// <summary>The player agreed to do it for less.</summary>
    internal void LowerPrice(int price) => Price = price;

    public void Complete()
    {
        if (IsCompleted)
            throw new InvalidOperationException("The job is already completed.");

        if (!IsDone)
            throw new InvalidOperationException("The device is not repaired yet.");

        IsCompleted = true;
    }
}
