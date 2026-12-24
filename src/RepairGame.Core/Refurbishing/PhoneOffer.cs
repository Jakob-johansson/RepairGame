using RepairGame.Core.Devices;

namespace RepairGame.Core.Refurbishing;

/// <summary>A used device for sale: under Sune's counter, or on a table at the flea market.</summary>
/// <param name="Clue">What the seller says. Sune never says what the fault is, because he doesn't know.</param>
/// <param name="FriendClue">A second clue, only for friends.</param>
public record PhoneOffer(Device Device, string Clue, string FriendClue, int Price)
{
    public PhoneOffer(Device device, string clue, string friendClue)
        : this(device, clue, friendClue, UsedPhonePrices.Broken(device.Model))
    {
    }
}
