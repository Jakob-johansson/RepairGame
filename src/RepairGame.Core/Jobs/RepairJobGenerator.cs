using RepairGame.Core.Devices;
using RepairGame.Core.Economy;

namespace RepairGame.Core.Jobs;

public class RepairJobGenerator
{
    public const double DefaultQuickFixChance = 0.3;

    /// <summary>Two repairs at once are a little cheaper than two visits.</summary>
    public const double TwoFaultsDiscount = 0.9;

    // Everyday customers. Grandma Inga has her own story, see IngaStory.
    private static readonly string[] CustomerNames =
    {
        "Agneta", "Mehmet", "Lisa", "Kevin"
    };

    private static readonly Dictionary<ComponentType, string[]> Complaints = new()
    {
        [ComponentType.Battery] = new[] { "It dies after an hour.", "It shuts off at 30%." },
        [ComponentType.Screen] = new[] { "The screen flickers.", "Half the screen is black." },
        [ComponentType.ChargingPort] = new[] { "It won't charge at all.", "The port feels loose and wobbly." },
        [ComponentType.Motherboard] = new[] { "It won't turn on at all.", "It restarts randomly." },
        [ComponentType.Camera] = new[] { "All my photos are blurry.", "The camera app just shows black." },
        [ComponentType.Keyboard] = new[] { "Half the keys are dead. The important half.", "It types the same letter all the time." },
        [ComponentType.Fan] = new[] { "It gets hot enough to fry an egg.", "It rattles, and then it shuts down." }
    };

    private static readonly string[] QuickFixComplaints =
    {
        "It only charges sometimes.",
        "The cable won't go all the way in."
    };

    private static readonly string[] RescueStories =
    {
        "FixItFast fixed it in nine minutes. It was better before.",
        "FixItFast had it yesterday. They gave me a balloon.",
        "FixItFast repaired it. There was a screw left over."
    };

    private static readonly string[] DustyFanComplaints =
    {
        "It sounds like a hair dryer.",
        "It blows out dust when I start it."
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

    public RepairJob Generate(
    double priceMultiplier = 1.0,
    IReadOnlyCollection<ComponentType>? offeredRepairs = null,
    IReadOnlyList<DeviceModel>? offeredModels = null,
    double twoFaultsChance = 0)
    {
        if (priceMultiplier <= 0)
            throw new ArgumentOutOfRangeException(nameof(priceMultiplier), "Multiplier must be positive.");

        var models = offeredModels ?? DeviceCatalog.Phones;
        var model = models[_random.Next(models.Count)];

        var canQuickFix = model.Components.Contains(ComponentType.ChargingPort);
        if (canQuickFix && _random.NextDouble() < _quickFixChance)
            return CreateQuickFix(model, priceMultiplier);

        var repairable = model.Components
            .Where(type => offeredRepairs is null || offeredRepairs.Contains(type))
            .ToList();

        if (repairable.Count == 0)
            return canQuickFix
                ? CreateQuickFix(model, priceMultiplier)
                : throw new InvalidOperationException($"No offered repairs for {model.Name}.");

        if (repairable.Count > 1 && _random.NextDouble() < twoFaultsChance)
            return CreateDoubleRepair(model, repairable, priceMultiplier);

        return CreateRepair(model, repairable, priceMultiplier);
    
    }

    /// <summary>
    /// A device that FixItFast has already been inside. The customer only knows about one of the two faults,
    /// so the rest has to be found with the multimeter. Null if the offered repairs are too few for that.
    /// </summary>
    public RepairJob? GenerateRescue(
        double priceMultiplier,
        IReadOnlyCollection<ComponentType> offeredRepairs,
        IReadOnlyList<DeviceModel> offeredModels)
    {
        var model = offeredModels[_random.Next(offeredModels.Count)];
        var repairable = model.Components.Where(offeredRepairs.Contains).ToList();
        if (repairable.Count < 2)
            return null;

        var job = CreateDoubleRepair(model, repairable, priceMultiplier);
        var complaint = $"{job.ShortComplaint} {RepairJob.OneMoreThing} {Pick(RescueStories)}";
        return new RepairJob(job.CustomerName, complaint, job.Device, job.Price, isRescue: true);
    }

    public string PickCustomerName() => Pick(CustomerNames);

    private RepairJob CreateQuickFix(DeviceModel model, double priceMultiplier)
    {
        // Laptops collect dust in the fan, everything else gets lint in the port.
        var hasFan = model.Components.Contains(ComponentType.Fan);
        var device = Device.CreateWithFault(model, hasFan ? ComponentType.Fan : ComponentType.ChargingPort, FaultType.Dirty);
        var complaint = Pick(hasFan ? DustyFanComplaints : QuickFixComplaints);
        var price = (int)Math.Round(_priceList.QuickFixPrice * priceMultiplier);

        return new RepairJob(Pick(CustomerNames), complaint, device, price);
    }

    private RepairJob CreateRepair(DeviceModel model, IReadOnlyList<ComponentType> repairable, double priceMultiplier)
    {
        var brokenType = repairable[_random.Next(repairable.Count)];
        var device = Device.CreateWithFault(model, brokenType);
        var complaint = Pick(Complaints[brokenType]);
        var price = (int)Math.Round(_priceList.GetRepairPrice(model, brokenType) * priceMultiplier);

        return new RepairJob(Pick(CustomerNames), complaint, device, price);
    }

    private RepairJob CreateDoubleRepair(DeviceModel model, IReadOnlyList<ComponentType> repairable, double priceMultiplier)
    {
        var faults = repairable.OrderBy(_ => _random.Next()).Take(2).ToList();
        var device = new Device(model, model.Components.Select(c => new Component(c, isBroken: faults.Contains(c))));

        // The customer mentions both, so nobody hands back a device that is only half repaired by surprise.
        var complaint = $"{Pick(Complaints[faults[0]])} {RepairJob.OneMoreThing} {Pick(Complaints[faults[1]])}";
        var price = (int)Math.Round(
            faults.Sum(f => _priceList.GetRepairPrice(model, f)) * TwoFaultsDiscount * priceMultiplier);

        return new RepairJob(Pick(CustomerNames), complaint, device, price);
    }

    private string Pick(string[] options) => options[_random.Next(options.Length)];
}
