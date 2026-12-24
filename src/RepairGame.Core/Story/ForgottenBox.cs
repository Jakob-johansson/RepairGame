using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <param name="Owner">Who gets it back, and also the name in the dialogues.</param>
/// <param name="Ticket">What Dad wrote about the fault, shown at the bench.</param>
public record ForgottenPhone(string Owner, string Ticket, string ModelId, IReadOnlyList<ComponentType> Faults);

/// <summary>
/// A box of phones that nobody collected. The player repairs them one at a time and takes them back to their owners in town.
/// What has been returned follows from the dialogues, so only the phone being worked on is saved.
/// </summary>
public static class ForgottenBox
{
    public const string FoundDialogue = "box_found";
    public const string EmptyDialogue = "box_empty";

    /// <summary>When the player knows the job, and has met most people in town.</summary>
    public const int FromDay = 8;

    public const int ReputationPerPhone = 2;
    public const int ReputationForAll = 5;

    public static IReadOnlyList<ForgottenPhone> All { get; } =
    [
        new("Kevin", "Wanted to see if it floats.", "qelvo-3", [ComponentType.Screen]),
        new("Lisa", "She'll be right back.", "pomelo-x", [ComponentType.Battery]),
        new("Ralf", "Says he doesn't want it back.", "qelvo-3", [ComponentType.Battery, ComponentType.ChargingPort]),
        new("Emelie", "Her mother's. Flour in the port.", "pomelo-x", [ComponentType.ChargingPort]),
        new("Mehmet", "His wife's. Paid in advance.", "qelvo-3", [ComponentType.Battery])
    ];

    public static string TicketDialogue(string owner) => $"ticket_{owner.ToLowerInvariant()}";
    public static string ReturnDialogue(string owner) => $"return_{owner.ToLowerInvariant()}";

    /// <summary>One discovery at a time: the cake tin comes first if it's waiting to be found.</summary>
    public static bool CanFind(int dayNumber, IReadOnlySet<string> seen) =>
        dayNumber >= FromDay && seen.Contains(IngaStory.PickupDialogue)
        && !seen.Contains(FoundDialogue) && !LongTable.CanFindTin(seen);

    /// <summary>The next phone in the box, or null when they have all been returned.</summary>
    public static ForgottenPhone? Next(IReadOnlySet<string> seen) =>
        All.FirstOrDefault(p => !seen.Contains(ReturnDialogue(p.Owner)));

    public static bool CanTake(Workshop workshop, IReadOnlySet<string> seen) =>
        seen.Contains(FoundDialogue) && workshop.ForgottenJob is null && Next(seen) is not null;

    /// <summary>Puts the next phone on the bench.</summary>
    public static RepairJob Take(Workshop workshop, IReadOnlySet<string> seen)
    {
        if (!CanTake(workshop, seen))
            throw new InvalidOperationException("There is nothing to take from the box.");

        var phone = Next(seen)!;
        var model = DeviceCatalog.Get(phone.ModelId);
        var device = new Device(model, model.Components.Select(type => new Component(type, isBroken: phone.Faults.Contains(type))));
        return workshop.ForgottenJob = CreateJob(phone.Owner, device);
    }

    /// <summary>Nobody pays for these. The parts are on the house.</summary>
    internal static RepairJob CreateJob(string owner, Device device) =>
        new(owner, All.Single(p => p.Owner == owner).Ticket, device, price: 0);

    public static bool IsReadyFor(Workshop workshop, string person) =>
        workshop.ForgottenJob is { IsDone: true } job && job.CustomerName == person;

    public static void GiveBack(Workshop workshop, string person)
    {
        if (!IsReadyFor(workshop, person))
            throw new InvalidOperationException($"There is no repaired phone for {person}.");

        workshop.ForgottenJob = null;
        workshop.Reputation.RecordGoodDeed(ReputationPerPhone);
    }

    /// <summary>Everything is returned, and the player hasn't looked in the empty box yet.</summary>
    public static bool IsNewlyEmpty(IReadOnlySet<string> seen) =>
        seen.Contains(FoundDialogue) && Next(seen) is null && !seen.Contains(EmptyDialogue);

    public static void Finish(Workshop workshop) => workshop.Reputation.RecordGoodDeed(ReputationForAll);

    /// <summary>Where the player can meet the owner next, for example "Kevin is in the bar tomorrow evening."</summary>
    public static string DescribeOwner(string owner, WorkDay day)
    {
        if (owner == Cafe.OwnerName)
            return $"{owner} is in the cafe.";
        if (owner == Bar.OwnerName)
            return $"{owner} is in his bar in the evenings.";

        // Every morning and evening from now on. Everybody goes out at least once in two weeks, even in a rainy one.
        for (var time = TownHours.IsMorning(day) ? 0 : 1; time < 28; time++)
        {
            var (dayNumber, isEvening) = (day.DayNumber + time / 2, time % 2 == 1);
            var place = Townspeople.WhereIs(owner, dayNumber, isEvening);
            if (place != TownPlace.Home)
                return $"{owner} is {DescribePlace(place)} {DescribeTime(dayNumber, isEvening, day.DayNumber)}.";
        }

        return $"{owner} is somewhere in town.";
    }

    private static string DescribeTime(int dayNumber, bool isEvening, int today)
    {
        var part = isEvening ? "evening" : "morning";
        return dayNumber == today ? $"this {part}"
            : dayNumber == today + 1 ? $"tomorrow {part}"
            : $"on {Calendar.WeekdayOf(dayNumber)} {part}";
    }

    private static string DescribePlace(TownPlace place) => place switch
    {
        TownPlace.Cafe => "in the cafe",
        TownPlace.Bar => "in the bar",
        TownPlace.Park => "in the park",
        TownPlace.BusStop => "at the bus stop",
        TownPlace.NoticeBoard => "by the notice board",
        _ => "at the market"
    };
}
