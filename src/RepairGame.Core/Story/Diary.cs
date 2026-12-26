using RepairGame.Core.Days;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

public record DiaryEntry(int Day, string Text);

/// <summary>The player's own diary. It writes itself at bedtime, from what happened during the day.</summary>
public class Diary
{
    /// <summary>A whole year fits, so nothing from the first one is lost before it's over.</summary>
    public const int MaxEntries = Seasons.DaysPerYear;

    private readonly List<DiaryEntry> _entries = new();
    private readonly List<string> _today = new();

    public IReadOnlyList<DiaryEntry> Entries => _entries;

    /// <summary>Something worth remembering, one short sentence. It's written down when the day is over.</summary>
    internal void Remember(string sentence)
    {
        if (!_today.Contains(sentence))
            _today.Add(sentence);
    }

    internal void Restore(IEnumerable<DiaryEntry> entries) => _entries.AddRange(entries);

    /// <param name="talkedTo">People who said something new today.</param>
    public void Write(WorkDay day, IReadOnlyCollection<string> talkedTo)
    {
        var report = day.Report;
        var sentences = new List<string>
        {
            day.IsDayOff ? "Day off."
                : report.CompletedJobs == 0 ? "No repairs finished today."
                : report.CompletedJobs == 1 ? "One happy customer."
                : $"{report.CompletedJobs} repairs."
        };

        // On a day off the player never saw what everybody else came in with.
        if (day is { IsDayOff: false, Event: { } today })
            sentences.Add(today.Memory);

        if (report.CompletedJobs >= 3 && report.CleanJobs == report.CompletedJobs)
            sentences.Add("Not one mistake.");
        if (report.PhonesSold > 0)
            sentences.Add(report.PhonesSold == 1 ? "Sold a phone." : $"Sold {report.PhonesSold} phones.");
        sentences.AddRange(_today);
        if (talkedTo.Count > 0)
            sentences.Add($"Talked to {JoinNames(talkedTo)}.");
        if (Weather.IsSnowy(day.DayNumber))
            sentences.Add("It snowed.");

        _today.Clear();
        _entries.Add(new DiaryEntry(day.DayNumber, string.Join(" ", sentences)));
        if (_entries.Count > MaxEntries)
            _entries.RemoveAt(0);
    }

    internal static string JoinNames(IReadOnlyCollection<string> names) =>
        names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.SkipLast(1))} and {names.Last()}";
}
