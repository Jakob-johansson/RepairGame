using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Days;

/// <summary>Saving in the middle of a day. Everything that is new in <see cref="WorkDay"/> must be added here too.</summary>
public partial class WorkDay
{
    /// <param name="lastTalkedTo">The last customer who said something.</param>
    /// <param name="talkedToToday">People in town the player has talked to.</param>
    public SavedDay Capture(WaitingCustomer? lastTalkedTo = null, IEnumerable<string>? talkedToToday = null)
    {
        var shelf = _workshop.RepairShelf.ToList();
        var phones = _workshop.OwnPhones.ToList();

        return new SavedDay(
            CurrentTime,
            HasOpened,
            ServesCoffee,
            _nextArrivalAt,
            QuickFixJob is { } quickFix ? ToSaved(quickFix, withDevice: true) : null,
            _queue.Select(c => new SavedCustomer(
                ToSaved(c.Job, withDevice: c.HasNewJob),
                c.ArrivedAt,
                c.Patience,
                c.Pickup is { } pickup ? shelf.IndexOf(pickup) : null,
                c.Purchase is { } phone ? phones.IndexOf(phone) : null,
                c.Errand is not null,
                c.HasBooked,
                c.RivalPrice)).ToList(),
            _expectedBuyers.Where(b => phones.Contains(b.Phone)).Select(b => new SavedBuyer(phones.IndexOf(b.Phone), b.Minute)).ToList(),
            _suneOffers?.Select(ToSaved).ToList(),
            _fleaOffers?.Select(ToSaved).ToList(),
            _quiz?.Capture(),
            Report.Capture(),
            DeliveredThisMorning.Select(SaveGameMapper.ToSaved).ToList(),
            lastTalkedTo is not null && _queue.IndexOf(lastTalkedTo) is >= 0 and var index ? index : null,
            talkedToToday?.ToList());
    }

    /// <summary>Continues a saved day. The workshop must come from the same save.</summary>
    public WorkDay(SavedDay save, int dayNumber, Workshop workshop, RepairJobGenerator generator, Random random)
    {
        DayNumber = dayNumber;
        workshop.Today = dayNumber;
        Event = TownDays.On(dayNumber, workshop);
        _workshop = workshop;
        _generator = generator;
        _random = random;

        CurrentTime = save.CurrentTime;
        HasOpened = save.HasOpened;
        ServesCoffee = save.ServesCoffee;
        _nextArrivalAt = save.NextArrivalAt;
        Report = new DayReport(dayNumber, workshop.Reputation, save.Report);
        DeliveredThisMorning = save.Delivered.Select(SaveGameMapper.FromSaved).ToList();

        if (save.QuickFix is { } quickFix)
            QuickFixJob = FromSaved(quickFix);

        _queue.AddRange(save.Queue.Select(FromSaved));
        _expectedBuyers.AddRange(save.ExpectedBuyers.Select(b => (workshop.OwnPhones[b.Phone], b.Minute)));
        _suneOffers = save.SuneOffers?.Select(FromSaved).ToList();
        _fleaOffers = save.FleaOffers?.Select(FromSaved).ToList();
        _quiz = save.Quiz is { } quiz ? PubQuiz.Restore(QuizWeek, quiz) : null;
    }

    private SavedCounterJob ToSaved(RepairJob job, bool withDevice) => new(
        job.CustomerName, job.Complaint, job.Price, job.IsQuickFix, job.IsRescue, job.FirstFault,
        _suggestedTo.Contains(job),
        withDevice ? SaveGameMapper.ToSaved(job.Device) : null);

    private RepairJob FromSaved(SavedCounterJob saved, Devices.Device? device = null)
    {
        var job = RepairJob.Restore(
            saved.CustomerName, saved.Complaint,
            device ?? SaveGameMapper.FromSaved(saved.Device ?? throw new InvalidOperationException("A saved job has no device.")),
            saved.Price, saved.IsRescue, saved.IsQuickFix, saved.FirstFault);

        if (saved.WasAsked)
            _suggestedTo.Add(job);

        return job;
    }

    private WaitingCustomer FromSaved(SavedCustomer saved)
    {
        if (saved.Pickup is { } shelfPlace)
        {
            // The job on the shelf is the same one the customer asks for, so it must not be made twice.
            var pickup = _workshop.RepairShelf[shelfPlace];
            if (saved.Job.WasAsked)
                _suggestedTo.Add(pickup.Job);

            return new WaitingCustomer(pickup.Job, saved.ArrivedAt, saved.Patience, pickup);
        }

        if (saved.Purchase is { } phonePlace)
        {
            var phone = _workshop.OwnPhones[phonePlace];
            return new WaitingCustomer(FromSaved(saved.Job, phone.Device), phone,
                saved.IsErrand ? _workshop.ActiveErrand : null, saved.ArrivedAt, saved.Patience);
        }

        return new WaitingCustomer(FromSaved(saved.Job), saved.ArrivedAt, saved.Patience)
        {
            HasBooked = saved.HasBooked,
            RivalPrice = saved.RivalPrice
        };
    }

    private static SavedOffer ToSaved(PhoneOffer offer) =>
        new(SaveGameMapper.ToSaved(offer.Device), offer.Clue, offer.FriendClue, offer.Price);

    private static PhoneOffer FromSaved(SavedOffer saved) =>
        new(SaveGameMapper.FromSaved(saved.Device), saved.Clue, saved.FriendClue, saved.Price);
}
