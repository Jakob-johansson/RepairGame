using RepairGame.Core.Devices;
using RepairGame.Core.Economy;

namespace RepairGame.Core.Jobs;

public class RepairJobGenerator
{
    public const double DefaultQuickFixChance = 0.3;

    private static readonly string[] CustomerNames =
    {
        "Agneta", "Mehmet", "Lisa", "Kevin", "Grandma Inga"
    };

    private static readonly Dictionary<ComponentType, string[]> Complaints = new()
    {
        [ComponentType.Battery] = new[] { "It dies after an hour.", "It shuts off at 30%." },
        [ComponentType.Screen] = new[] { "The screen flickers.", "Half the screen is black." },
        [ComponentType.ChargingPort] = new[] { "It won't charge at all.", "The port feels loose and wobbly." },
        [ComponentType.Motherboard] = new[] { "It won't turn on at all.", "It restarts randomly." },
        [ComponentType.Camera] = new[] { "All my photos are blurry.", "The camera app just shows black." }
    };

    private static readonly string[] QuickFixComplaints =
    {
        "It only charges sometimes.",
        "The cable won't go all the way in."
    };

    private readonly Random _random;
    private readonly PriceList _priceList;
    private readonly double _quickFixChance;

    public RepairJobGenerator(
        Random random,
        PriceList priceList,
        double quickFixChance = DefaultQuickFixChance)
    {
        _random = random;
        _priceList = priceList;
        _quickFixChance = quickFixChance;
    }

    public RepairJob Generate(double priceMultiplier = 1.0)
    {
        if (priceMultiplier <= 0)
            throw new ArgumentOutOfRangeException(nameof(priceMultiplier), "Multiplier must be positive.");

        var model = DeviceCatalog.All[_random.Next(DeviceCatalog.All.Count)];

        return model.Components.Contains(ComponentType.ChargingPort) && _random.NextDouble() < _quickFixChance
            ? CreateQuickFix(model, priceMultiplier)
            : CreateRepair(model, priceMultiplier);
    }

    private RepairJob CreateQuickFix(DeviceModel model, double priceMultiplier)
    {
        var device = Device.CreateWithFault(model, ComponentType.ChargingPort, FaultType.Dirty);
        var complaint = Pick(QuickFixComplaints);
        var price = (int)Math.Round(_priceList.QuickFixPrice * priceMultiplier);

        return new RepairJob(Pick(CustomerNames), complaint, device, price);
    }

    private RepairJob CreateRepair(DeviceModel model, double priceMultiplier)
    {
        var brokenType = model.Components[_random.Next(model.Components.Count)];
        var device = Device.CreateWithFault(model, brokenType);
        var complaint = Pick(Complaints[brokenType]);
        var price = (int)Math.Round(_priceList.GetRepairPrice(model, brokenType) * priceMultiplier);

        return new RepairJob(Pick(CustomerNames), complaint, device, price);
    }

    private string Pick(string[] options) => options[_random.Next(options.Length)];
}
