using RepairGame.Core.Devices;

namespace RepairGame.Core.Jobs;

public class RepairJob
{
    public string CustomerName { get; }
    public string Complaint { get; }
    public Device Device { get; }
    public int Price { get; }
    public bool IsQuickFix { get; }
    public bool IsCompleted { get; private set; }

    public RepairJob(string customerName, string complaint, Device device, int price)
    {
        CustomerName = customerName;
        Complaint = complaint;
        Device = device;
        Price = price;
        IsQuickFix = device.Components.Any(c => c.IsDirty)
            && device.Components.All(c => !c.IsBroken);
    }

    public void Complete()
    {
        if (IsCompleted)
            throw new InvalidOperationException("The job is already completed.");

        if (!Device.IsWorking)
            throw new InvalidOperationException("The device is not repaired yet.");

        IsCompleted = true;
    }
}
