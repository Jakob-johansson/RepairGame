using RepairGame.Core.Jobs;

namespace RepairGame.Core.Shop;

public class Reputation
{
    public const int Min = 0;
    public const int Max = 100;
    public const int StartingValue = 30;

    public const int HappyCustomerBonus = 3;

    /// <summary>From here on people already expect good work, so a happy customer counts for less.</summary>
    public const int KnownFrom = 50;
    public const int FamousFrom = 75;

    public const int RescueBonus = 3;
    public const int TurnedAwayPenalty = 2;
    public const int GaveUpPenalty = 3;
    public const int SentHomePenalty = 1;
    public const int MissedPickupPenalty = 3;
    public const int AngryCustomerPenalty = 8;

    public int Value { get; private set; }
    public double Stars => Value / 20.0;

    public double ArrivalGapMultiplier => 1.5 - 0.5 * Value / Max;
    public double PriceMultiplier => 0.9 + 0.3 * Value / Max;

    public Reputation(int startingValue = StartingValue)
    {
        Value = Math.Clamp(startingValue, Min, Max);
    }

    public void RecordHappyCustomer() =>
        Change(HappyCustomerBonus - (Value >= KnownFrom ? 1 : 0) - (Value >= FamousFrom ? 1 : 0));

    /// <summary>On top of the bonus for a happy customer. People talk about who did it right.</summary>
    public void RecordRescue() => Change(RescueBonus);

    /// <summary>It works, but they paid for a new part and got one with scratches.</summary>
    public void RecordUsedPart() => Change(-1);

    /// <summary>Things that have nothing to do with money, like the long table or a phone that finds its way home.</summary>
    public void RecordGoodDeed(int bonus) => Change(RequireNonNegative(bonus));

    public void RecordTurnedAway() => Change(-TurnedAwayPenalty);
    public void RecordMissedPickup() => Change(-MissedPickupPenalty);

    /// <summary>Somebody who wasn't telling the truth, and didn't like to hear it.</summary>
    public void RecordOffended() => Change(-WhiteLies.OffendedPenalty);

    /// <summary>Something the customer wanted to keep disappeared from their phone.</summary>
    public void RecordLostThings(int damage) => Change(-RequireNonNegative(damage));

    public void RecordAngryCustomer() => Change(-AngryCustomerPenalty);

    public void RecordCustomersGaveUp(int count) =>
        Change(-GaveUpPenalty * RequireNonNegative(count));
    public void RecordCustomersSentHome(int count) =>
        Change(-SentHomePenalty * RequireNonNegative(count));

    private void Change(int delta) =>
        Value = Math.Clamp(Value + delta, Min, Max);

    private static int RequireNonNegative(int count) =>
        count >= 0
        ? count
        : throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be negative.");
}



