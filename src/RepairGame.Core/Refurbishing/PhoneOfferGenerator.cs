using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

namespace RepairGame.Core.Refurbishing;

/// <summary>Fills the box under Sune's counter, and the tables at the flea market.</summary>
public class PhoneOfferGenerator
{
    public const int MinOffers = 2;
    public const int MaxOffers = 3;
    public const double TwoFaultsChance = 0.3;
    public const string OnlyOneFault = "I had a peek inside. Just the one thing wrong, I'd say.";

    // Motherboards are rare, because they can't be saved without a micro-soldering station.
    private static readonly Dictionary<ComponentType, int> Weights = new()
    {
        [ComponentType.Battery] = 35,
        [ComponentType.Screen] = 30,
        [ComponentType.ChargingPort] = 25,
        [ComponentType.Motherboard] = 10,
        [ComponentType.Camera] = 15,
        [ComponentType.Keyboard] = 20,
        [ComponentType.Fan] = 20,
        [ComponentType.Stick] = 35,
        [ComponentType.CartridgeSlot] = 25,
        [ComponentType.DiscDrive] = 30,
        [ComponentType.PowerSupply] = 30
    };

    // Some clues fit more than one fault. That is the gamble.
    private const string NeedsCable = "Only wakes up when it's plugged in.";
    private const string Dead = "Completely dead. Not a sound. I've tried everything, twice.";
    private const string NoCharge = "It won't charge. I tried two cables.";

    private static readonly Dictionary<ComponentType, string[]> Clues = new()
    {
        [ComponentType.Battery] = [NeedsCable, Dead, NoCharge],
        [ComponentType.Screen] = ["Black as my umbrellas. But it buzzes when you call it.", "Somebody sat on it. You can still see where."],
        [ComponentType.ChargingPort] = ["You have to hold the cable just right.", NoCharge],
        [ComponentType.Motherboard] = [Dead, NeedsCable],
        [ComponentType.Camera] = ["Every picture looks like it's foggy outside."]
    };

    // At the flea market people sell what they don't understand. None of this helps.
    private static readonly string[] FleaMarketTalk =
    [
        "It works! I just don't have a charger with me.",
        "My nephew says it's fine. He's four.",
        "Hardly used. Dropped a little.",
        "It was working when I put it in the box. In spring.",
        "No idea what it is. My husband wants it gone.",
        "It only needs a bit of love. And maybe a part."
    ];

    // Lint is a bargain, two faults are not.
    private const double JustLintChance = 0.2;
    private const double TwoFleaFaultsChance = 0.35;

    private readonly Random _random;

    public PhoneOfferGenerator(Random random)
    {
        _random = random;
    }

    public static IReadOnlyList<string> CluesFor(ComponentType fault) => Clues[fault];

    /// <param name="phones">What he can get hold of, or null for the models that have always been around.</param>
    public List<PhoneOffer> GenerateEvening(IReadOnlyList<DeviceModel>? phones = null) =>
        Enumerable.Range(0, _random.Next(MinOffers, MaxOffers + 1)).Select(_ => Generate(phones)).ToList();

    public PhoneOffer Generate(IReadOnlyList<DeviceModel>? phones = null)
    {
        phones ??= DeviceCatalog.Phones;
        var model = phones[_random.Next(phones.Count)];
        var first = PickFault(model.Components);
        ComponentType? second = _random.NextDouble() < TwoFaultsChance
            ? PickFault(model.Components.Where(c => c != first))
            : null;

        var device = new Device(model, model.Components.Select(c => new Component(c, isBroken: c == first || c == second)));
        var clue = Pick(Clues[first]);

        // The second clue must say something new, even when both faults could give the same one.
        var friendClue = second is { } other
            ? $"Also: {Pick(Clues[other].Where(c => c != clue).ToArray())}"
            : OnlyOneFault;

        return new PhoneOffer(device, clue, friendClue);
    }

    /// <summary>Three things on Saturday's tables, among the kinds of devices the shop can repair.</summary>
    public List<PhoneOffer> GenerateFleaMarket(IReadOnlyList<DeviceModel> models)
    {
        var talk = FleaMarketTalk.OrderBy(_ => _random.Next()).ToList();
        return Enumerable.Range(0, MaxOffers)
            .Select(i => GenerateFleaOffer(models[_random.Next(models.Count)], talk[i]))
            .ToList();
    }

    private PhoneOffer GenerateFleaOffer(DeviceModel model, string talk)
    {
        var price = UsedPhonePrices.FleaMarket(model);
        var roll = _random.NextDouble();

        if (roll < JustLintChance)
            return new PhoneOffer(Device.CreateWithFault(model, HandsOnRepair.DustyPartOf(model), FaultType.Dirty), talk, "", price);

        var first = PickFault(model.Components);
        ComponentType? second = roll > 1 - TwoFleaFaultsChance ? PickFault(model.Components.Where(c => c != first)) : null;
        var device = new Device(model, model.Components.Select(c => new Component(c, isBroken: c == first || c == second)));

        return new PhoneOffer(device, talk, "", price);
    }

    internal ComponentType PickFault(IEnumerable<ComponentType> components)
    {
        var options = components.ToList();
        var roll = _random.Next(options.Sum(c => Weights[c]));

        foreach (var option in options)
        {
            roll -= Weights[option];
            if (roll < 0)
                return option;
        }

        return options[^1];
    }

    private string Pick(string[] options) => options[_random.Next(options.Length)];
}
