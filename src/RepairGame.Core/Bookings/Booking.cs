using RepairGame.Core.Jobs;

namespace RepairGame.Core.Bookings;

/// <summary>Somebody who wants to come in at a certain time. The player knows the problem in advance, and can order parts.</summary>
public class Booking
{
    /// <summary>People pay a little more to skip the uncertainty.</summary>
    public const double PriceMultiplier = 1.1;

    public RepairJob Job { get; }
    public int Day { get; internal set; }
    public int Minute { get; }

    /// <summary>False while the request still waits for an answer.</summary>
    public bool IsAccepted { get; internal set; }

    internal Booking(RepairJob job, int day, int minute, bool isAccepted = false)
    {
        Job = job;
        Day = day;
        Minute = minute;
        IsAccepted = isAccepted;
    }
}
