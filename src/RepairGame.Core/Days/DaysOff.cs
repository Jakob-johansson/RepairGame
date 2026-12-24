namespace RepairGame.Core.Days;

/// <summary>The days when the sign on the door stays on CLOSED. Changed through <see cref="WorkDay"/>, which also moves the customers.</summary>
public class DaysOff
{
    private readonly SortedSet<int> _days = new();

    public IEnumerable<int> All => _days;

    public bool Contains(int day) => _days.Contains(day);

    /// <summary>The first day after this one when somebody is at the counter.</summary>
    public int NextOpenDay(int after)
    {
        var day = after + 1;
        while (_days.Contains(day))
            day++;
        return day;
    }

    internal void Add(int day) => _days.Add(day);
    internal void Remove(int day) => _days.Remove(day);
    internal void RemoveBefore(int today) => _days.RemoveWhere(d => d < today);
}
