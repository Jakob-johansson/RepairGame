using System.Globalization;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Repairs;

/// <summary>
/// Finding out what's wrong. The meter only shows a number, and the player decides what it means.
/// After a few repairs of the same kind they know it by heart, see <see cref="KnowsByHeart"/>.
/// </summary>
public static class Diagnosis
{
    /// <summary>How many broken parts of one kind the player has to swap before the meter's number speaks for itself.</summary>
    public const int RepairsToLearn = 3;

    /// <summary>What a part that works should show. A broken one is always clearly outside, and one with dirty contacts just below.</summary>
    private sealed record Range(
        string Unit, int Decimals, double Low, double High, double BrokenLow, double BrokenHigh, double CorrodedLow, double CorrodedHigh);

    private static readonly Dictionary<ComponentType, Range> Ranges = new()
    {
        [ComponentType.Battery] = new("V", 1, 3.7, 4.2, 2.3, 3.2, 3.4, 3.6),
        [ComponentType.Screen] = new(" ohm", 0, 45, 55, 12, 30, 37, 42),
        [ComponentType.ChargingPort] = new("V", 1, 4.8, 5.2, 3.1, 4.2, 4.4, 4.7),
        [ComponentType.Motherboard] = new("V", 1, 1.7, 1.9, 0.6, 1.3, 1.5, 1.6),
        [ComponentType.Camera] = new("V", 1, 2.7, 2.9, 1.2, 2.2, 2.4, 2.6),
        [ComponentType.Keyboard] = new(" ohm", 0, 90, 110, 20, 60, 72, 84),
        [ComponentType.Fan] = new(" ohm", 0, 18, 24, 2, 10, 13, 16),
        [ComponentType.Stick] = new(" kohm", 1, 9.0, 11.0, 2.0, 6.0, 7.2, 8.4),
        [ComponentType.CartridgeSlot] = new("V", 1, 3.2, 3.4, 1.1, 2.4, 2.8, 3.0),
        [ComponentType.DiscDrive] = new(" ohm", 0, 28, 36, 4, 15, 19, 25),
        [ComponentType.PowerSupply] = new("V", 1, 11.8, 12.2, 4.0, 9.0, 10.3, 11.4),
        [ComponentType.Crown] = new(" ohm", 0, 70, 80, 8, 35, 48, 60),
        [ComponentType.Sensor] = new("V", 1, 2.1, 2.3, 0.5, 1.4, 1.7, 1.9)
    };

    /// <summary>Can also be dry paste, and that is the only one the meter can't find.</summary>
    internal const string LoudHotQuiet = "It gets loud, then hot, then quiet.";

    /// <summary>What people say when they don't know what's wrong. Every line fits more than one part.</summary>
    private static readonly (string Text, CustomerWish Wish, ComponentType[] Fits)[] VagueComplaints =
    [
        ("It won't turn on.", CustomerWish.NoPower, [ComponentType.Battery, ComponentType.Screen, ComponentType.Motherboard]),
        ("It just shuts down.", CustomerWish.NoPower, [ComponentType.Battery, ComponentType.Motherboard]),
        ("It's always out of battery.", CustomerWish.Charging, [ComponentType.Battery, ComponentType.ChargingPort, ComponentType.Motherboard]),
        ("The camera app crashes.", CustomerWish.Camera, [ComponentType.Camera, ComponentType.Motherboard]),
        ("It gets hot, and then it dies.", CustomerWish.Heat, [ComponentType.Battery, ComponentType.Fan, ComponentType.Motherboard]),
        ("The screen goes dark now and then.", CustomerWish.Screen, [ComponentType.Screen, ComponentType.Battery, ComponentType.Motherboard]),
        ("It doesn't care what I press.", CustomerWish.Screen, [ComponentType.Screen, ComponentType.Keyboard, ComponentType.Stick, ComponentType.Crown, ComponentType.Motherboard]),
        ("It only wakes up on the charger.", CustomerWish.Charging, [ComponentType.Battery, ComponentType.ChargingPort]),

        // Consoles
        ("It says there is no game in it. There is.", CustomerWish.Game, [ComponentType.CartridgeSlot, ComponentType.Motherboard]),
        ("It just spins and thinks.", CustomerWish.Game, [ComponentType.DiscDrive, ComponentType.Motherboard]),
        ("The light blinks, and then nothing.", CustomerWish.NoPower, [ComponentType.PowerSupply, ComponentType.Motherboard]),
        (LoudHotQuiet, CustomerWish.Heat, [ComponentType.PowerSupply, ComponentType.Fan, ComponentType.Motherboard]),

        // Watches
        ("It thinks I'm asleep. I'm not.", CustomerWish.Pulse, [ComponentType.Sensor, ComponentType.Crown]),
        ("It gets everything wrong, and then it dies.", CustomerWish.Pulse, [ComponentType.Sensor, ComponentType.Battery])
    ];

    /// <summary>The number on the meter. The same part always shows the same number, until it's swapped.</summary>
    public static string Measure(RepairJob job, ComponentType type)
    {
        var part = job.Device.GetComponent(type);
        var range = Ranges[type];
        var (low, high) = part.IsBroken ? (range.BrokenLow, range.BrokenHigh)
            : part.IsCorroded ? (range.CorrodedLow, range.CorrodedHigh)
            : (range.Low, range.High);

        // string.GetHashCode is different every time the game starts, so the name is added up by hand.
        var seed = job.CustomerName.Sum(letter => letter) * 7 + job.Price * 13 + (int)type * 31 + (part.IsReplaced ? 17 : 0);
        return Format(low + (high - low) * (seed % 11) / 10.0, range);
    }

    /// <summary>For example "3.7 to 4.2V".</summary>
    public static string HealthyRange(ComponentType type)
    {
        var range = Ranges[type];
        return $"{range.Low.ToString($"F{range.Decimals}", CultureInfo.InvariantCulture)} to {Format(range.High, range)}";
    }

    /// <summary>What a part shows when only its contacts are dirty.</summary>
    public static string CorrodedRange(ComponentType type)
    {
        var range = Ranges[type];
        return $"{range.CorrodedLow.ToString($"F{range.Decimals}", CultureInfo.InvariantCulture)} to {Format(range.CorrodedHigh, range)}";
    }

    public static bool KnowsByHeart(Workshop workshop, ComponentType type) =>
        workshop.GetExperience(type) >= RepairsToLearn;

    /// <summary>The number speaks for itself: thanks to experience, or a meter that does the thinking.</summary>
    public static bool CanRead(Workshop workshop, ComponentType type) =>
        KnowsByHeart(workshop, type) || workshop.Upgrades.Has(UpgradeType.SmartMeter);

    /// <summary>Only what makes sense for the model: at least two of its parts could be the reason.</summary>
    internal static IReadOnlyList<string> VagueComplaintsFor(ComponentType type, DeviceModel model) =>
        VagueComplaints.Where(c => c.Fits.Contains(type) && model.Components.Contains(c.Fits[0]) && c.Fits.Count(model.Components.Contains) > 1).Select(c => c.Text).ToList();

    /// <summary>
    /// What the customer has decided is wrong, or null for a complaint that is already clear.
    /// It's one of the parts that fit, so it can just as well be right as wrong.
    /// </summary>
    internal static string? GuessFor(string complaint, DeviceModel model, Random random)
    {
        var fits = VagueComplaints.FirstOrDefault(c => c.Text == complaint).Fits?.Where(model.Components.Contains).ToList();
        if (fits is null or { Count: < 2 })
            return null;

        var part = fits[random.Next(fits.Count)];
        return $"{RepairJob.Guess} the {part.Name()}.";
    }

    /// <summary>The symptom a vague customer talks about, or null if the customer said something clearer.</summary>
    internal static CustomerWish? VagueWish(RepairJob job) =>
        VagueComplaints.Where(c => c.Text == job.ShortComplaint).Select(c => (CustomerWish?)c.Wish).FirstOrDefault();

    private static string Format(double value, Range range) =>
        value.ToString($"F{range.Decimals}", CultureInfo.InvariantCulture) + range.Unit;
}
