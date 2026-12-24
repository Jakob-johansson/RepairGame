using RepairGame.Core.Devices;
using RepairGame.Core.Economy;

namespace RepairGame.Core.Jobs;

public class RepairJobGenerator
{
    public const double DefaultQuickFixChance = 0.3;

    /// <summary>Two repairs at once are a little cheaper than two visits.</summary>
    public const double TwoFaultsDiscount = 0.9;

    /// <summary>
    /// Everyday customers. The first four can also be met in town, the others only come to the shop.
    /// Grandma Inga has her own story, see IngaStory.
    /// </summary>
    public static readonly IReadOnlyList<string> CustomerNames =
    [
        "Agneta", "Mehmet", "Lisa", "Kevin",
        "Oskar", "Fatima", "Hugo", "Ellen", "Goran", "Amina", "Nils", "Maja",
        "Tariq", "Sonja", "Axel", "Ines", "Bengt", "Linnea", "Otto", "Yasmin"
    ];

    /// <summary>How many other people come in before somebody can come back.</summary>
    public const int VisitsBetween = 8;

    private readonly Queue<string> _latestVisitors = new();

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
    double twoFaultsChance = 0,
    IReadOnlyCollection<string>? busyCustomers = null)
    {
        if (priceMultiplier <= 0)
            throw new ArgumentOutOfRangeException(nameof(priceMultiplier), "Multiplier must be positive.");

        var models = offeredModels ?? DeviceCatalog.Phones;
        var model = models[_random.Next(models.Count)];

        var canQuickFix = model.Components.Contains(ComponentType.ChargingPort);
        if (canQuickFix && _random.NextDouble() < _quickFixChance)
            return CreateQuickFix(model, priceMultiplier, busyCustomers);

        var repairable = model.Components
            .Where(type => offeredRepairs is null || offeredRepairs.Contains(type))
            .ToList();

        if (repairable.Count == 0)
            return canQuickFix
                ? CreateQuickFix(model, priceMultiplier, busyCustomers)
                : throw new InvalidOperationException($"No offered repairs for {model.Name}.");

        if (repairable.Count > 1 && _random.NextDouble() < twoFaultsChance)
            return CreateDoubleRepair(model, repairable, priceMultiplier, busyCustomers);

        return CreateRepair(model, repairable, priceMultiplier, busyCustomers);
    }

    /// <summary>
    /// A device that FixItFast has already been inside. The customer only knows about one of the two faults,
    /// so the rest has to be found with the multimeter. Null if the offered repairs are too few for that.
    /// </summary>
    public RepairJob? GenerateRescue(
        double priceMultiplier,
        IReadOnlyCollection<ComponentType> offeredRepairs,
        IReadOnlyList<DeviceModel> offeredModels,
        IReadOnlyCollection<string>? busyCustomers = null)
    {
        var model = offeredModels[_random.Next(offeredModels.Count)];
        var repairable = model.Components.Where(offeredRepairs.Contains).ToList();
        if (repairable.Count < 2)
            return null;

        var job = CreateDoubleRepair(model, repairable, priceMultiplier, busyCustomers);
        var complaint = $"{job.ShortComplaint} {RepairJob.OneMoreThing} {Pick(RescueStories)}";
        return new RepairJob(job.CustomerName, complaint, job.Device, job.Price, isRescue: true);
    }

    /// <summary>Somebody who hasn't been here for a while.</summary>
    /// <param name="busyCustomers">People who already have something going on in the shop, so they aren't picked.</param>
    public string PickCustomerName(IReadOnlyCollection<string>? busyCustomers = null)
    {
        var rested = CustomerNames.Except(_latestVisitors).ToList();
        var free = rested.Except(busyCustomers ?? []).ToList();

        // With a very full shelf everybody can be busy. Then it's better to see a face again than to have no customers.
        var options = free.Count > 0 ? free : rested;
        var name = options[_random.Next(options.Count)];

        _latestVisitors.Enqueue(name);
        if (_latestVisitors.Count > VisitsBetween)
            _latestVisitors.Dequeue();
        return name;
    }

    private RepairJob CreateQuickFix(DeviceModel model, double priceMultiplier, IReadOnlyCollection<string>? busyCustomers)
    {
        // Laptops collect dust in the fan, everything else gets lint in the port.
        var hasFan = model.Components.Contains(ComponentType.Fan);
        var device = Device.CreateWithFault(model, hasFan ? ComponentType.Fan : ComponentType.ChargingPort, FaultType.Dirty);
        var complaint = Pick(hasFan ? DustyFanComplaints : QuickFixComplaints);
        var price = (int)Math.Round(_priceList.QuickFixPrice * priceMultiplier);

        return new RepairJob(PickCustomerName(busyCustomers), complaint, device, price);
    }

    private RepairJob CreateRepair(
        DeviceModel model, IReadOnlyList<ComponentType> repairable, double priceMultiplier, IReadOnlyCollection<string>? busyCustomers)
    {
        var brokenType = repairable[_random.Next(repairable.Count)];
        var device = Device.CreateWithFault(model, brokenType);
        var complaint = Pick(Complaints[brokenType]);
        var price = (int)Math.Round(_priceList.GetRepairPrice(model, brokenType) * priceMultiplier);

        return new RepairJob(PickCustomerName(busyCustomers), complaint, device, price);
    }

    private RepairJob CreateDoubleRepair(
        DeviceModel model, IReadOnlyList<ComponentType> repairable, double priceMultiplier, IReadOnlyCollection<string>? busyCustomers)
    {
        var faults = repairable.OrderBy(_ => _random.Next()).Take(2).ToList();
        var device = new Device(model, model.Components.Select(c => new Component(c, isBroken: faults.Contains(c))));

        // The customer mentions both, so nobody hands back a device that is only half repaired by surprise.
        var complaint = $"{Pick(Complaints[faults[0]])} {RepairJob.OneMoreThing} {Pick(Complaints[faults[1]])}";
        var price = (int)Math.Round(
            faults.Sum(f => _priceList.GetRepairPrice(model, f)) * TwoFaultsDiscount * priceMultiplier);

        return new RepairJob(PickCustomerName(busyCustomers), complaint, device, price);
    }

    private string Pick(string[] options) => options[_random.Next(options.Length)];
}
