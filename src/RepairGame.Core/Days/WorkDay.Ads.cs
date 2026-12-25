using RepairGame.Core.Devices;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;

namespace RepairGame.Core.Days;

/// <summary>Ads for used devices on the computer. What is bought today comes in the mail tomorrow, and then the truth comes out.</summary>
public partial class WorkDay
{
    private List<UsedAd>? _ads;

    /// <summary>What came in the mail this morning, or didn't.</summary>
    public IReadOnlyList<UsedAd> ArrivedAds { get; private set; } = [];

    public IReadOnlyList<UsedAd> Ads => DayNumber < UsedAdGenerator.FirstDay
        ? []
        : _ads ??= new UsedAdGenerator(_random).Generate(RepairServices.OfferedModels(_workshop));

    public bool CanBuyAd(UsedAd ad) => Ads.Contains(ad) && _workshop.Wallet.CanAfford(ad.Cost);

    public void BuyAd(UsedAd ad)
    {
        if (!CanBuyAd(ad))
            throw new InvalidOperationException("That ad can't be answered.");

        _workshop.Wallet.Spend(ad.Cost);
        _workshop.AddBoughtAd(ad);
        _ads!.Remove(ad);
        Report.RecordPhoneBought(ad.Cost);
    }

    private void CollectBoughtAds()
    {
        ArrivedAds = _workshop.TakeBoughtAds();
        foreach (var ad in ArrivedAds)
        {
            if (ad.Device is null)
                continue;

            var phone = _workshop.AddOwnPhone(ad.Device, ad.Text, ad.Cost);
            if (phone.Device.Model.Category != DeviceCategory.Console && _random.NextDouble() < PhoneMemories.Chance)
                phone.MemoryId = PhoneMemories.Next(_workshop)?.Id;
        }
    }
}
