using RepairGame.Core.Shop;

namespace RepairGame.Core.Days;

public class DayReport
{
    private readonly Reputation _reputation;

    public int DayNumber { get; }
    public int StartingReputation { get; }
    public int ReputationChange => _reputation.Value - StartingReputation;
    public int Earned { get; private set; }
    public int PartsCost { get; private set; }
    public int Profit => Earned - PartsCost;
    public int CompletedJobs { get; private set; }
    public int LostCustomers { get; private set; }
    public int TurnedAway { get; private set; }
    public int DroppedOff { get; private set; }
    public int MissedPickups { get; private set; }

    public DayReport(int dayNumber, Reputation reputation)
    {
        DayNumber = dayNumber;
        _reputation = reputation;
        StartingReputation = reputation.Value;
    }

    internal void RecordCompleted(int price)
    {
        Earned += price;
        CompletedJobs++;
    }

    internal void RecordPartsOrdered(int cost) => PartsCost += cost;

    internal void RecordLost(int count) => LostCustomers += count;

    internal void RecordTurnedAway() => TurnedAway++;

    internal void RecordDroppedOff() => DroppedOff++;

    internal void RecordMissedPickup() => MissedPickups++;
}
