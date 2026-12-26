using RepairGame.Core.Apps;
using RepairGame.Core.Devices;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Days;

/// <summary>What the scanner app finds among the ads. It knows prices and nothing else, so a scam can look like a bargain.</summary>
public partial class WorkDay
{
    /// <summary>How often somebody posts a cheap ad in the middle of the day. Only the scanner is quick enough to see it.</summary>
    public const double LateAdChance = 0.7;
    private const int FirstLateAdAt = OpeningTime + 60;
    private const int LastLateAdAt = ClosingTime - 60;

    // Zero until the scanner has looked at the clock today.
    private int _lateAdAt;

    /// <summary>The ad that was posted while the shop was open, or null.</summary>
    public UsedAd? LateAd { get; private set; }

    /// <summary>The ads worth reading, the cheapest compared to what a working one sells for first.</summary>
    public IReadOnlyList<UsedAd> ScannerFinds => _workshop.Apps.Has(OwnApp.Scanner)
        ? Ads.Where(a => _workshop.Apps.ScansFor(a.Model.Category) && a.LooksCheap).OrderBy(a => a.PriceLevel).ToList()
        : [];

    private void LookForLateAd()
    {
        if (LateAd is not null || DayNumber < UsedAdGenerator.FirstDay || !_workshop.Apps.Has(OwnApp.Scanner))
            return;

        if (_lateAdAt == 0)
            _lateAdAt = _random.NextDouble() < LateAdChance ? _random.Next(Math.Max(CurrentTime + 1, FirstLateAdAt), Math.Max(CurrentTime + 2, LastLateAdAt)) : int.MaxValue;
        if (CurrentTime < _lateAdAt)
            return;

        var models = RepairServices.OfferedModels(_workshop).Where(m => _workshop.Apps.ScansFor(m.Category)).ToList();
        _lateAdAt = int.MaxValue;
        if (models.Count == 0 || Ads.Count > UsedAdGenerator.AdsPerDay)
            return;

        LateAd = new UsedAdGenerator(_random).GenerateBargain(models);
        _ads!.Insert(0, LateAd);
    }

    /// <summary>Models that people have started to bring in today, or null.</summary>
    public DeviceModel? NewModel { get; private set; }
}
