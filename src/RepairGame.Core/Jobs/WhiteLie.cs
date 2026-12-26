using RepairGame.Core.Devices;

namespace RepairGame.Core.Jobs;

/// <summary>Something a customer says that isn't quite true. Whoever opens the device finds out.</summary>
/// <param name="Claim">What they say at the counter.</param>
/// <param name="Trace">What is found inside.</param>
/// <param name="Kind">How the trace looks on the bench.</param>
/// <param name="Instead">Said instead of the usual complaint, when that would have given it away.</param>
/// <param name="Confession">What they say when they can't keep it up any longer.</param>
public sealed record WhiteLie(LieKind Kind, string Claim, string Trace, string Confession, string? Instead = null);

public enum LieKind
{
    Water,
    Tinkered,
    Dropped
}

/// <summary>What the player says about it when the customer is back.</summary>
public enum TruthTalk
{
    SayNothing,
    TellThem,
    ChargeExtra
}

/// <param name="Words">What the customer answers.</param>
/// <param name="Extra">What they pay on top of the price.</param>
public sealed record TruthAnswer(string Words, int Extra, bool IsGood);

public static class WhiteLies
{
    /// <summary>Not while the player still learns to swap parts.</summary>
    public const int FromDay = 6;

    /// <summary>What drying, cleaning and cutting off tape is worth, as a share of the price.</summary>
    public const double ExtraShare = 0.15;

    public const int RelievedBonus = 2;
    public const int DiscreetBonus = 1;
    public const int OffendedPenalty = 2;

    private const string JustStopped = "It just stopped. From one day to the next.";

    public static IReadOnlyList<WhiteLie> All { get; } =
    [
        new(LieKind.Water, "And no, it has never been near water.", "A dried puddle, and it smells of soup. \"Never near water\", they said.",
            "It was soup. Is soup water?", JustStopped),
        new(LieKind.Water, "It has NOT been in the bath, if you wonder.", "It smells of lavender in here. There's even a bit of foam.",
            "I dropped it in the bath. I was looking at pictures of ducks.", JustStopped),
        new(LieKind.Tinkered, "Nobody has opened it. Nobody.", "Somebody HAS opened it. There's a plaster on the inside. With a bear on it.",
            "I watched a video. The man in it made it look so easy."),
        new(LieKind.Tinkered, "I haven't touched it, I promise.", "A plaster, and half a toothpick. Somebody has been in here before you.",
            "I only wanted to look. Then there was a spring, and then there wasn't."),
        new(LieKind.Dropped, "I have never dropped it. Never.", "There's gravel in here, and a small leaf. It has been on the ground, and hard.",
            "Off the balcony. Second floor. I counted."),
        new(LieKind.Dropped, "It was lying on the table all the time.", "Grass, and one tiny stone. That must be some table.",
            "It was on the table. The table was on the roof of the car.")
    ];

    // Everybody has their own way, and it never changes. The player learns who is who.
    private static readonly HashSet<string> Proud = ["Agneta", "Bengt", "Goran", "Sonja", "Hugo", "Ellen"];

    /// <summary>They would rather not talk about it. The others are glad when somebody asks.</summary>
    public static bool IsProud(string name) => Proud.Contains(name);

    /// <summary>The claim is a part of what they said, so it doesn't have to be saved.</summary>
    internal static WhiteLie? In(string complaint) => All.FirstOrDefault(lie => complaint.EndsWith(lie.Claim, StringComparison.Ordinal));

    /// <summary>The same job, but with a story that doesn't quite add up. Null when there is nothing to hide.</summary>
    internal static RepairJob? Hide(RepairJob job, Random random)
    {
        if (job.IsQuickFix || job.IsRescue || job.StoryId is not null || job.HasSecondComplaint || job.Complaint.Contains(RepairJob.Guess))
            return null;

        var fault = job.Device.Components.FirstOrDefault(c => c.HasFault);
        LieKind? kind = fault switch
        {
            { IsCorroded: true } or { Need: FaultType.Leaking } => LieKind.Water,
            { IsCracked: true } or { IsBroken: false } or null => null, // everybody can see it, or it isn't anybody's fault
            { Type: ComponentType.Screen or ComponentType.Camera } => LieKind.Dropped,
            _ => LieKind.Tinkered
        };
        var options = All.Where(lie => lie.Kind == kind).ToList();
        if (options.Count == 0)
            return null;

        var lie = options[random.Next(options.Count)];
        return new RepairJob(job.CustomerName, $"{lie.Instead ?? job.Complaint} {lie.Claim}", job.Device, job.Price);
    }

    /// <summary>What can be seen on them while they wait, and tells what they are like.</summary>
    public static string Mood(string name) => IsProud(name)
        ? "They look you straight in the eye, a little too long."
        : "They look at their shoes.";

    internal static TruthAnswer Answer(RepairJob job, TruthTalk talk)
    {
        var isProud = IsProud(job.CustomerName);
        var extra = (int)Math.Round(job.Price * ExtraShare / 10) * 10;
        return talk switch
        {
            TruthTalk.TellThem when isProud => new("Hm. It must have been somebody else.", 0, false),
            TruthTalk.TellThem => new($"{job.Lie!.Confession} Thank you for not laughing.", 0, true),
            TruthTalk.ChargeExtra when isProud => new("Are you calling me a liar? I pay what we agreed on.", 0, false),
            TruthTalk.ChargeExtra => new("That's fair. I know why.", extra, true),
            _ => isProud ? new("Thank you. For not asking.", 0, true) : new("Thanks! Eh. Bye!", 0, true)
        };
    }
}
