namespace RepairGame.Core.Jobs;

public class DroppedOffJob
{
    public RepairJob Job { get; }
    public int PickupDay { get; private set; }
    public int PickupMinute { get; private set; }
    public int MissedPickups { get; private set; }

    internal DroppedOffJob(RepairJob job, int pickupDay, int pickupMinute)
    {
        Job = job;
        PickupDay = pickupDay;
        PickupMinute = pickupMinute;
    }

    public bool IsDue(int day, int minute) =>
        day > PickupDay || (day == PickupDay && minute >= PickupMinute);

    internal void Reschedule(int day, int minute)
    {
        PickupDay = day;
        PickupMinute = minute;
    }

    internal void RecordMissedPickup() => MissedPickups++;
}
