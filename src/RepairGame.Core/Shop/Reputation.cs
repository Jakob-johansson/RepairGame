namespace RepairGame.Core.Shop;

public class Reputation
{
    public const int Min = 0;
    public const int Max = 100;
    public const int StartingValue = 30;

    public const int HappyCustomerBonus = 3;
    public const int RescueBonus = 3;
    public const int TurnedAwayPenalty = 2;
    public const int GaveUpPenalty = 4;
    public const int SentHomePenalty = 1;
    public const int MissedPickupPenalty = 3;
    public const int AngryCustomerPenalty = 8;

    public int Value { get; private set; }
    public double Stars => Value / 20.0;

    public double ArrivalGapMultiplier => 1.5 - 0.9 * Value / Max;
    public double PriceMultiplier => 0.9 + 0.4 * Value / Max;

    public Reputation(int startingValue = StartingValue)
    {
        Value = Math.Clamp(startingValue, Min, Max);
    }

    public void RecordHappyCustomer() => Change(HappyCustomerBonus);

    /// <summary>On top of the bonus for a happy customer. People talk about who did it right.</summary>
    public void RecordRescue() => Change(RescueBonus);

    public void RecordLongTable(int bonus) => Change(RequireNonNegative(bonus));

    public void RecordTurnedAway() => Change(-TurnedAwayPenalty);
    public void RecordMissedPickup() => Change(-MissedPickupPenalty);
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



