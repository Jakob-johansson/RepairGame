using RepairGame.Core.Devices;

namespace RepairGame.Core.Jobs;

/// <summary>How a visit ended, which is what the customer remembers the next time.</summary>
public enum VisitEnd
{
    Repaired,
    CleanJob,
    Helped,
    NotReady,
    TurnedAway,
    GaveUp
}

/// <param name="HappyVisits">How many times they have left with a smile.</param>
/// <param name="Part">What was wrong the last time, or null when it wasn't about a part.</param>
/// <param name="IsHonest">Once told the truth and was not laughed at. Since then there are no more stories.</param>
public record CustomerCard(string Name, int HappyVisits, int LastDay, string ModelId, ComponentType? Part, VisitEnd LastEnd, bool IsHonest = false)
{
    public bool IsRegular => HappyVisits >= CustomerBook.VisitsToBeRegular;
}

/// <summary>What the everyday customers remember about the shop. People with a story of their own are not in here.</summary>
public class CustomerBook
{
    /// <summary>From here on they don't ask what it costs at FixItFast, and wait a little longer.</summary>
    public const int VisitsToBeRegular = 3;
    public const double RegularPatience = 1.3;

    /// <summary>How long somebody goes on telling friends about a good repair.</summary>
    private const int TalksAboutItFor = 7;

    private readonly Dictionary<string, CustomerCard> _cards = new();

    public IReadOnlyCollection<CustomerCard> Cards => _cards.Values;

    public CustomerCard? Find(string name) => _cards.GetValueOrDefault(name);

    public bool IsRegular(string name) => Find(name) is { IsRegular: true };

    internal void Record(RepairJob job, VisitEnd end, int day)
    {
        if (!RepairJobGenerator.CustomerNames.Contains(job.CustomerName))
            return;

        var isHappy = end is VisitEnd.Repaired or VisitEnd.CleanJob or VisitEnd.Helped;
        _cards[job.CustomerName] = new CustomerCard(
            job.CustomerName, (Find(job.CustomerName)?.HappyVisits ?? 0) + (isHappy ? 1 : 0),
            day, job.Device.Model.Id, job.FirstFault, end, IsHonest(job.CustomerName));
    }

    public bool IsHonest(string name) => Find(name) is { IsHonest: true };

    /// <summary>After <see cref="Record"/>, for somebody who was relieved to talk about it.</summary>
    internal void RecordHonesty(string name)
    {
        if (Find(name) is { } card)
            _cards[name] = card with { IsHonest = true };
    }

    internal void Restore(CustomerCard card) => _cards[card.Name] = card;

    /// <summary>What a customer says about the last time, or who sent them here. Null when there is nothing to say.</summary>
    public string? Greet(RepairJob job, int day)
    {
        if (!RepairJobGenerator.CustomerNames.Contains(job.CustomerName))
            return null;

        return Find(job.CustomerName) is { } card ? Remember(card, job) : MentionFriend(job.CustomerName, day);
    }

    private static string Remember(CustomerCard card, RepairJob job)
    {
        var model = DeviceCatalog.Get(card.ModelId).Name;
        var isOther = card.ModelId != job.Device.Model.Id;
        var part = card.Part is { } type ? Name(type) : "phone";

        // Nobody praises a part that is the problem today, or a phone that was in the attic all the time. Then they have two of them.
        var isSameModelAgain = !isOther && (SeasonalFaults.HasBeenPutAway(job.Complaint)
            || card.Part is { } last && (HasTroubleWith(job, last) || job.Complaint.Contains(part, StringComparison.OrdinalIgnoreCase)));

        return card.LastEnd switch
        {
            VisitEnd.NotReady => "Last time it took a while. I'm giving you another chance.",
            VisitEnd.TurnedAway => "You couldn't help me last time. I thought I'd try again.",
            VisitEnd.GaveUp => "I couldn't wait last time. Today I have more time.",
            VisitEnd.Helped => "I haven't pressed anything red since last time. Almost.",
            _ when job.IsRescue => "I know, I know. I should have come to you first.",
            _ when card.IsHonest && !card.IsRegular => "I'll tell you the truth right away this time.",
            _ when card.IsRegular => "Me again! I don't even look at other shops." + (isOther ? $" The {model} says hello." : ""),
            _ when isSameModelAgain => $"The {model} you fixed still works! This is my other one.",
            VisitEnd.CleanJob when isOther => $"You found the fault in my {model} at once. Now it's this one.",
            VisitEnd.CleanJob => $"The {part} has been perfect since last time. This is something new.",
            _ => isOther ? $"The {model} still works! This one is another story." : $"The {part} still works! Now it's something else."
        };
    }

    private static bool HasTroubleWith(RepairJob job, ComponentType type) =>
        job.Device.Components.Any(c => c.Type == type && c.HasFault);

    // Decided by the name and the day, so the same customer always tells the same story.
    private string? MentionFriend(string name, int day)
    {
        if ((name.Sum(letter => letter) + day) % 3 != 0)
            return null;

        var friend = _cards.Values
            .Where(c => c.LastEnd is VisitEnd.Repaired or VisitEnd.CleanJob && day - c.LastDay <= TalksAboutItFor)
            .MaxBy(c => c.LastDay);
        return friend is null ? null : $"{friend.Name} sent me. You fixed their {DeviceCatalog.Get(friend.ModelId).Name}.";
    }

    private static string Name(ComponentType type) => ComponentNames.Name(type);
}
