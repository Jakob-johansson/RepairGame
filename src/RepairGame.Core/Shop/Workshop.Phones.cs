using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Story;

namespace RepairGame.Core.Shop;

/// <summary>Used devices the player has bought, to repair and sell or to give back.</summary>
public partial class Workshop
{
    private readonly List<OwnPhone> _ownPhones = new();

    /// <summary>Phones bought to repair and sell, both broken ones and those for sale.</summary>
    public IReadOnlyList<OwnPhone> OwnPhones => _ownPhones;

    /// <summary>How many phones can be for sale at once: in the window, the display case and the market stall.</summary>
    public int WindowSpots =>
        SpotsInShop + (Upgrades.Has(UpgradeType.MarketStall) ? 3 : 0);

    /// <summary>What is for sale in the shop itself. The market stall takes what there is no room for.</summary>
    public IEnumerable<OwnPhone> OnDisplay => _ownPhones.Where(p => p.IsInWindow).Take(SpotsInShop);

    /// <summary>What is for sale at the market stall.</summary>
    public IEnumerable<OwnPhone> AtStall => _ownPhones.Where(p => p.IsInWindow).Skip(SpotsInShop);

    private int SpotsInShop => 3 + (Upgrades.Has(UpgradeType.Expansion) ? 2 : 0);

    // --- Refurbished phones ---

    public OwnPhone BuyPhone(PhoneOffer offer)
    {
        if (!Wallet.CanAfford(offer.Price))
            throw new InvalidOperationException("Not enough money for that phone.");

        Wallet.Spend(offer.Price);
        return AddOwnPhone(offer.Device, offer.Clue, offer.Price);
    }

    private readonly List<UsedAd> _boughtAds = new();

    /// <summary>Paid for on the computer, and in the mailbox tomorrow.</summary>
    public IReadOnlyList<UsedAd> BoughtAds => _boughtAds;

    internal void AddBoughtAd(UsedAd ad) => _boughtAds.Add(ad);

    internal List<UsedAd> TakeBoughtAds()
    {
        var arrived = _boughtAds.ToList();
        _boughtAds.Clear();
        return arrived;
    }

    internal OwnPhone AddOwnPhone(Device device, string clue, int boughtFor)
    {
        var phone = new OwnPhone(device, clue, boughtFor);
        _ownPhones.Add(phone);
        return phone;
    }

    public bool CanPutInWindow(OwnPhone phone) =>
        !phone.IsInWindow
        && phone.Device.IsWorking
        && _ownPhones.Contains(phone)
        && _ownPhones.Count(p => p.IsInWindow) < WindowSpots;

    public void PutInWindow(OwnPhone phone, AskingPrice asking = AskingPrice.Fair)
    {
        if (!CanPutInWindow(phone))
            throw new InvalidOperationException("That phone can't go in the window.");

        phone.IsInWindow = true;
        phone.Asking = asking;
    }

    public bool HasSteepPrices => _ownPhones.Any(p => p.IsInWindow && p.Asking == AskingPrice.Steep);

    /// <summary>For when nobody wants to pay that much. Customers who are already here pay what the note said.</summary>
    public void LowerSteepPrices()
    {
        foreach (var phone in _ownPhones.Where(p => p.IsInWindow && p.Asking == AskingPrice.Steep))
            phone.Asking = AskingPrice.Fair;
    }

    internal void SellPhone(OwnPhone phone, int price)
    {
        if (!_ownPhones.Remove(phone))
            throw new InvalidOperationException("That phone is not in the shop.");

        Wallet.Earn(price);
    }

    // --- What was left on old phones ---

    public bool CanGiveBack(OwnPhone phone) =>
        _ownPhones.Contains(phone) && phone is { MemoryId: not null, IsInWindow: false, Device.IsWorking: true };

    /// <summary>The owner gets the phone and everything on it. It's worth more to them than to anybody else.</summary>
    /// <returns>What they say.</returns>
    public string GiveBack(OwnPhone phone)
    {
        var memory = TakeMemory(phone);
        _ownPhones.Remove(phone);
        Reputation.RecordGoodDeed(PhoneMemories.ReputationBonus);
        Diary.Remember($"Found something on an old phone, and gave it back to {memory.Owner}.");
        if (memory.Keepsake is { } keepsake)
            AddKeepsake(keepsake);
        return memory.Thanks;
    }

    /// <summary>Empties the phone, so it can be sold like any other.</summary>
    public void EraseMemory(OwnPhone phone) => TakeMemory(phone);

    private PhoneMemory TakeMemory(OwnPhone phone)
    {
        if (!CanGiveBack(phone))
            throw new InvalidOperationException("There is nothing on that phone, or it doesn't start.");

        var memory = PhoneMemories.Find(phone.MemoryId)!;
        phone.MemoryId = null;
        _foundMemories.Add(memory.Id);
        return memory;
    }
}
