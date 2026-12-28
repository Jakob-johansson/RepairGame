using RepairGame.Core.Accessories;
using RepairGame.Core.Devices;
using RepairGame.Core.Bookings;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Days;

public partial class WorkDay
{
    public const int OpeningTime = 9 * 60;
    public const int ClosingTime = 17 * 60;
    public const int BeforeClosingPickupTime = ClosingTime - 30;

    /// <summary>The first pickup of the morning. The next ones come later, see <see cref="GetMorningPickupTime"/>.</summary>
    public const int TomorrowPickupTime = OpeningTime + 60;
    public const int TwoHours = 120;

    private const int MinArrivalGap = 20;
    private const int MaxArrivalGap = 60;
    private const int MinPatience = 60;
    private const int MaxPatience = 120;

    /// <summary>For those who wait all day, and a while after closing like everybody else.</summary>
    private const int AllDayPatience = ClosingTime - OpeningTime + MinPatience;

    // Most phones in the window are sold within a day or two.
    private const double BuyerChance = 0.6;
    private const double BuyerChanceWithStall = 0.8;
    private const int FirstBuyerAt = OpeningTime + 30;
    private const int LastBuyerAt = ClosingTime - 90;

    private readonly Workshop _workshop;
    private readonly RepairJobGenerator _generator;
    private readonly Random _random;
    private readonly List<WaitingCustomer> _queue = new();
    private readonly List<(OwnPhone Phone, int Minute)> _expectedBuyers = new();
    private readonly HashSet<RepairJob> _suggestedTo = new();
    private List<PhoneOffer>? _suneOffers;
    private List<PhoneOffer>? _fleaOffers;
    private int _nextArrivalAt;
    private PubQuiz? _quiz;

    public int DayNumber { get; }
    public int CurrentTime { get; private set; } = OpeningTime;
    public RepairJob? QuickFixJob { get; private set; }
    public IReadOnlyList<WaitingCustomer> Queue => _queue;
    public WaitingCustomer? NextCustomer => _queue.Count > 0 ? _queue[0] : null;
    public IReadOnlyList<PartOrder> DeliveredThisMorning { get; }
    public DayReport Report { get; }

    /// <summary>What is special about today in town, or null.</summary>
    public TownDay? Event { get; }

    /// <summary>The player has talked to whoever came by without anything to repair. There is only one a day.</summary>
    public bool HasHadVisitor { get; set; }

    /// <summary>What Linnea finished at the second bench before the shop opened.</summary>
    public IReadOnlyList<RepairJob> DoneByApprentice { get; } = [];

    /// <summary>False in the morning. Time stands still and nobody comes in until the player opens up.</summary>
    public bool HasOpened { get; private set; }

    /// <summary>There is a thermos on the counter today, so people don't mind waiting.</summary>
    public bool ServesCoffee { get; private set; }

    /// <summary>Nobody new comes in after this, but whoever is already waiting stays until their patience runs out.</summary>
    public bool IsClosed => CurrentTime >= ClosingTime;

    /// <summary>The shop is closed and everybody has left.</summary>
    public bool IsOver => IsClosed && QuickFixJob is null && _queue.Count == 0;

    public IReadOnlyList<RepairJob> BenchJobs =>
        (QuickFixJob is { AppHelp: null } quickFix ? new[] { quickFix } : Array.Empty<RepairJob>())
            .Concat(_workshop.RepairShelf.Select(d => d.Job))
            .Concat(_workshop.ActiveOrder?.Jobs ?? [])
            .Concat(_workshop.TownJobs.Where(j => j.IsOnBench).Select(j => j.Job))
            .Concat(_workshop.ForgottenJob is { } forgotten ? [forgotten] : [])
            .Concat(_workshop.OwnPhones.Where(p => !p.IsInWindow).Select(p => p.Job))
            .ToList();

    public WorkDay(int dayNumber, Workshop workshop, RepairJobGenerator generator, Random random)
    {
        DayNumber = dayNumber;
        _workshop = workshop;
        _generator = generator;
        _random = random;
        workshop.Today = dayNumber;
        Event = TownDays.On(dayNumber, workshop);
        Report = new DayReport(dayNumber, workshop.Reputation);
        DeliveredThisMorning = workshop.DeliverPendingOrders();
        workshop.Accessories.Deliver();
        workshop.Chips.Deliver();
        workshop.DaysOff.RemoveBefore(dayNumber);
        NewModel = workshop.ReleaseNewModel(dayNumber);
        CollectLateOrder();
        CollectLateTownJobs();
        CollectBoughtAds();
        DoneByApprentice = Apprentice.Work(workshop, dayNumber);

        _workshop.Reputation.RecordCustomersSentHome(_workshop.Bookings.RemoveOld(dayNumber));
        if (_workshop.Upgrades.Has(UpgradeType.BookingPage))
            _workshop.Bookings.AddRequests(dayNumber, () => GenerateJob(Booking.PriceMultiplier, isToday: false), random, workshop.DaysOff);
    }

    /// <summary>Opens the shop and lets the first customers in.</summary>
    /// <param name="storyJob">A story customer who comes first, and waits all day if needed.</param>
    public void OpenShop(RepairJob? storyJob = null)
    {
        if (HasOpened)
            throw new InvalidOperationException("The shop has already opened today.");

        if (IsDayOff)
            throw new InvalidOperationException("It's a day off. Cancel it first.");

        HasOpened = true;
        ServesCoffee = _workshop.HasCoffee;
        _workshop.HasCoffee = false;

        if (storyJob is not null)
            _queue.Add(new WaitingCustomer(storyJob, CurrentTime, AllDayPatience));

        SpawnDuePickups();
        SpawnDueBookings();
        SpawnErrandCustomer();
        PlanBuyers();

        // A story customer gets the shop to themselves for a while.
        if (storyJob is null)
            SpawnCustomer();
        else
            ScheduleNextArrival();
    }

    public void Advance(int minutes)
    {
        if (minutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(minutes), "Minutes must be positive.");

        for (var i = 0; i < minutes; i++)
            AdvanceOneMinute();
    }

    // --- Counter: new customers ---

    public bool CanAcceptQuickFix =>
        QuickFixJob is null && NextCustomer is { HasNewJob: true } customer && customer.Job.IsQuickFix;

    public void AcceptQuickFix()
    {
        if (!CanAcceptQuickFix)
            throw new InvalidOperationException("The next customer has no quick fix, or the counter is busy.");

        QuickFixJob = Dequeue().Job;
    }

    public bool IsPromiseAvailable(PickupPromise promise) => promise switch
    {
        PickupPromise.InTwoHours => CurrentTime + TwoHours <= BeforeClosingPickupTime,
        PickupPromise.BeforeClosing => CurrentTime < BeforeClosingPickupTime,
        PickupPromise.Tomorrow => true,
        _ => false
    };

    public (int Day, int Minute) GetPickupTime(PickupPromise promise) => promise switch
    {
        PickupPromise.InTwoHours => (DayNumber, CurrentTime + TwoHours),
        PickupPromise.BeforeClosing => (DayNumber, BeforeClosingPickupTime),
        _ => GetNextMorningPickup()
    };

    private bool CanTakeInRepair =>
        NextCustomer is { HasNewJob: true, RivalPrice: null } customer && !customer.Job.IsQuickFix;

    public bool CanAcceptDropOff(PickupPromise promise) => CanTakeInRepair && IsPromiseAvailable(promise);

    public DroppedOffJob AcceptDropOff(PickupPromise promise)
    {
        if (!CanAcceptDropOff(promise))
            throw new InvalidOperationException("Cannot accept that drop-off.");

        var job = Dequeue().Job;
        var (day, minute) = GetPickupTime(promise);
        Report.RecordDroppedOff();

        return _workshop.DropOff(job, day, minute);
    }

    public bool CanTurnAwayNextCustomer => NextCustomer is { HasNewJob: true };

    public void TurnAwayNextCustomer()
    {
        if (!CanTurnAwayNextCustomer)
            throw new InvalidOperationException("There is no new customer to turn away.");

        _workshop.Customers.Record(Dequeue().Job, VisitEnd.TurnedAway, DayNumber);
        Report.RecordTurnedAway();
        _workshop.Reputation.RecordTurnedAway();
    }

    // --- Counter: customers who have been to FixItFast ---

    /// <summary>The next customer wants to talk about the price before leaving anything.</summary>
    public bool IsHaggling => NextCustomer is { HasNewJob: true, RivalPrice: not null };

    /// <summary>Does the repair for what it costs at FixItFast.</summary>
    public void MatchRivalPrice()
    {
        if (!IsHaggling)
            throw new InvalidOperationException("The next customer isn't comparing prices.");

        var customer = NextCustomer!;
        customer.Job.LowerPrice(customer.RivalPrice!.Value);
        customer.RivalPrice = null;
    }

    /// <summary>Explains why a proper repair costs more. A shop with a good reputation is easier to believe.</summary>
    /// <returns>True if the customer stays and pays the full price. Otherwise they go to FixItFast.</returns>
    public bool ConvinceCustomer()
    {
        if (!IsHaggling)
            throw new InvalidOperationException("The next customer isn't comparing prices.");

        if (_random.NextDouble() < FixItFast.ConvinceChance(_workshop.Reputation))
        {
            NextCustomer!.RivalPrice = null;
            return true;
        }

        Dequeue();
        Report.RecordLostToRival();
        return false;
    }

    // --- Counter: quick fix in progress ---

    public bool CanCompleteQuickFix => QuickFixJob?.IsDone == true;

    public void CompleteQuickFix()
    {
        var job = QuickFixJob ?? throw new InvalidOperationException("No quick fix in progress.");

        _workshop.CompleteJob(job);
        Report.RecordCompleted(job.Price, job.IsCleanJob);
        _workshop.Customers.Record(job, job.AppHelp is null ? VisitEnd.Repaired : VisitEnd.Helped, DayNumber);
        RecordCounterCustomer(job.AppHelp);
        QuickFixJob = null;
    }

    /// <summary>There is nothing to give up on when it's already fixed.</summary>
    public bool CanCancelQuickFix => QuickFixJob is { IsDone: false };

    public void CancelQuickFix()
    {
        if (!CanCancelQuickFix)
            throw new InvalidOperationException("No quick fix in progress, or it's already fixed.");

        if (AppHelp is { Damage: > 0 } help)
            _workshop.Reputation.RecordLostThings(help.Damage);

        QuickFixJob = null;
        Report.RecordTurnedAway();
        _workshop.Reputation.RecordTurnedAway();
    }

    // --- Counter: pickups ---

    public bool CanHandBackPickup => NextCustomer?.Pickup is { } pickup && pickup.Job.Device.IsWorking;

    public bool CanExplainNotReady => NextCustomer?.Pickup is { } pickup && !pickup.Job.Device.IsWorking;

    /// <summary>What the next customer said that turned out to be something else, or null.</summary>
    public WhiteLie? LieToTalkAbout => CanHandBackPickup && NextCustomer!.Job is { IsLieFound: true } job ? job.Lie : null;

    /// <returns>What the customer says about it, or null when there was nothing to talk about.</returns>
    public TruthAnswer? HandBackPickup(TruthTalk talk = TruthTalk.SayNothing)
    {
        var answer = LieToTalkAbout is null ? null : WhiteLies.Answer(NextCustomer!.Job, talk);
        if (!CanHandBackPickup)
            throw new InvalidOperationException("There is no finished device to hand back.");

        var pickup = Dequeue().Pickup!;
        _workshop.CompletePickup(pickup);
        _workshop.Relationships.RecordPickup(pickup.Job.CustomerName, DayNumber);
        var extra = pickup.Job.Tip + (answer?.Extra ?? 0);
        if (extra > 0)
            _workshop.Wallet.Earn(extra);
        Report.RecordCompleted(pickup.Job.Price + extra, pickup.Job.IsCleanJob);
        _workshop.Customers.Record(pickup.Job, pickup.Job.IsCleanJob ? VisitEnd.CleanJob : VisitEnd.Repaired, DayNumber);
        _workshop.Reputation.RecordHappyCustomer();
        if (pickup.Job.HasUsedParts)
            _workshop.Reputation.RecordUsedPart();
        if (pickup.Job.IsRescue)
            _workshop.Reputation.RecordRescue();
        if (CustomerStories.Find(pickup.Job.StoryId) is { } visit)
        {
            _workshop.FinishVisit(visit);
            _workshop.LastStoryDay = DayNumber;
        }

        if (answer is not null)
            RememberTruth(pickup.Job.CustomerName, talk);
        return answer;
    }

    private void RememberTruth(string name, TruthTalk talk)
    {
        var isProud = WhiteLies.IsProud(name);
        if (talk == TruthTalk.TellThem && !isProud)
        {
            _workshop.Reputation.RecordGoodDeed(WhiteLies.RelievedBonus);
            _workshop.Customers.RecordHonesty(name);
        }
        else if (talk == TruthTalk.SayNothing && isProud)
            _workshop.Reputation.RecordGoodDeed(WhiteLies.DiscreetBonus);
        else if (talk == TruthTalk.ChargeExtra && isProud)
            _workshop.Reputation.RecordOffended();
    }

    public void ExplainNotReady()
    {
        if (!CanExplainNotReady)
            throw new InvalidOperationException("There is no unfinished pickup to explain.");

        var pickup = Dequeue().Pickup!;
        Report.RecordMissedPickup();
        _workshop.Customers.Record(pickup.Job, VisitEnd.NotReady, DayNumber);

        if (pickup.MissedPickups == 0)
        {
            pickup.RecordMissedPickup();
            var (day, minute) = GetNextMorningPickup();
            pickup.Reschedule(day, minute);
            _workshop.Reputation.RecordMissedPickup();
        }
        else
        {
            _workshop.CancelDropOff(pickup);
            _workshop.Reputation.RecordAngryCustomer();
        }
    }

    // --- Counter: phones from the window ---

    public bool CanSellPhone => NextCustomer is { IsBuying: true };

    public void SellPhone()
    {
        if (!CanSellPhone)
            throw new InvalidOperationException("The next customer isn't buying anything.");

        var customer = Dequeue();
        _workshop.SellPhone(customer.Purchase!, customer.Job.Price);
        Report.RecordPhoneSold(customer.Job.Price);

        if (customer.Errand is not null)
            _workshop.CompleteErrand();

        _workshop.Reputation.RecordHappyCustomer();
    }

    // --- Counter: accessories ---

    /// <summary>The customer who is about to pay and hasn't been offered anything yet, or null.</summary>
    public RepairJob? AccessoryCustomer
    {
        get
        {
            var paying = CanCompleteQuickFix ? QuickFixJob
                : CanHandBackPickup || CanSellPhone ? NextCustomer!.Job
                : null;

            return paying is not null && !_suggestedTo.Contains(paying) ? paying : null;
        }
    }

    /// <summary>What the customer says while they look for their wallet, or null.</summary>
    public string? AccessoryHint =>
        AccessoryCustomer is { } job ? Upsell.HintFor(job, IsBuyingPhone(job)) : null;

    public bool CanSuggest(Accessory accessory) =>
        AccessoryCustomer is { } job && AccessoryCatalog.Fits(accessory, job.Device.Model) && _workshop.Accessories.Has(accessory);

    /// <summary>Suggests something from the hooks. Every customer is only asked once.</summary>
    /// <returns>True if they bought it.</returns>
    public bool Suggest(Accessory accessory)
    {
        if (!CanSuggest(accessory))
            throw new InvalidOperationException("Nobody to suggest that to, or none left.");

        var job = AccessoryCustomer!;
        _suggestedTo.Add(job);

        if (_random.NextDouble() >= Upsell.ChanceFor(accessory, Upsell.BestFor(job, IsBuyingPhone(job))))
            return false;

        Report.RecordAccessorySold(_workshop.SellAccessory(accessory));
        return true;
    }

    private bool IsBuyingPhone(RepairJob job) => NextCustomer is { IsBuying: true } next && next.Job == job;

    public void OrderAccessories(Accessory accessory, int quantity) =>
        Report.RecordAccessoriesOrdered(_workshop.OrderAccessories(accessory, quantity));

    // --- Used phones and parts in town ---

    /// <summary>The phones under Sune's counter tonight. Empty when he isn't in.</summary>
    public IReadOnlyList<PhoneOffer> SuneOffers =>
        SuneShop.IsOpen(this)
            ? _suneOffers ??= new PhoneOfferGenerator(_random).GenerateEvening(DeviceCatalog.All.Where(m => m.Category == DeviceCategory.Phone && _workshop.Knows(m)).ToList())
            : [];

    /// <summary>What's on the tables today. Empty when it isn't Saturday.</summary>
    public IReadOnlyList<PhoneOffer> FleaMarketOffers =>
        FleaMarket.IsOpen(this)
            ? _fleaOffers ??= new PhoneOfferGenerator(_random).GenerateFleaMarket(RepairServices.OfferedModels(_workshop))
            : [];

    // --- Quiz night at the bar ---

    /// <summary>Tonight's quiz, or null when there isn't one. It can only be played once.</summary>
    public PubQuiz? Quiz => Bar.IsQuizNight(this) ? _quiz ??= new PubQuiz(QuizWeek) : null;

    private int QuizWeek => DayNumber / 7;

    /// <summary>Answers the current question. The prize is paid after the last one.</summary>
    public bool AnswerQuiz(int index)
    {
        if (Quiz is not { } quiz)
            throw new InvalidOperationException("There is no quiz tonight.");

        var isRight = quiz.Answer(index);
        if (quiz is { IsOver: true, Prize: > 0 })
            _workshop.Wallet.Earn(quiz.Prize);

        return isRight;
    }

    // --- Buying phones ---

    public bool CanBuyPhone(PhoneOffer offer) =>
        (SuneOffers.Contains(offer) || FleaMarketOffers.Contains(offer)) && _workshop.Wallet.CanAfford(offer.Price);

    public OwnPhone BuyPhone(PhoneOffer offer)
    {
        if (!CanBuyPhone(offer))
            throw new InvalidOperationException("That phone can't be bought.");

        _suneOffers?.Remove(offer);
        _fleaOffers?.Remove(offer);
        Report.RecordPhoneBought(offer.Price);

        var phone = _workshop.BuyPhone(offer);
        if (PhoneMemories.CanHave(phone.Device.Model) && _random.NextDouble() < PhoneMemories.Chance)
            phone.MemoryId = PhoneMemories.Next(_workshop)?.Id;
        return phone;
    }

    public bool CanSellBack(OwnPhone phone) =>
        SuneShop.IsOpen(this) && !phone.IsInWindow && _workshop.OwnPhones.Contains(phone);

    public void SellBack(OwnPhone phone)
    {
        if (!CanSellBack(phone))
            throw new InvalidOperationException("Sune can't take that phone back.");

        _workshop.SellPhone(phone, phone.SellBackPrice);
        Report.RecordPhoneReturned(phone.SellBackPrice);
    }

    public bool CanBuyFromDealer(PartKey part) =>
        PartsDealer.IsOpen(this) && _workshop.Wallet.CanAfford(_workshop.GetDealerPrice(part));

    /// <summary>Buys one part that goes straight onto the shelf.</summary>
    public void BuyFromDealer(PartKey part)
    {
        if (!CanBuyFromDealer(part))
            throw new InvalidOperationException("That part can't be bought right now.");

        Report.RecordPartsOrdered(_workshop.GetDealerPrice(part));
        _workshop.BuyFromDealer(part);
        _workshop.Notes.RemovePart(part);
    }

    private List<PartKey>? _usedParts;

    /// <summary>What Nilla has picked out of dead devices today, one of each. No motherboards: those she keeps.</summary>
    public IReadOnlyList<PartKey> UsedParts =>
        PartsDealer.IsOpen(this)
            ? _usedParts ??= RepairServices.OfferedModels(_workshop)
                .SelectMany(m => m.Components.Where(c => c != ComponentType.Motherboard).Select(c => PartKey.For(m, c)))
                .Where(_ => _random.NextDouble() < PartsDealer.UsedChance).ToList()
            : [];

    public bool CanBuyUsed(PartKey part) => UsedParts.Contains(part) && _workshop.Wallet.CanAfford(_workshop.GetUsedPrice(part));

    public void BuyUsed(PartKey part)
    {
        if (!CanBuyUsed(part))
            throw new InvalidOperationException("That part can't be bought right now.");

        Report.RecordPartsOrdered(_workshop.GetUsedPrice(part));
        _workshop.BuyUsedFromDealer(part);
        _usedParts!.Remove(part);
    }

    public bool CanSellScrap => PartsDealer.IsOpen(this) && _workshop.ScrapParts > 0;

    /// <summary>Nilla buys everything in the box of old parts.</summary>
    /// <returns>What she paid.</returns>
    public int SellScrap()
    {
        if (!CanSellScrap)
            throw new InvalidOperationException("There is nothing to sell, or nobody to sell it to.");

        var price = _workshop.SellScrap();
        Report.RecordScrapSold(price);
        return price;
    }

    // --- Bench and parts ---

    public HandsOnRepair OpenBench(RepairJob job)
    {
        if (!BenchJobs.Contains(job))
            throw new InvalidOperationException("That device is not in the shop.");

        return new HandsOnRepair(job, _workshop, _random);
    }

    /// <summary>The motherboard has to be out of the device, and the shop needs the soldering station.</summary>
    public BoardRepair OpenBoard(RepairJob job)
    {
        if (!BenchJobs.Contains(job))
            throw new InvalidOperationException("That device is not in the shop.");

        return new BoardRepair(job, _workshop);
    }

    /// <summary>A board that was swapped out earlier.</summary>
    public BoardRepair OpenBoard(OldBoard board)
    {
        if (!_workshop.OldBoards.Contains(board))
            throw new InvalidOperationException("That board is not in the shop.");

        return new BoardRepair(board, _workshop);
    }

    public PartOrder OrderParts(PartKey part, int quantity)
    {
        var order = _workshop.OrderParts(part, quantity);
        Report.RecordPartsOrdered(order.Cost);
        _workshop.Notes.RemovePart(part, quantity);
        return order;
    }

    /// <summary>Takes parts out of tomorrow's delivery. Possible until the day is over, because then they are on the van.</summary>
    /// <returns>The money that came back.</returns>
    public int CancelOrderedParts(PartKey part, int quantity)
    {
        var refund = 0;
        for (var i = 0; i < quantity; i++)
            refund += _workshop.CancelOrderedPart(part);

        Report.RecordPartsOrdered(-refund);
        return refund;
    }

    public void OrderChips(BoardChip chip, int quantity) =>
        Report.RecordPartsOrdered(_workshop.OrderChips(chip, quantity));

    /// <returns>The money that came back.</returns>
    public int CancelOrderedChips(BoardChip chip, int quantity)
    {
        var refund = 0;
        for (var i = 0; i < quantity; i++)
            refund += _workshop.CancelOrderedChip(chip);

        Report.RecordPartsOrdered(-refund);
        return refund;
    }

    /// <returns>The money that came back.</returns>
    public int CancelOrderedAccessories(Accessory accessory, int quantity)
    {
        var refund = 0;
        for (var i = 0; i < quantity; i++)
            refund += _workshop.CancelOrderedAccessory(accessory);

        Report.RecordAccessoriesOrdered(-refund);
        return refund;
    }

    // --- Time ---

    private void AdvanceOneMinute()
    {
        if (!HasOpened || IsOver)
            return;

        CurrentTime++;
        RemoveImpatientCustomers();
        if (IsClosed)
            return;

        LookForLateAd();
        SpawnDuePickups();
        SpawnDueBookings();
        SpawnDueBuyers();

        if (CurrentTime >= _nextArrivalAt)
            SpawnCustomer();
    }

    // Not before the player has had a few days to learn one repair at a time.
    private const int TwoFaultsFromDay = 5;
    private const double TwoFaultsChance = 0.15;

    private void SpawnCustomer()
    {
        var job = GenerateRescue() ?? GenerateJob();
        var patience = RollPatience();
        if (_workshop.Customers.IsRegular(job.CustomerName))
            patience = (int)Math.Round(patience * CustomerBook.RegularPatience);

        var customer = new WaitingCustomer(job, CurrentTime, patience) { Greeting = _workshop.Customers.Greet(job, DayNumber) };
        if (WantsToHaggle(customer.Job))
            customer.RivalPrice = FixItFast.PriceFor(customer.Job.Price);

        _queue.Add(customer);
        ScheduleNextArrival();
    }

    private RepairJob? GenerateRescue() =>
        FixItFast.IsOpen(DayNumber) && _random.NextDouble() < FixItFast.RescueChance
            ? _generator.GenerateRescue(_workshop.PriceMultiplier * FixItFast.RescueBonus,
                RepairServices.Offered(DayNumber, _workshop), RepairServices.OfferedModels(_workshop), BusyCustomers())
            : null;

    // Nobody haggles about a quick fix, or goes back to the ones who broke it. Regulars don't even ask.
    private bool WantsToHaggle(RepairJob job) =>
        FixItFast.IsOpen(DayNumber) && !job.IsQuickFix && !job.IsRescue
        && !_workshop.Customers.IsRegular(job.CustomerName)
        && _random.NextDouble() < (FixItFast.HasSale(DayNumber) ? FixItFast.HaggleChanceOnSale : FixItFast.HaggleChance);

    /// <param name="isToday">False for bookings, which have nothing to do with what happens in town today.</param>
    private RepairJob GenerateJob(double priceMultiplier = 1, bool isToday = true)
    {
        var offered = RepairServices.Offered(DayNumber, _workshop);
        var models = RepairServices.OfferedModels(_workshop);
        var town = isToday ? Event : null;
        if (town is { HasFocus: true } && _random.NextDouble() < TownDays.FocusChance
            && (town.Part is not { } part || offered.Contains(part)) && models.Where(town.Fits).ToList() is { Count: > 0 } fitting)
        {
            models = fitting;
            offered = town.Part is { } broken ? [broken] : offered;
        }

        var job = _generator.Generate(_workshop.PriceMultiplier * priceMultiplier * (town?.Pay ?? 1), offered, models,
            DayNumber >= TwoFaultsFromDay ? TwoFaultsChance : 0, BusyCustomers(), canBeVague: isToday,
            canNeedAppHelp: isToday && DayNumber >= AppHelpFromDay, dayNumber: DayNumber, appHelpChance: town?.AppHelp);
        return isToday ? HideSomething(job) : job;
    }

    /// <summary>Some people have a story ready. Not those who have told the truth here before.</summary>
    private RepairJob HideSomething(RepairJob job) =>
        DayNumber >= WhiteLies.FromDay && _generator.WhiteLieChance > 0 && !_workshop.Customers.IsHonest(job.CustomerName)
            && _random.NextDouble() < _generator.WhiteLieChance ? WhiteLies.Hide(job, _random) ?? job : job;

    /// <summary>Everybody who is in the shop, has left something there or has booked a time.</summary>
    private HashSet<string> BusyCustomers()
    {
        var names = _queue.Select(c => c.Job.CustomerName)
            .Concat(_workshop.RepairShelf.Select(d => d.Job.CustomerName))
            .Concat(_workshop.Bookings.All.Select(b => b.Job.CustomerName))
            .Concat(BusyInTown())
            .ToHashSet();
        if (QuickFixJob is { } quickFix)
            names.Add(quickFix.CustomerName);
        if (CustomerStories.ComingSoon(_workshop, DayNumber) is { } person)
            names.Add(person);
        return names;
    }

    private void SpawnDueBookings()
    {
        foreach (var booking in _workshop.Bookings.TakeDue(DayNumber, CurrentTime))
            _queue.Add(new WaitingCustomer(booking.Job, CurrentTime, RollPatience()) { HasBooked = true });
    }

    private void ScheduleNextArrival()
    {
        var gap = _random.Next(MinArrivalGap, MaxArrivalGap + 1) * _workshop.ArrivalGapMultiplier
            * (Weather.IsRainy(DayNumber) ? Weather.ArrivalGapMultiplier : 1)
            * Seasons.ArrivalGapMultiplier(DayNumber)
            * FixItFast.ArrivalGapMultiplier(DayNumber, _workshop)
            * (Event?.Gap ?? 1);
        _nextArrivalAt = CurrentTime + (int)Math.Round(gap);
    }

    private void SpawnDuePickups()
    {
        foreach (var pickup in _workshop.RepairShelf)
        {
            if (!pickup.IsDue(DayNumber, CurrentTime) || _queue.Any(c => c.Pickup == pickup))
                continue;

            _queue.Add(new WaitingCustomer(pickup.Job, CurrentTime, RollPatience(), pickup));
        }
    }

    // Whoever wrote the note comes by as soon as the right phone is ready, and waits all day if needed.
    private void SpawnErrandCustomer()
    {
        if (_workshop.ActiveErrand is not { } errand || _workshop.OwnPhones.FirstOrDefault(errand.Fits) is not { } phone)
            return;

        _queue.Add(new WaitingCustomer(errand, phone, CurrentTime, AllDayPatience));
    }

    // Decided in the morning, so a phone put in the window today is seen by customers tomorrow.
    private void PlanBuyers()
    {
        var chance = _workshop.Upgrades.Has(UpgradeType.MarketStall) ? BuyerChanceWithStall : BuyerChance;

        foreach (var phone in _workshop.OwnPhones.Where(p => p.IsInWindow && _queue.All(c => c.Purchase != p)))
            if (_random.NextDouble() < phone.Asking.BuyerChance(chance))
                _expectedBuyers.Add((phone, _random.Next(FirstBuyerAt, LastBuyerAt + 1)));
    }

    private void SpawnDueBuyers()
    {
        foreach (var buyer in _expectedBuyers.Where(b => CurrentTime >= b.Minute).ToList())
        {
            _expectedBuyers.Remove(buyer);
            _queue.Add(new WaitingCustomer(_generator.PickCustomerName(BusyCustomers()), buyer.Phone, CurrentTime, RollPatience()));
        }
    }

    private int RollPatience()
    {
        var basePatience = _random.Next(MinPatience, MaxPatience + 1);
        return (int)Math.Round(basePatience * _workshop.Upgrades.PatienceMultiplier
            * (ServesCoffee ? Cafe.PatienceMultiplier : 1)
            * (Weather.IsRainy(DayNumber) ? Weather.PatienceMultiplier : 1)
            * (Event?.Patience ?? 1));
    }

    private void RemoveImpatientCustomers()
    {
        var leaving = _queue.Where(c => c.HasGivenUp(CurrentTime)).ToList();
        SendAway(leaving);
        foreach (var customer in leaving.Where(c => c.HasNewJob))
            _workshop.Customers.Record(customer.Job, VisitEnd.GaveUp, DayNumber);
        _workshop.Reputation.RecordCustomersGaveUp(leaving.Count);
    }

    private void SendAway(List<WaitingCustomer> leaving)
    {
        foreach (var customer in leaving)
        {
            _queue.Remove(customer);
            var (day, minute) = GetNextMorningPickup();
            customer.Pickup?.Reschedule(day, minute);
        }

        Report.RecordLost(leaving.Count);
    }

    private WaitingCustomer Dequeue()
    {
        var customer = _queue[0];
        _queue.RemoveAt(0);
        return customer;
    }
}
