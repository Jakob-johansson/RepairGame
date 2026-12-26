using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Town;

namespace RepairGame.Core.Days;

public class WaitingCustomer
{
    public RepairJob Job { get; }
    public int ArrivedAt { get; }
    public int Patience { get; }
    public DroppedOffJob? Pickup { get; }
    public bool IsPickup => Pickup is not null;

    /// <summary>The device for sale that this customer wants to buy, or null.</summary>
    public OwnPhone? Purchase { get; }
    public bool IsBuying => Purchase is not null;

    /// <summary>The note on the notice board that brought them here, or null.</summary>
    public Errand? Errand { get; }

    /// <summary>True for somebody who booked a time on the computer.</summary>
    public bool HasBooked { get; init; }

    /// <summary>What they remember from the last time, or who sent them, or null.</summary>
    public string? Greeting { get; internal set; }

    /// <summary>What FixItFast wants for the same repair, or null if the customer hasn't asked there.</summary>
    public int? RivalPrice { get; internal set; }

    /// <summary>True for somebody with a device that needs repairing.</summary>
    public bool HasNewJob => !IsPickup && !IsBuying;

    public WaitingCustomer(RepairJob job, int arrivedAt, int patience, DroppedOffJob? pickup = null)
    {
        Job = job;
        ArrivedAt = arrivedAt;
        Patience = patience;
        Pickup = pickup;
    }

    /// <summary>A customer who wants to buy something that is for sale.</summary>
    public WaitingCustomer(string name, OwnPhone purchase, int arrivedAt, int patience)
        : this(new RepairJob(name, purchase.Device.Model.StandsInWindow ? "I'd like the one in the window." : "I'd like the one in the display case.", purchase.Device, purchase.SalePrice), arrivedAt, patience)
    {
        Purchase = purchase;
    }

    /// <summary>Someone from the notice board, here for the phone they asked for.</summary>
    public WaitingCustomer(Errand errand, OwnPhone purchase, int arrivedAt, int patience)
        : this(new RepairJob(errand.Person, errand.Text, purchase.Device, errand.Reward), arrivedAt, patience)
    {
        Purchase = purchase;
        Errand = errand;
    }

    /// <summary>A buyer from a save, who still pays the price they came for.</summary>
    internal WaitingCustomer(RepairJob job, OwnPhone purchase, Errand? errand, int arrivedAt, int patience)
        : this(job, arrivedAt, patience)
    {
        Purchase = purchase;
        Errand = errand;
    }

    public int PatienceLeft(int currentTime) =>
        Math.Max(0, ArrivedAt + Patience - currentTime);

    public bool HasGivenUp(int currentTime) =>
        currentTime >= ArrivedAt + Patience;
}
