using RepairGame.Core.Apps;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Repairs;
using RepairGame.Core.Town;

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
        "Tariq", "Sonja", "Elliot", "Ines", "Bengt", "Linnea", "Otto", "Yasmin"
    ];

    /// <summary>How many other people come in before somebody can come back.</summary>
    public const int VisitsBetween = 8;

    /// <summary>How often a customer only knows that something is wrong. 0 is never. Booked times are always clear.</summary>
    public double VagueChance { get; set; }

    /// <summary>How often somebody needs help with their apps instead of a repair. 0 is never.</summary>
    public double AppHelpChance { get; set; }

    /// <summary>How often a repair has to do with the time of the year. 0 is never.</summary>
    public double SeasonalChance { get; set; }

    /// <summary>How often something has been wet, whatever the season. 0 is never.</summary>
    public double MoistureChance { get; set; }

    /// <summary>How often a vague customer also has a theory. 0 is never.</summary>
    public double GuessChance { get; set; }

    /// <summary>How often somebody who has something to hide does so. 0 is never.</summary>
    public double WhiteLieChance { get; set; }

    /// <summary>Not while the player still learns to swap parts.</summary>
    public const int MoistureFromDay = 5;

    /// <summary>Drying and brushing takes less than a new part, and the customer gets a part of that.</summary>
    public const double MoisturePrice = 0.8;

    private static readonly ComponentType[] MoisturePlaces =
        [ComponentType.Battery, ComponentType.ChargingPort, ComponentType.Camera, ComponentType.Motherboard];

    private static readonly string[] SpillComplaints =
        ["It stood next to a cup of coffee. The coffee won.", "It fell into the sink. Only a little.", "My son gave it a bath."];

    private readonly Queue<string> _latestVisitors = new();

    private static readonly Dictionary<ComponentType, string[]> Complaints = new()
    {
        [ComponentType.Battery] = new[] { "It dies after an hour.", "It shuts off at 30%." },
        [ComponentType.Screen] = new[] { "The screen flickers.", "Half the screen is black." },
        [ComponentType.ChargingPort] = new[] { "It won't charge at all.", "The port feels loose and wobbly." },
        [ComponentType.Motherboard] = new[] { "It won't turn on at all.", "It restarts randomly." },
        [ComponentType.Camera] = new[] { "All my photos are blurry.", "The camera app just shows black." },
        [ComponentType.Keyboard] = new[] { "Half the keys are dead. The important half.", "It types the same letter all the time." },
        [ComponentType.Fan] = new[] { "It gets hot enough to fry an egg.", "It rattles, and then it shuts down." },
        [ComponentType.Stick] = new[] { "The hero only walks to the left.", "The stick came off. I was losing." },
        [ComponentType.CartridgeSlot] = new[] { "I have to blow on every game. Now I'm dizzy.", "It wiggles when I put a game in, and then it freezes." },
        [ComponentType.DiscDrive] = new[] { "It eats discs, but it never plays them.", "It sounds like a coffee grinder when I put a disc in." },
        [ComponentType.PowerSupply] = new[] { "It was thunder last night. Since then it's dead.", "It smells like toast, and we didn't make any." },
        [ComponentType.Crown] = new[] { "I turn the little wheel, and nothing happens.", "The wheel on the side came off in a door." },
        [ComponentType.Sensor] = new[] { "It says my heart stopped on Tuesday.", "It says I ran nine kilometres. I was knitting." }
    };

    /// <summary>How often a broken screen has cracked glass, and doesn't only flicker.</summary>
    public const double CrackedGlassChance = 0.6;

    private static readonly string[] CrackedComplaints =
    {
        "I dropped it. Now it looks like a spider web.",
        "It fell off the table, and the glass cracked.",
        "Somebody sat on it. It was me."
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

    private static readonly string[] DustySlotComplaints =
    {
        "My little brother fed it a biscuit.",
        "The games won't go all the way in."
    };

    private static readonly string[] OffCentreComplaints =
    {
        "He walks by himself. Even when I'm in the kitchen.",
        "Everything drifts to the right. The game, I mean."
    };

    private static readonly string[] StuckDiscComplaints =
    {
        "There is a disc in it. It's my sister's. She's coming on Sunday.",
        "It won't give the disc back. I said please."
    };

    private static readonly string[] DryPasteComplaints =
    {
        "It turns itself off after twenty minutes. Always at the boss.",
        "The cat sleeps on it. She says it's better than the radiator.",
        Diagnosis.LoudHotQuiet
    };

    /// <summary>How often a hot console has nothing broken in it, only paste that has dried.</summary>
    public const double DryPasteChance = 0.5;

    private static readonly string[] StuckCrownComplaints =
    {
        "The little wheel is stuck. I work in a bakery.",
        "Something crunches when I turn the wheel."
    };

    private static readonly string[] LeakingComplaints =
    {
        "There is fog on the inside of the glass.",
        "I went swimming with it. The box said I could.",
        "It has a small lake in it. No fish yet."
    };

    /// <summary>How often a watch has nothing broken in it, only a seal that lets water in.</summary>
    public const double LeakingChance = 0.3;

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
    IReadOnlyCollection<string>? busyCustomers = null,
    bool canBeVague = true,
    bool canNeedAppHelp = false,
    int dayNumber = 1,
    double? appHelpChance = null)
    {
        if (priceMultiplier <= 0)
            throw new ArgumentOutOfRangeException(nameof(priceMultiplier), "Multiplier must be positive.");

        var models = offeredModels ?? DeviceCatalog.Phones;
        var model = models[_random.Next(models.Count)];

        if (canNeedAppHelp && model.Category is not (DeviceCategory.Console or DeviceCategory.Watch) && (appHelpChance ?? AppHelpChance) is > 0 and var chance && _random.NextDouble() < chance)
            return CreateAppHelp(model, priceMultiplier, busyCustomers);

        if (canBeVague && SeasonalChance > 0 && _random.NextDouble() < SeasonalChance
            && CreateSeasonal(model, offeredRepairs, priceMultiplier, busyCustomers, dayNumber) is { } seasonal)
            return seasonal;

        var canQuickFix = model.Components.Contains(HandsOnRepair.DustyPartOf(model));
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

        if (canBeVague && dayNumber >= MoistureFromDay && MoistureChance > 0 && _random.NextDouble() < MoistureChance
            && repairable.Intersect(MoisturePlaces).ToList() is { Count: > 0 } wet)
            return CreateMoistureDamage(model, wet[_random.Next(wet.Count)], Pick(SpillComplaints), priceMultiplier, busyCustomers);

        return CreateRepair(model, repairable, priceMultiplier, busyCustomers, canBeVague);
    }

    /// <summary>Null when nothing that belongs to the season can happen to this model.</summary>
    private RepairJob? CreateSeasonal(
        DeviceModel model, IReadOnlyCollection<ComponentType>? offered, double priceMultiplier,
        IReadOnlyCollection<string>? busyCustomers, int dayNumber)
    {
        var options = SeasonalFaults.In(Seasons.Of(dayNumber))
            .Where(f => model.Components.Contains(f.Part))
            .Where(f => f.Fault == FaultType.Dirty
                ? f.Part == HandsOnRepair.DustyPartOf(model)
                : offered is null || offered.Contains(f.Part))
            .Where(f => f.Fault != FaultType.Corroded || dayNumber >= MoistureFromDay)
            .ToList();
        if (options.Count == 0)
            return null;

        var fault = options[_random.Next(options.Count)];
        var complaint = Pick(fault.Complaints);
        if (fault.Fault == FaultType.Corroded)
            return CreateMoistureDamage(model, fault.Part, complaint, priceMultiplier, busyCustomers);

        var price = fault.Fault == FaultType.Dirty ? _priceList.QuickFixPrice : _priceList.GetRepairPrice(model, fault.Part);
        var device = Device.CreateWithFault(model, fault.Part, fault.Fault);
        if (fault.Part == ComponentType.Screen) // they are all about falling on the ice
            device.GetComponent(ComponentType.Screen).IsCracked = true;
        return new RepairJob(PickCustomerName(busyCustomers), complaint, device, (int)Math.Round(price * priceMultiplier));
    }

    private RepairJob CreateMoistureDamage(
        DeviceModel model, ComponentType part, string complaint, double priceMultiplier, IReadOnlyCollection<string>? busyCustomers)
    {
        var price = (int)Math.Round(_priceList.GetRepairPrice(model, part) * MoisturePrice * priceMultiplier);
        return new RepairJob(PickCustomerName(busyCustomers), complaint, Device.CreateWithFault(model, part, FaultType.Corroded), price);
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

    private RepairJob CreateAppHelp(DeviceModel model, double priceMultiplier, IReadOnlyCollection<string>? busyCustomers)
    {
        var (complaint, help) = new AppHelpGenerator(_random).Generate();
        var price = (int)Math.Round(PriceList.AppHelpPrice * priceMultiplier);

        return new RepairJob(PickCustomerName(busyCustomers), complaint, Device.CreateWorking(model), price, appHelp: help);
    }

    private RepairJob CreateQuickFix(DeviceModel model, double priceMultiplier, IReadOnlyCollection<string>? busyCustomers)
    {
        // Laptops collect dust in the fan, everything else gets lint in the port.
        // On consoles half of them are something else that doesn't need opening.
        var (part, fault, complaints) = model switch
        {
            { IsHandheld: true } when _random.Next(2) == 0 => (ComponentType.Stick, FaultType.OffCentre, OffCentreComplaints),
            { IsHandheld: true } => (ComponentType.CartridgeSlot, FaultType.Dirty, DustySlotComplaints),
            { HasPaste: true } when _random.Next(2) == 0 => (ComponentType.DiscDrive, FaultType.StuckDisc, StuckDiscComplaints),
            { IsWatch: true } => (ComponentType.Crown, FaultType.Dirty, StuckCrownComplaints),
            { IsScrewed: true } => (ComponentType.Fan, FaultType.Dirty, DustyFanComplaints),
            _ => (ComponentType.ChargingPort, FaultType.Dirty, QuickFixComplaints)
        };
        var device = Device.CreateWithFault(model, part, fault);
        var complaint = Pick(complaints);
        var price = (int)Math.Round(_priceList.QuickFixPrice * priceMultiplier);

        return new RepairJob(PickCustomerName(busyCustomers), complaint, device, price);
    }

    private RepairJob CreateRepair(
        DeviceModel model, IReadOnlyList<ComponentType> repairable, double priceMultiplier,
        IReadOnlyCollection<string>? busyCustomers, bool canBeVague)
    {
        if (model.IsWatch && repairable.Contains(ComponentType.Sensor) && _random.NextDouble() < LeakingChance)
            return new RepairJob(PickCustomerName(busyCustomers), Pick(LeakingComplaints),
                Device.CreateWithFault(model, ComponentType.Sensor, FaultType.Leaking), (int)Math.Round(_priceList.GetRepairPrice(model, ComponentType.Crown) * priceMultiplier));

        var brokenType = repairable[_random.Next(repairable.Count)];
        if (model.HasPaste && brokenType == ComponentType.Fan && _random.NextDouble() < DryPasteChance)
            return new RepairJob(PickCustomerName(busyCustomers), Pick(DryPasteComplaints),
                Device.CreateWithFault(model, brokenType, FaultType.DryPaste), (int)Math.Round(_priceList.GetRepairPrice(model, brokenType) * priceMultiplier));

        var device = Device.CreateWithFault(model, brokenType);
        var vague = Diagnosis.VagueComplaintsFor(brokenType, model);
        var isVague = canBeVague && vague.Count > 0 && VagueChance > 0 && _random.NextDouble() < VagueChance;
        var complaint = isVague ? vague[_random.Next(vague.Count)] : PickComplaint(device, brokenType);
        if (isVague && GuessChance > 0 && _random.NextDouble() < GuessChance && Diagnosis.GuessFor(complaint, model, _random) is { } guess)
            complaint = $"{complaint} {guess}";
        var price = (int)Math.Round(_priceList.GetRepairPrice(model, brokenType) * priceMultiplier);

        return new RepairJob(PickCustomerName(busyCustomers), complaint, device, price);
    }

    private RepairJob CreateDoubleRepair(
        DeviceModel model, IReadOnlyList<ComponentType> repairable, double priceMultiplier, IReadOnlyCollection<string>? busyCustomers)
    {
        var faults = repairable.OrderBy(_ => _random.Next()).Take(2).ToList();
        var device = new Device(model, model.Components.Select(c => new Component(c, isBroken: faults.Contains(c))));

        // The customer mentions both, so nobody hands back a device that is only half repaired by surprise.
        var complaint = $"{PickComplaint(device, faults[0])} {RepairJob.OneMoreThing} {PickComplaint(device, faults[1])}";
        var price = (int)Math.Round(
            faults.Sum(f => _priceList.GetRepairPrice(model, f)) * TwoFaultsDiscount * priceMultiplier);

        return new RepairJob(PickCustomerName(busyCustomers), complaint, device, price);
    }

    /// <summary>What a customer says who knows what is wrong. It decides whether the glass of a screen has cracked.</summary>
    private string PickComplaint(Device device, ComponentType brokenType)
    {
        if (brokenType != ComponentType.Screen || _random.NextDouble() >= CrackedGlassChance)
            return Pick(Complaints[brokenType]);

        device.GetComponent(ComponentType.Screen).IsCracked = true;
        return Pick(CrackedComplaints);
    }

    private string Pick(string[] options) => options[_random.Next(options.Length)];
}
