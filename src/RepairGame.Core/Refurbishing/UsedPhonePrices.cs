using RepairGame.Core.Devices;
using RepairGame.Core.Economy;

namespace RepairGame.Core.Refurbishing;

/// <summary>What broken phones cost at Sune's, and what they sell for once they work again.</summary>
public static class UsedPhonePrices
{
    private static readonly Dictionary<PriceTier, (int Broken, int Working)> Prices = new()
    {
        [PriceTier.Budget] = (120, 600),
        [PriceTier.Mid] = (220, 950),
        [PriceTier.Flagship] = (400, 1600)
    };

    public static int Broken(DeviceModel model) => Scale(Prices[model.Tier].Broken, model);
    public static int Working(DeviceModel model) => Scale(Prices[model.Tier].Working, model);

    /// <summary>Cheaper than at Sune's, because nobody knows what they are selling.</summary>
    public static int FleaMarket(DeviceModel model) => (int)Math.Round(Broken(model) * 0.06) * 10;

    private static int Scale(int price, DeviceModel model) =>
        (int)Math.Round(price * PriceList.SizeMultiplier(model.Category));
}
