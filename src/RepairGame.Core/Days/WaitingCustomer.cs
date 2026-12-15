using RepairGame.Core.Jobs;

namespace RepairGame.Core.Days;

public class WaitingCustomer
{
    public RepairJob Job { get; }
    public int ArrivedAt { get; }
    public int Patience { get; }
    public DroppedOffJob? Pickup { get; }
    public bool IsPickup => Pickup is not null;

    public WaitingCustomer(RepairJob job, int arrivedAt, int patience, DroppedOffJob? pickup = null)
    {
        Job = job;
        ArrivedAt = arrivedAt;
        Patience = patience;
        Pickup = pickup;
    }

    public int PatienceLeft(int currentTime) =>
        Math.Max(0, ArrivedAt + Patience - currentTime);

    public bool HasGivenUp(int currentTime) =>
        currentTime >= ArrivedAt + Patience;
}
