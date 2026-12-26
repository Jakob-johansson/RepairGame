using RepairGame.Core.Days;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Bookings;

/// <summary>Requests from the booking page, and the times the player has said yes to.</summary>
public class BookingCalendar
{
    public const int MaxPerDay = 3;
    public const int MaxRequests = 3;

    private const int FirstTime = 10 * 60;
    private const int LastTime = 15 * 60;
    private const int TimeStep = 30;
    private const int MaxDaysAhead = 5;
    private const double SecondRequestChance = 0.5;

    // Quick fixes are never booked, they take a minute at the counter.
    private const int Attempts = 10;

    private readonly List<Booking> _bookings = new();

    public IEnumerable<Booking> Requests => _bookings.Where(b => !b.IsAccepted).OrderBy(b => b.Day).ThenBy(b => b.Minute);
    public IEnumerable<Booking> Accepted => _bookings.Where(b => b.IsAccepted).OrderBy(b => b.Day).ThenBy(b => b.Minute);
    internal IReadOnlyList<Booking> All => _bookings;

    public IEnumerable<Booking> AcceptedOn(int day) => Accepted.Where(b => b.Day == day);

    public bool CanAccept(Booking booking) =>
        !booking.IsAccepted && _bookings.Contains(booking) && !IsFull(booking.Day);

    /// <summary>The player can only promise so much on one day.</summary>
    public bool IsFull(int day) => AcceptedOn(day).Count() >= MaxPerDay;

    /// <summary>The next day with room for this customer, when the one they asked for is full.</summary>
    public int FindOtherDay(Booking booking, DaysOff daysOff)
    {
        var day = daysOff.NextOpenDay(booking.Day);
        while (IsFull(day))
            day = daysOff.NextOpenDay(day);
        return day;
    }

    /// <summary>Says yes, but to another day than the customer asked for.</summary>
    public void AcceptOn(Booking booking, int day)
    {
        if (booking.IsAccepted || !_bookings.Contains(booking) || IsFull(day))
            throw new InvalidOperationException("That booking can't be moved there.");

        booking.Day = day;
        booking.IsAccepted = true;
    }

    public void Accept(Booking booking)
    {
        if (!CanAccept(booking))
            throw new InvalidOperationException("That booking can't be accepted.");

        booking.IsAccepted = true;
    }

    /// <summary>Saying no to a request costs nothing, unlike turning somebody away at the counter.</summary>
    public void Decline(Booking booking)
    {
        if (booking.IsAccepted || !_bookings.Remove(booking))
            throw new InvalidOperationException("That is not an open request.");
    }

    internal void Add(Booking booking) => _bookings.Add(booking);

    /// <summary>Clears everything up to yesterday, and requests for today that never got an answer.</summary>
    /// <returns>How many people had a time that the shop missed.</returns>
    internal int RemoveOld(int today)
    {
        var missed = Accepted.Count(b => b.Day < today);
        _bookings.RemoveAll(b => b.Day < today || (!b.IsAccepted && b.Day == today));
        return missed;
    }

    /// <summary>For when the shop is closed that day. Requests that wait for an answer are moved too.</summary>
    internal void Move(int fromDay, int toDay)
    {
        foreach (var booking in _bookings.Where(b => b.Day == fromDay))
            booking.Day = toDay;
    }

    /// <summary>New requests for the days ahead, never for today, so there is always time to order parts.</summary>
    internal void AddRequests(int today, Func<RepairJob> createJob, Random random, DaysOff daysOff)
    {
        var openDays = Enumerable.Range(today + 1, MaxDaysAhead).Where(d => !daysOff.Contains(d) && !IsFull(d)).ToList();
        if (openDays.Count == 0)
            return;

        var count = random.NextDouble() < SecondRequestChance ? 2 : 1;

        for (var i = 0; i < count && Requests.Count() < MaxRequests; i++)
        {
            var day = openDays[random.Next(openDays.Count)];
            var freeTimes = Enumerable.Range(0, (LastTime - FirstTime) / TimeStep + 1)
                .Select(step => FirstTime + step * TimeStep)
                .Where(minute => _bookings.All(b => b.Day != day || b.Minute != minute))
                .ToList();

            var job = Enumerable.Range(0, Attempts).Select(_ => createJob()).FirstOrDefault(j => !j.IsQuickFix);
            if (job is not null)
                Add(new Booking(job, day, freeTimes[random.Next(freeTimes.Count)]));
        }
    }

    /// <summary>Everybody whose time has come. They are taken off the list, because now they stand in the shop.</summary>
    internal IReadOnlyList<Booking> TakeDue(int day, int minute)
    {
        var due = AcceptedOn(day).Where(b => minute >= b.Minute).ToList();
        foreach (var booking in due)
            _bookings.Remove(booking);

        return due;
    }
}
