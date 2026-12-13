namespace RepairGame.Core.Days;

public class DayReport
{
    public int DayNumber { get; }
    public int Earned { get; private set; }
    public int PartsCost { get; private set; }
    public int Profit => Earned - PartsCost;
    public int CompletedJobs { get; private set; }
    public int LostCustomers { get; private set; }
    public int TurnedAway { get; private set; }

    public DayReport(int dayNumber)
    {
        DayNumber = dayNumber;
    }

    internal void RecordCompleted(int price)
    {
        Earned += price;
        CompletedJobs++;
    }

    internal void RecordPartBought(int cost) => PartsCost += cost;

    internal void RecordLost(int count) => LostCustomers += count;

    internal void RecordTurnedAway() => TurnedAway++;
}