using RepairGame.Core.Jobs;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Days;

/// <summary>Planning ahead: pickups later in the week, days off and the list of parts to order.</summary>
public partial class WorkDay
{
    /// <summary>How far ahead anything can be planned. Less than a week, so a weekday always means one day only.</summary>
    public const int MaxDaysAhead = 6;

    /// <summary>People wait this long without asking for a lower price.</summary>
    public const int FreeWaitDays = 2;
    public const double DiscountPerExtraDay = 0.05;

    // --- Pickups later in the week ---

    /// <summary>The days a customer can be asked to come back on. Never empty.</summary>
    public IReadOnlyList<int> LaterDays
    {
        get
        {
            var open = Enumerable.Range(DayNumber + 1, MaxDaysAhead).Where(d => !_workshop.DaysOff.Contains(d)).ToList();
            return open.Count > 0 ? open : [_workshop.DaysOff.NextOpenDay(DayNumber)];
        }
    }

    /// <summary>What the customer pays if they get the device back on that day.</summary>
    public int PriceFor(RepairJob job, int pickupDay)
    {
        var extraDays = Math.Clamp(pickupDay - DayNumber, FreeWaitDays, MaxDaysAhead) - FreeWaitDays;
        return (int)Math.Round(job.Price * (1 - DiscountPerExtraDay * extraDays));
    }

    /// <summary>Between two pickups in the morning, so that everybody doesn't come at once.</summary>
    public const int PickupGap = 10;
    public const int LastMorningPickupTime = TomorrowPickupTime + 6 * PickupGap;

    /// <summary>When the next one can pick something up that morning: the first time that the fewest others have got.</summary>
    public int GetMorningPickupTime(int day)
    {
        var taken = _workshop.RepairShelf.Where(d => d.PickupDay == day).Select(d => d.PickupMinute).ToList();
        return Enumerable.Range(0, (LastMorningPickupTime - TomorrowPickupTime) / PickupGap + 1)
            .Select(i => TomorrowPickupTime + i * PickupGap)
            .MinBy(time => taken.Count(t => t >= time && t < time + PickupGap));
    }

    private (int Day, int Minute) GetNextMorningPickup()
    {
        var day = _workshop.DaysOff.NextOpenDay(DayNumber);
        return (day, GetMorningPickupTime(day));
    }

    public bool CanAcceptDropOffUntil(int pickupDay) => CanTakeInRepair && LaterDays.Contains(pickupDay);

    /// <summary>Takes in the next customer's device, and promises to have it ready in the morning on that day.</summary>
    public DroppedOffJob AcceptDropOffUntil(int pickupDay)
    {
        if (!CanAcceptDropOffUntil(pickupDay))
            throw new InvalidOperationException("Cannot accept that drop-off.");

        var job = Dequeue().Job;
        job.LowerPrice(PriceFor(job, pickupDay));
        Report.RecordDroppedOff();
        return _workshop.DropOff(job, pickupDay, GetMorningPickupTime(pickupDay));
    }

    // --- Days off ---

    public bool IsDayOff => _workshop.DaysOff.Contains(DayNumber);

    /// <summary>Today can only be taken off before the shop opens. The first day is for learning the job.</summary>
    public bool CanTakeOff(int day) =>
        day > 1 && day <= DayNumber + MaxDaysAhead && !_workshop.DaysOff.Contains(day)
        && (day > DayNumber || day == DayNumber && !HasOpened);

    /// <summary>How many have been promised something on that day, and must come another day if the shop is closed.</summary>
    public int CountPromised(int day) => PickupsOn(day).Count() + _workshop.Bookings.AcceptedOn(day).Count();

    /// <summary>Closes the shop for a day. Everybody with a promise is moved to the next open day, and they don't like it.</summary>
    public void TakeOff(int day)
    {
        if (!CanTakeOff(day))
            throw new InvalidOperationException("That day can't be taken off.");

        var promised = CountPromised(day);
        _workshop.DaysOff.Add(day);
        var nextOpenDay = _workshop.DaysOff.NextOpenDay(day);

        foreach (var pickup in PickupsOn(day).ToList())
            pickup.Reschedule(nextOpenDay, GetMorningPickupTime(nextOpenDay));

        _workshop.Bookings.Move(day, nextOpenDay);
        _workshop.Reputation.RecordCustomersSentHome(promised);
    }

    public bool CanCancelDayOff(int day) =>
        _workshop.DaysOff.Contains(day) && (day > DayNumber || day == DayNumber && !IsClosed);

    /// <summary>Opens that day after all. Customers who were moved keep their new time.</summary>
    public void CancelDayOff(int day)
    {
        if (!CanCancelDayOff(day))
            throw new InvalidOperationException("That is not a day off.");

        _workshop.DaysOff.Remove(day);
    }

    public bool CanRest => IsDayOff && !IsClosed;

    /// <summary>Lets a day off pass, so everything that happens in the evening can begin.</summary>
    public void RestUntilEvening()
    {
        if (!CanRest)
            throw new InvalidOperationException("It's not a day off, or already evening.");

        CurrentTime = ClosingTime;
    }

    // Something that is overdue is also waiting for the shop to open.
    private IEnumerable<DroppedOffJob> PickupsOn(int day) =>
        _workshop.RepairShelf.Where(d => d.PickupDay == day || day == DayNumber && d.PickupDay < day);

    // --- Parts to order ---

    /// <summary>
    /// Parts that the meter has shown are broken, and that are neither here, on their way nor on the list.
    /// Nothing the player hasn't found out yet is given away.
    /// </summary>
    public IReadOnlyDictionary<PartKey, int> PartsToNote => BenchJobs
        .SelectMany(job => job.Device.Components
            .Where(c => c.IsBroken && c.IsTested)
            .Select(c => PartKey.For(job.Device.Model, c.Type)))
        .GroupBy(part => part)
        .Select(g => (Part: g.Key, Missing: g.Count()
            - _workshop.Inventory.GetCount(g.Key)
            - _workshop.PendingOrders.Concat(_workshop.Storage).Where(o => o.Part == g.Key).Sum(o => o.Quantity)
            - _workshop.Notes.GetCount(g.Key)))
        .Where(p => p.Missing > 0)
        .ToDictionary(p => p.Part, p => p.Missing);

    /// <returns>How many parts were added to the list.</returns>
    public int NoteMissingParts()
    {
        var missing = PartsToNote;
        foreach (var (part, quantity) in missing)
            _workshop.Notes.AddPart(part, quantity);

        return missing.Values.Sum();
    }

    public int NotedPartsCost => _workshop.Notes.Parts.Sum(p => _workshop.GetOrderCost(p.Key, p.Value));

    public bool CanOrderNotedParts => _workshop.Notes.Parts.Count > 0 && _workshop.Wallet.CanAfford(NotedPartsCost);

    /// <summary>Orders everything on the list. Ordering also crosses the parts off.</summary>
    public void OrderNotedParts()
    {
        if (!CanOrderNotedParts)
            throw new InvalidOperationException("The list is empty, or there isn't enough money for it.");

        foreach (var (part, quantity) in _workshop.Notes.Parts.ToList())
            OrderParts(part, quantity);
    }
}
