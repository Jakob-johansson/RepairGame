using RepairGame.Core.Devices;

namespace RepairGame.Core.Jobs;

public class RepairJob
{
    public string CustomerName { get; }
    public string Complaint { get; }
    public Device Device { get; }
    public bool IsCompleted { get; private set; }

    public RepairJob(string customerName, string complaint, Device device)
    {
        CustomerName = customerName;
        Complaint = complaint;
        Device = device;
    }

    public void Complete()
    {
        if (!Device.IsWorking)
            throw new InvalidOperationException("The device is not repaired yet.");

        IsCompleted = true;
    }
}