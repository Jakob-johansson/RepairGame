using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Refurbishing;

/// <summary>A phone the player has bought to repair and sell.</summary>
public class OwnPhone
{
    public const string OwnerName = "Your own";

    /// <summary>The bench works with jobs, so the phone is a job without a customer. The price is what it sells for.</summary>
    public RepairJob Job { get; }

    public int BoughtFor { get; }
    public bool IsInWindow { get; internal set; }

    /// <summary>What somebody left on it, see <see cref="Story.PhoneMemories"/>, or null.</summary>
    public string? MemoryId { get; internal set; }

    public Device Device => Job.Device;
    public AskingPrice Asking { get; internal set; }
    public int SalePrice => PriceAt(Asking);

    /// <summary>What it would sell for at this price level, in whole tens.</summary>
    public int PriceAt(AskingPrice asking) => (int)Math.Round(Job.Price * asking.PriceMultiplier() / 10) * 10;

    /// <summary>Sune takes back any phone for half of what it cost.</summary>
    public int SellBackPrice => BoughtFor / 2;

    internal OwnPhone(Device device, string clue, int boughtFor)
    {
        Job = new RepairJob(OwnerName, clue, device, UsedPhonePrices.Working(device.Model));
        BoughtFor = boughtFor;
    }
}
