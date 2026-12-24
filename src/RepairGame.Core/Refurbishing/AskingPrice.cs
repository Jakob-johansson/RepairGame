namespace RepairGame.Core.Refurbishing;

/// <summary>What the player asks for a phone: a quick sale, the usual price, or a gamble.</summary>
public enum AskingPrice
{
    Fair,
    Cheap,
    Steep
}

public static class AskingPrices
{
    private const double CheapChance = 0.95;

    public static double PriceMultiplier(this AskingPrice price) => price switch
    {
        AskingPrice.Cheap => 0.85,
        AskingPrice.Steep => 1.25,
        _ => 1
    };

    /// <summary>How likely a buyer is to come today, from the chance at a fair price.</summary>
    public static double BuyerChance(this AskingPrice price, double fairChance) => price switch
    {
        AskingPrice.Cheap => CheapChance,
        AskingPrice.Steep => fairChance * 0.45,
        _ => fairChance
    };
}
