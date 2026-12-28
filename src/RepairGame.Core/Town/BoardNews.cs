using RepairGame.Core.Days;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Town;

/// <summary>Something on the notice board that the player can say yes to.</summary>
/// <param name="Key">Not the same for two notes, so the game knows which ones have been read.</param>
/// <param name="IsFromToday">It wasn't there yesterday.</param>
public record BoardOffer(string Key, string Title, bool IsFromToday);

/// <summary>Tells the player when it's worth walking over to the board. The small talk on it is never news.</summary>
public static class BoardNews
{
    public static IReadOnlyList<BoardOffer> Offers(WorkDay day, Workshop workshop, IReadOnlySet<string> seen)
    {
        var offers = new List<BoardOffer>();
        var today = day.DayNumber;
        if (day.OfferedOrder is { } order)
            offers.Add(new($"order {order.Id} {(today - 1) / 7}", order.Title, today == WeeklyOrders.FromDay || (today - 1) % 7 == 0));
        if (day.BoardNote is { } note)
            offers.Add(new($"note {TownRequests.NoteStartsOn(today)}", note.Request.Title, TownRequests.NoteStartsOn(today) == today));
        if (workshop.ActiveErrand is null && Errands.Current(workshop, today) is { } errand)
            offers.Add(new($"errand {errand.Id}", errand.Title, today == MarketDistrict.OpensOnDay));
        if (TownProjects.Current(workshop, today, seen) is { } project)
            offers.Add(new($"project {project.Id}", project.Name, false));
        return offers;
    }

    /// <summary>There is a note on the board that the player hasn't read.</summary>
    public static bool HasUnread(WorkDay day, Workshop workshop, IReadOnlySet<string> seen) =>
        Offers(day, workshop, seen).Any(o => !workshop.ReadNotes.Contains(o.Key));

    public static void MarkRead(WorkDay day, Workshop workshop, IReadOnlySet<string> seen) =>
        workshop.SetReadNotes(Offers(day, workshop, seen).Select(o => o.Key));

    /// <summary>For the morning paper, or null.</summary>
    public static string? Announce(WorkDay day, Workshop workshop, IReadOnlySet<string> seen)
    {
        var titles = Offers(day, workshop, seen).Where(o => o.IsFromToday && !workshop.ReadNotes.Contains(o.Key)).Select(o => $"\"{o.Title}\"").ToList();
        return titles.Count == 0 ? null : $"New on the notice board outside: {string.Join(" and ", titles)}.";
    }
}
