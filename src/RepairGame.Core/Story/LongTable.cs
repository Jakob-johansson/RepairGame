using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <summary>What the evening gave the shop.</summary>
public record LongTableThanks(int Reputation, int Tips, bool Coffee, bool Parts);

/// <summary>
/// The second chapter: Dad's old plan, and the people who can make it happen.
/// Almost everything follows from the dialogues the player has had, so only the date is saved.
/// </summary>
public static class LongTable
{
    public const string TinDialogue = "tin_found";
    public const string PlanDialogue = "inga_tin";
    public const string ToastDialogue = "evening_inga";
    public const string CallDialogue = "evening_call";

    /// <summary>This many must say yes before the note can go up.</summary>
    public const int EnoughGuests = 4;

    public const int ReputationPerGuest = 2;
    public const int TipsPerGuest = 60;

    /// <summary>Everybody who can be asked. Inga comes anyway.</summary>
    public static IReadOnlyList<string> Neighbours { get; } =
        ["Emelie", "Ralf", "Nilla", "Sune", "Agneta", "Lisa", "Mehmet", "Kevin", "Viggo"];

    public static string InviteDialogue(string person) => $"table_{person.ToLowerInvariant()}";
    public static string EveningDialogue(string person) => $"evening_{person.ToLowerInvariant()}";

    /// <summary>The player must have heard about the tin before it means anything to find it.</summary>
    public static bool CanFindTin(IReadOnlySet<string> seen) =>
        seen.Contains(SuneShop.MeetingDialogue) && !seen.Contains(TinDialogue);

    /// <summary>The ones the player has asked. It takes a few of them before the note can go up.</summary>
    public static IReadOnlyList<string> SaidYes(IReadOnlySet<string> seen) =>
        Neighbours.Where(p => seen.Contains(InviteDialogue(p))).ToList();

    /// <summary>Everybody comes, asked or not: the note hangs where the whole street can read it.
    /// Only Viggo can't, before he has moved to town.</summary>
    public static IReadOnlyList<string> Guests(int dayNumber) =>
        Neighbours.Where(p => p != ViggoStory.Name || FixItFast.IsOpen(dayNumber)).ToList();

    /// <summary>The ones who were there, for afterwards.</summary>
    public static IReadOnlyList<string> WhoCame(IReadOnlySet<string> seen) =>
        Neighbours.Where(p => seen.Contains(EveningDialogue(p))).ToList();

    public static bool IsAskingAround(Workshop workshop, IReadOnlySet<string> seen) =>
        seen.Contains(PlanDialogue) && workshop.LongTableDay == 0 && !IsDone(seen);

    public static bool CanPlan(Workshop workshop, IReadOnlySet<string> seen) =>
        IsAskingAround(workshop, seen) && SaidYes(seen).Count >= EnoughGuests;

    /// <summary>Puts up the note. In the morning it's for the same evening, otherwise for the next.</summary>
    public static void Plan(Workshop workshop, WorkDay day, IReadOnlySet<string> seen)
    {
        if (!CanPlan(workshop, seen))
            throw new InvalidOperationException("Not enough people have said yes.");

        workshop.LongTableDay = day.HasOpened ? day.DayNumber + 1 : day.DayNumber;
    }

    /// <summary>Stays true until it has happened, so going to bed too early never loses the evening.</summary>
    public static bool IsPlannedFor(Workshop workshop, int dayNumber, IReadOnlySet<string> seen) =>
        workshop.LongTableDay > 0 && dayNumber >= workshop.LongTableDay && !IsDone(seen);

    public static bool IsDone(IReadOnlySet<string> seen) => seen.Contains(CallDialogue);

    public static bool HasGreetedEverybody(IReadOnlySet<string> seen, int dayNumber) =>
        Guests(dayNumber).All(p => seen.Contains(EveningDialogue(p)));

    /// <summary>The morning after is a little easier. Friends leave something behind.</summary>
    public static LongTableThanks Finish(Workshop workshop, IReadOnlySet<string> seen)
    {
        if (workshop.LongTableDay == 0 || !IsDone(seen))
            throw new InvalidOperationException("The evening isn't over.");

        workshop.LongTableDay = 0;

        var guests = WhoCame(seen);
        bool IsFriendHere(string person) =>
            guests.Contains(person) && workshop.Relationships.GetFriendship(person) >= Relationships.FriendAt;

        var thanks = new LongTableThanks(
            guests.Count * ReputationPerGuest, guests.Count * TipsPerGuest, IsFriendHere("Emelie"), IsFriendHere("Nilla"));

        workshop.Reputation.RecordGoodDeed(thanks.Reputation);
        workshop.Wallet.Earn(thanks.Tips);

        if (thanks.Coffee)
            workshop.HasCoffee = true;

        if (thanks.Parts)
            foreach (var model in DeviceCatalog.Phones)
                workshop.Inventory.Add(PartKey.For(model, ComponentType.Battery), 1);

        return thanks;
    }
}
