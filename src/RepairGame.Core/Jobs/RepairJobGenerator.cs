using RepairGame.Core.Devices;
using RepairGame.Core.Economy;

namespace RepairGame.Core.Jobs;

public class RepairJobGenerator
{
    private static readonly string[] CustomerNames =
    {
        "Agneta", "Mehmet", "Lisa", "Kevin", "Grandma Inga"
    };

    private static readonly Dictionary<ComponentType, string[]> Complaints = new()
    {
        [ComponentType.Battery] = new[] { "It dies after an hour.", "It shuts off at 30%." },
        [ComponentType.Screen] = new[] { "The screen flickers.", "Half the screen is black." },
        [ComponentType.ChargingPort] = new[] { "It won't charge.", "I have to hold the cable at an angle." },
        [ComponentType.Motherboard] = new[] { "It won't turn on at all.", "It restarts randomly." },
        [ComponentType.Camera] = new[] { "All my photos are blurry.", "The camera app just shows black." }
    };

    private readonly Random _random;
    private readonly PriceList _priceList;

    public RepairJobGenerator(Random random, PriceList priceList)
    {
        _random = random;
        _priceList = priceList;
    }

    public RepairJob Generate(double priceMultiplier = 1.0)
    {
        if (priceMultiplier <= 0)
            throw new ArgumentOutOfRangeException(nameof(priceMultiplier), "Multiplier must be positive.");

        var model = DeviceCatalog.All[_random.Next(DeviceCatalog.All.Count)];
        var brokenType = model.Components[_random.Next(model.Components.Count)];
        var device = Device.CreateWithFault(model, brokenType);

        var complaintOptions = Complaints[brokenType];
        var complaint = complaintOptions[_random.Next(complaintOptions.Length)];
        var customer = CustomerNames[_random.Next(CustomerNames.Length)];

        var price = (int)Math.Round(_priceList.GetRepairPrice(model, brokenType) * priceMultiplier);
        return new RepairJob(customer, complaint, device, price);
    }
}
