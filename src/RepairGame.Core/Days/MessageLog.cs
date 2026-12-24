namespace RepairGame.Core.Days;

/// <param name="Time">For example "Friday 14:20".</param>
public record LoggedMessage(string Text, string Time);

/// <summary>What has been said and has happened, newest first, for whoever missed it the first time.</summary>
public class MessageLog
{
    public const int MaxMessages = 30;

    private readonly List<LoggedMessage> _messages = new();

    public IReadOnlyList<LoggedMessage> Messages => _messages;
    public int UnreadCount { get; private set; }

    public void Add(string text, string time)
    {
        // Pressing E at the same thing again is not news, and some messages grow by a sentence.
        if (_messages.Count > 0 && text.StartsWith(_messages[0].Text))
        {
            _messages[0] = new LoggedMessage(text, time);
            return;
        }

        _messages.Insert(0, new LoggedMessage(text, time));
        if (_messages.Count > MaxMessages)
            _messages.RemoveAt(MaxMessages);

        UnreadCount = Math.Min(UnreadCount + 1, MaxMessages);
    }

    public void MarkAsRead() => UnreadCount = 0;

    public void Clear()
    {
        _messages.Clear();
        UnreadCount = 0;
    }
}

/// <summary>
/// Remembers which hints the player has seen, so walking in and out of a room doesn't repeat them.
/// After a few days a hint may be useful again.
/// </summary>
public class HintMemory
{
    public const int QuietDays = 3;

    private readonly Dictionary<string, int> _shownOnDay = new();

    /// <summary>True when the hint is worth showing now, and then it counts as shown.</summary>
    public bool TryShow(string hint, int dayNumber)
    {
        if (hint == "" || _shownOnDay.TryGetValue(hint, out var day) && dayNumber - day < QuietDays)
            return false;

        _shownOnDay[hint] = dayNumber;
        return true;
    }

    public void Clear() => _shownOnDay.Clear();
}
