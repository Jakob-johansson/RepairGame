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
    public int PhonesCost { get; private set; }
    public int PhonesSold { get; private set; }
    public int AccessoriesCost { get; private set; }
    public int AccessoriesSold { get; private set; }
    public int Profit => Earned - PartsCost - PhonesCost - AccessoriesCost;
    public int CompletedJobs { get; private set; }

    /// <summary>Repairs without a wasted part or an accident.</summary>
    public int CleanJobs { get; private set; }
    public int LostCustomers { get; private set; }
    public int TurnedAway { get; private set; }
    public int LostToRival { get; private set; }
    public int DroppedOff { get; private set; }
    public int MissedPickups { get; private set; }

    public DayReport(int dayNumber, Reputation reputation)
    {
        DayNumber = dayNumber;
        _reputation = reputation;
        StartingReputation = reputation.Value;
    }

    internal void RecordOrder(int pay) => Earned += pay;

    internal void RecordCompleted(int price, bool isClean = true)
    {
        if (isClean)
            CleanJobs++;
        Earned += price;
        CompletedJobs++;
    }

    internal void RecordPhoneSold(int price)
    {
        Earned += price;
        PhonesSold++;
    }

    internal void RecordScrapSold(int price) => Earned += price;

    internal void RecordAccessorySold(int price)
    {
        Earned += price;
        AccessoriesSold++;
    }

    internal void RecordAccessoriesOrdered(int cost) => AccessoriesCost += cost;

    internal void RecordPhoneBought(int price) => PhonesCost += price;

    /// <summary>Sune took a phone back, so some of the money is returned.</summary>
    internal void RecordPhoneReturned(int price) => PhonesCost -= price;

    internal void RecordPartsOrdered(int cost) => PartsCost += cost;

    internal void RecordLost(int count) => LostCustomers += count;

    internal void RecordTurnedAway() => TurnedAway++;

    internal void RecordLostToRival() => LostToRival++;

    internal void RecordDroppedOff() => DroppedOff++;

    internal void RecordMissedPickup() => MissedPickups++;
}
