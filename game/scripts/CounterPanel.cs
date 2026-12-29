using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Days;
using RepairGame.Core.Jobs;
using RepairGame.Core.Town;

public partial class CounterPanel : PanelContainer
{
    public event Action<WaitingCustomer, bool, string>? CustomerServed;
    public event Action<bool, string>? QuickFixFinished;
    public event Action? OpenShopPressed;
    public event Action? PhoneHelpPressed;

    private WorkDay? _day;

    private VBoxContainer _content = null!;
    private VBoxContainer _quickFixSection = null!;
    private CustomerCard _quickFixCard = null!;
    private Label _quickFixLabel = null!;
    private Button _quickFixHandBackButton = null!;
    private Button _giveUpButton = null!;
    private Button _lookAtPhoneButton = null!;
    private ColorRect _quickFixDivider = null!;

    private VBoxContainer _accessorySection = null!;
    private Label _accessoryLabel = null!;
    private readonly Dictionary<Accessory, Button> _accessoryButtons = new();

    private CustomerCard _nextCard = null!;
    private Label _greetingLabel = null!;
    private Label _quoteLabel = null!;
    private HBoxContainer _payRow = null!;
    private Label _payLabel = null!;
    private Label _priceLabel = null!;
    private Label _nextLabel = null!;
    private StockStrip _stock = null!;
    private Button _openShopButton = null!;
    private Button _handBackButton = null!;
    private Button _tellButton = null!;
    private Button _chargeButton = null!;
    private Button _notReadyButton = null!;
    private Button _fixNowButton = null!;
    private Button _twoHoursButton = null!;
    private Button _beforeClosingButton = null!;
    private Button _laterButton = null!;
    private Button _earlierDayButton = null!;
    private Button _laterDayButton = null!;
    private Button _dayOffButton = null!;
    private int _laterIndex;
    private WaitingCustomer? _shownCustomer;
    private Button _turnAwayButton = null!;
    private Button _sellButton = null!;
    private Button _matchButton = null!;
    private Button _convinceButton = null!;
    private readonly List<HBoxContainer> _rows = new();

    private const float Top = 70f;
    private const float Bottom = 640f;

    // Two customers with a lot to say only fit if everything is a little closer together.
    private const int Gap = 10;
    private const int QuickFixGap = 8;
    private const int CrowdedGap = 5;

    public override void _Ready()
    {
        var content = _content = UiFactory.CreatePanelContent(this, "COUNTER");

        _quickFixSection = UiFactory.CreateColumn(QuickFixGap);
        content.AddChild(_quickFixSection);

        _quickFixCard = new CustomerCard();
        _quickFixSection.AddChild(_quickFixCard);
        _quickFixLabel = CreateWrappedLabel();
        _quickFixSection.AddChild(_quickFixLabel);

        var quickFixRow = CreateRow(_quickFixSection);
        _lookAtPhoneButton = AddButton(quickFixRow, "Take a look", () => PhoneHelpPressed?.Invoke());
        _quickFixHandBackButton = AddButton(quickFixRow, "", OnQuickFixHandBack);
        _giveUpButton = MakeDanger(AddButton(quickFixRow, "Give up on it", OnQuickFixCancel), "no");
        _lookAtPhoneButton.Icon = UiIcons.Get("phone");
        _quickFixHandBackButton.Icon = UiIcons.Get("coin");
        _quickFixDivider = UiFactory.CreateDivider();
        _quickFixSection.AddChild(_quickFixDivider);

        _nextCard = new CustomerCard();
        content.AddChild(_nextCard);
        _greetingLabel = CreateWrappedLabel();
        content.AddChild(_greetingLabel);
        _quoteLabel = CreateWrappedLabel();
        _quoteLabel.AddThemeColorOverride("font_color", new Color("#f6dcae"));
        content.AddChild(_quoteLabel);

        var words = UiFactory.CreateColumn(0);
        content.AddChild(words);
        _payRow = UiFactory.CreateRow(8);
        words.AddChild(_payRow);
        _payLabel = UiFactory.CreateLabel();
        _payRow.AddChild(_payLabel);
        _priceLabel = Skins.CreateText("", Skins.Gold);
        _payRow.AddChild(_priceLabel);
        _nextLabel = CreateWrappedLabel();
        words.AddChild(_nextLabel);
        _stock = new StockStrip();
        content.AddChild(_stock);

        var morningRow = CreateRow(content);
        _openShopButton = AddButton(morningRow, "", () => OpenShopPressed?.Invoke());
        _dayOffButton = AddButton(morningRow, "", OnDayOff);

        var pickupRow = CreateRow(content);
        _handBackButton = AddButton(pickupRow, "", () => OnHandBackPickup(TruthTalk.SayNothing));
        _tellButton = AddButton(pickupRow, "", () => OnHandBackPickup(TruthTalk.TellThem));
        _chargeButton = AddButton(pickupRow, "", () => OnHandBackPickup(TruthTalk.ChargeExtra));
        _notReadyButton = AddButton(pickupRow, "Sorry, it's not ready yet", OnExplainNotReady);

        var newJobRow = CreateRow(content);
        _fixNowButton = AddButton(newJobRow, "Fix it now", OnFixNow);
        _twoHoursButton = AddButton(newJobRow, "", () => OnDropOff(PickupPromise.InTwoHours));
        _beforeClosingButton = AddButton(newJobRow, "", () => OnDropOff(PickupPromise.BeforeClosing));

        // The arrows choose a day later in the week.
        var laterRow = CreateRow(content);
        _earlierDayButton = AddButton(laterRow, "", () => _laterIndex--);
        _laterButton = AddButton(laterRow, "", OnDropOffLater);
        _laterButton.CustomMinimumSize = new Vector2(250, 0);
        _laterDayButton = AddButton(laterRow, "", () => _laterIndex++);
        foreach (var (arrow, icon) in new[] { (_earlierDayButton, "left"), (_laterDayButton, "right") })
        {
            arrow.Icon = UiIcons.Get(icon);
            arrow.SizeFlagsHorizontal = SizeFlags.Fill;
        }

        var haggleRow = CreateRow(content);
        _matchButton = AddButton(haggleRow, "", OnMatchPrice);
        _convinceButton = AddButton(haggleRow, "", OnConvince);

        _sellButton = AddButton(CreateRow(content), "", OnSellPhone);

        BuildAccessorySection(content);

        var turnAwayRow = CreateRow(content);
        _turnAwayButton = MakeDanger(AddButton(turnAwayRow, "Turn away", OnTurnAway), "no");

        foreach (var (button, icon) in new[]
                 {
                     (_openShopButton, "door"), (_handBackButton, "coin"), (_sellButton, "coin"), (_fixNowButton, "wrench"),
                     (_twoHoursButton, "clock"), (_matchButton, "coin")
                 })
            button.Icon = UiIcons.Get(icon);

        Visible = false;
    }

    public override void _Process(double delta)
    {
        if (!Visible || _day is null)
            return;

        Refresh();

        // Follows its content, and moves up when there is more than fits below the top bar.
        Size = GetCombinedMinimumSize();
        Position = new Vector2(Position.X, Mathf.Clamp(Bottom - Size.Y, 0, Top));
    }

    public void Open(WorkDay day)
    {
        _day = day;
        Visible = true;
        Refresh();
    }

    // --- Building ---

    // Only shown while somebody is about to pay.
    private void BuildAccessorySection(Container content)
    {
        _accessorySection = UiFactory.CreateColumn(8);
        content.AddChild(_accessorySection);

        _accessorySection.AddChild(UiFactory.CreateDivider());
        _accessorySection.AddChild(UiFactory.CreateSign("ANYTHING ELSE?"));
        _accessoryLabel = CreateWrappedLabel();
        _accessorySection.AddChild(_accessoryLabel);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        _accessorySection.AddChild(grid);

        foreach (var accessory in AccessoryCatalog.OnTheShelf)
        {
            var button = new Button { FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            button.Pressed += () => OnSuggest(accessory);
            grid.AddChild(button);
            _accessoryButtons[accessory.Type] = button;
        }
    }

    private static Label CreateWrappedLabel()
    {
        var label = UiFactory.CreateLabel();
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(420, 0);
        return label;
    }

    private HBoxContainer CreateRow(Container parent)
    {
        var row = UiFactory.CreateRow(8);
        parent.AddChild(row);
        _rows.Add(row);
        return row;
    }

    private static Button AddButton(HBoxContainer row, string text, Action onPressed)
    {
        // The buttons in a row share its whole width.
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        button.Pressed += onPressed;
        row.AddChild(button);
        return button;
    }

    private static Button MakeDanger(Button button, string icon)
    {
        button.ThemeTypeVariation = UiFactory.DangerButton;
        button.Icon = UiIcons.Get(icon);
        return button;
    }

    // --- Refreshing ---

    private void Refresh()
    {
        var day = _day!;
        RefreshQuickFix(day);
        RefreshNextCustomer(day);
        SetGaps(isCrowded: _nextCard.Visible && _quickFixSection.Visible);

        // The panel covers the shelf, so what's in stock for this model is shown here. A quick fix needs no parts.
        _stock.Show(_nextCard.Visible && day.NextCustomer is { HasNewJob: true, Job.IsQuickFix: false } customer ? customer.Job.Device.Model : null, columns: day.QuickFixJob is null ? 2 : 3);
        foreach (var row in _rows) // an empty row still takes up space
            row.Visible = row.GetChildren().OfType<Button>().Any(button => button.Visible);
        RefreshAccessories(day);
    }

    private void SetGaps(bool isCrowded)
    {
        var gap = isCrowded ? CrowdedGap : Gap;
        if (_content.GetThemeConstant("separation") == gap)
            return;

        _content.AddThemeConstantOverride("separation", gap);
        _quickFixSection.AddThemeConstantOverride("separation", isCrowded ? CrowdedGap : QuickFixGap);
    }

    private void RefreshQuickFix(WorkDay day)
    {
        var job = day.QuickFixJob;
        _quickFixSection.Visible = job is not null;

        if (job is null)
            return;

        // Two customers at once: both get a small picture, so everything still fits on the screen.
        _quickFixCard.Show(job.CustomerName, job.Device.Model, "AT THE COUNTER", isSmall: day.AccessoryCustomer != job);
        _quickFixDivider.Visible = day.AccessoryCustomer != job;

        var needsHelp = job.AppHelp is not null && !job.IsDone;
        _lookAtPhoneButton.Visible = needsHelp;
        _quickFixHandBackButton.Visible = !needsHelp;
        _giveUpButton.Visible = day.CanCancelQuickFix;

        _quickFixLabel.Text = needsHelp
            ? $"Needs help: \"{job.Complaint}\""
            : job.IsDone ? "It's fixed. They're waiting right here."
            : "They're waiting. Fix it at the bench.";

        _quickFixHandBackButton.Text = $"Hand back (+{job.Price} kr)";
        _quickFixHandBackButton.Disabled = !day.CanCompleteQuickFix;
    }

    private void RefreshAccessories(WorkDay day)
    {
        var customer = day.AccessoryCustomer;
        _accessorySection.Visible = customer is not null;

        if (customer is null)
            return;

        _accessoryLabel.Text = $"{customer.CustomerName}: \"{day.AccessoryHint}\"\nSuggest one thing before they pay:";

        foreach (var (type, button) in _accessoryButtons)
        {
            var info = AccessoryCatalog.Get(type);
            button.Visible = AccessoryCatalog.Fits(type, customer.Device.Model);
            button.Text = $"{info.Name} {info.Price} kr ({GameSession.Instance.Workshop.Accessories.GetCount(type)} left)";
            button.Disabled = !day.CanSuggest(type);
        }
    }

    private void RefreshNextCustomer(WorkDay day)
    {
        // Whoever is paying at the counter comes first. It also keeps the panel from growing taller than the screen.
        var isPaying = day.QuickFixJob is { } quickFix && day.AccessoryCustomer == quickFix;
        var next = isPaying ? null : day.NextCustomer;
        ShowButtonsFor(next, day);
        _nextLabel.Visible = !isPaying;
        _nextCard.Visible = _greetingLabel.Visible = _quoteLabel.Visible = _payRow.Visible = false;

        if (isPaying)
            return;

        if (!day.HasOpened)
            ShowClosedShop(day);
        else if (next is null)
            _nextLabel.Text = "No one is waiting.";
        else
            ShowCustomer(next, day);
    }

    private void ShowButtonsFor(WaitingCustomer? next, WorkDay day)
    {
        var newJob = next is { HasNewJob: true } ? next.Job : null;
        var isHaggling = next is not null && day.IsHaggling;

        _handBackButton.Visible = next?.Pickup is not null;
        _tellButton.Visible = _chargeButton.Visible = next is not null && day.LieToTalkAbout is not null;
        _notReadyButton.Visible = next?.Pickup is not null && day.CanExplainNotReady;
        _fixNowButton.Visible = newJob is { IsQuickFix: true };
        foreach (var promise in new[] { _twoHoursButton, _beforeClosingButton, _laterButton, _earlierDayButton, _laterDayButton })
            promise.Visible = newJob is { IsQuickFix: false } && !isHaggling;
        _turnAwayButton.Visible = newJob is not null;
        _sellButton.Visible = next is { IsBuying: true };
        _matchButton.Visible = _convinceButton.Visible = isHaggling;
        _openShopButton.Visible = !day.HasOpened;
        _dayOffButton.Visible = !day.HasOpened && day.CanTakeOff(day.DayNumber);
    }

    private void ShowClosedShop(WorkDay day)
    {
        var promised = day.CountPromised(day.DayNumber);
        _openShopButton.Text = day.IsDayOff ? "Open anyway" : "Open the shop";
        _dayOffButton.Text = "Take the day off";
        _nextLabel.Text = day.IsDayOff
            ? "It's your day off. Rest in bed when you want it to be evening."
            : "The sign on the door says CLOSED. Time stands still until you open, so get ready in peace."
                + (promised > 0 && day.CanTakeOff(day.DayNumber)
                    ? $"\n\n{promised} customer(s) are promised something today. They would have to come another day, and like you a little less."
                    : "");
    }

    private void ShowCustomer(WaitingCustomer next, WorkDay day)
    {
        _nextCard.Show(next.Job.CustomerName, next.Job.Device.Model,
            next.IsBuying ? "WANTS TO BUY" : next.Pickup is not null ? "PICKUP" : next.HasBooked ? "BOOKED" : "NEXT IN LINE",
            isSmall: day.QuickFixJob is not null);

        if (next.IsBuying)
            ShowBuyer(next);
        else if (next.Pickup is { } pickup)
            ShowPickup(pickup, day);
        else
            ShowNewJob(next, day);
    }

    private void ShowBuyer(WaitingCustomer next)
    {
        _nextLabel.Text = next.Errand is not null
            ? $"Here for the {next.Job.Device.Model.Name} you promised to find."
            : "\"It looks as good as new!\"";
        _sellButton.Text = $"Sell it (+{next.Job.Price} kr)";
    }

    private void ShowPickup(DroppedOffJob pickup, WorkDay day)
    {
        _nextLabel.Text = (day.CanHandBackPickup ? "It's ready to go home." : "They want it back, and it isn't ready.")
            + (pickup.MissedPickups > 0 ? "\nThis is their second visit. They don't look happy." : "");

        _handBackButton.Text = $"Hand back (+{pickup.Job.Price} kr)";
        _handBackButton.Disabled = !day.CanHandBackPickup;
        if (day.LieToTalkAbout is not { } lie)
            return;

        // Only what was said, what was found and how they look. What to do about it is up to the player.
        _quoteLabel.Visible = true;
        _quoteLabel.Text = $"\"{lie.Claim}\"";
        _nextLabel.Text = $"{lie.Trace}\n\n{WhiteLies.Mood(pickup.Job.CustomerName)}";
        _handBackButton.Text = $"Say nothing (+{pickup.Job.Price} kr)";
        _tellButton.Text = "Tell them";
        _chargeButton.Text = "Ask for extra";
    }

    private void ShowNewJob(WaitingCustomer next, WorkDay day)
    {
        var job = next.Job;

        // With two customers at the counter only the most important fits.
        var isCrowded = day.QuickFixJob is not null;
        _greetingLabel.Visible = next.Greeting is not null && !isCrowded;
        _greetingLabel.Text = $"\"{next.Greeting}\"";
        _quoteLabel.Visible = _payRow.Visible = true;
        _quoteLabel.Text = $"\"{job.Complaint}\"";
        _payLabel.Text = $"{(!job.IsQuickFix ? "Repair" : job.AppHelp is null ? "Quick fix" : "Help with apps")} - pays";
        _priceLabel.Text = $"{job.Price} kr";
        _nextLabel.Text = !job.IsQuickFix ? "They can leave it with you."
            : job.AppHelp is null ? "They'll wait at the counter."
            : "Nothing is broken. They'll wait at the counter.";
        _nextLabel.Visible = !isCrowded || next.RivalPrice is not null;

        if (next.RivalPrice is { } rivalPrice)
        {
            var chance = FixItFast.ConvinceChance(GameSession.Instance.Workshop.Reputation);
            _nextLabel.Text = $"\"FixItFast does it for {rivalPrice} kr. Why should I come here?\"";
            _matchButton.Text = $"Do it for {rivalPrice} kr";
            _convinceButton.Text = $"\"We do it properly\" ({DescribeChance(chance)})";
            return;
        }

        if (job.IsQuickFix)
        {
            _fixNowButton.Text = job.AppHelp is null ? "Fix it now" : "Take a look";
            _fixNowButton.Disabled = !day.CanAcceptQuickFix;
            return;
        }

        UpdatePromise(day, _twoHoursButton, PickupPromise.InTwoHours, "In 2 h");
        UpdatePromise(day, _beforeClosingButton, PickupPromise.BeforeClosing, "Today");
        UpdateLater(day, next);
    }

    private static void UpdatePromise(WorkDay day, Button button, PickupPromise promise, string label)
    {
        var (_, minute) = day.GetPickupTime(promise);

        button.Text = $"{label} ({GameTime.Format(minute)})";
        button.Disabled = !day.CanAcceptDropOff(promise);
    }

    private void UpdateLater(WorkDay day, WaitingCustomer customer)
    {
        if (customer != _shownCustomer)
        {
            _shownCustomer = customer;
            _laterIndex = 0;
        }

        var days = day.LaterDays;
        _laterIndex = Mathf.Clamp(_laterIndex, 0, days.Count - 1);
        var price = day.PriceFor(customer.Job, days[_laterIndex]);

        _laterButton.Text = $"{Calendar.Describe(days[_laterIndex], day.DayNumber)} ({GameTime.Format(day.GetMorningPickupTime(days[_laterIndex]))})"
            + (price < customer.Job.Price ? $" for {price} kr" : "");
        _laterButton.Disabled = !day.CanAcceptDropOffUntil(days[_laterIndex]);
        _earlierDayButton.Disabled = _laterIndex == 0;
        _laterDayButton.Disabled = _laterIndex == days.Count - 1;
    }

    private static string DescribeChance(double chance) => chance switch
    {
        >= 0.8 => "they trust you",
        >= 0.6 => "good chance",
        _ => "risky"
    };

    // --- Actions ---

    private void OnMatchPrice()
    {
        _day!.MatchRivalPrice();
        GameSession.Instance.Message = $"\"Deal!\" says {_day.NextCustomer!.Job.CustomerName}. Now promise a time.";
    }

    private void OnConvince()
    {
        var customer = _day!.NextCustomer!;
        if (_day.ConvinceCustomer())
            GameSession.Instance.Message = $"\"You're right. It should last,\" says {customer.Job.CustomerName}. Now promise a time.";
        else
            CustomerServed?.Invoke(customer, false, $"\"Hm. They have balloons, too,\" says {customer.Job.CustomerName}, and leaves for FixItFast.");
    }

    private void OnFixNow()
    {
        var customer = _day!.NextCustomer!;
        _day.AcceptQuickFix();
        var isAboutApps = customer.Job.AppHelp is not null;
        CustomerServed?.Invoke(customer, true, isAboutApps
            ? $"{customer.Job.CustomerName} hands you the {customer.Job.Device.Model.Name}."
            : $"{customer.Job.CustomerName} waits at the counter. Fix it at the bench.");
        if (isAboutApps)
            PhoneHelpPressed?.Invoke();
    }

    private void OnDropOff(PickupPromise promise)
    {
        var customer = _day!.NextCustomer!;
        ReportDropOff(customer, _day.AcceptDropOff(promise));
    }

    private void OnDropOffLater()
    {
        var customer = _day!.NextCustomer!;
        ReportDropOff(customer, _day.AcceptDropOffUntil(_day.LaterDays[_laterIndex]));
    }

    private void ReportDropOff(WaitingCustomer customer, DroppedOffJob droppedOff) =>
        CustomerServed?.Invoke(customer, true,
            $"{customer.Job.CustomerName} left their {customer.Job.Device.Model.Name}. "
            + $"Pickup: {Calendar.Describe(droppedOff.PickupDay, _day!.DayNumber)} at {GameTime.Format(droppedOff.PickupMinute)}.");

    private void OnDayOff()
    {
        _day!.TakeOff(_day.DayNumber);
        GameSession.Instance.Announce("You leave the sign on CLOSED. A day off!");
    }

    private void OnSuggest(AccessoryInfo accessory)
    {
        var name = _day!.AccessoryCustomer!.CustomerName;
        GameSession.Instance.Message = _day.Suggest(accessory.Type)
            ? $"+{accessory.Price} kr! \"Good idea, I'll take it,\" says {name}."
            : $"\"No thanks, not today,\" says {name}.";
    }

    private void OnSellPhone()
    {
        var customer = _day!.NextCustomer!;
        _day.SellPhone();
        CustomerServed?.Invoke(customer, true,
            $"+{customer.Job.Price} kr! {customer.Job.CustomerName} walks out with your {customer.Job.Device.Model.Name}.");
    }

    private void OnTurnAway()
    {
        var customer = _day!.NextCustomer!;
        _day.TurnAwayNextCustomer();
        CustomerServed?.Invoke(customer, false, "The customer left grumbling...");
    }

    private void OnHandBackPickup(TruthTalk talk)
    {
        var customer = _day!.NextCustomer!;
        var answer = _day.HandBackPickup(talk);
        CustomerServed?.Invoke(customer, answer is not { IsGood: false },
            $"+{customer.Job.Price + (answer?.Extra ?? 0)} kr! "
            + (answer is null ? $"{customer.Job.CustomerName} picked up their {customer.Job.Device.Model.Name}." : $"{customer.Job.CustomerName}: \"{answer.Words}\"")
            + (customer.Job.HasUsedParts ? " They noticed the scratches on the used part." : "")
            + (customer.Job.Tip > 0 ? $" You found the real fault and wasted nothing: +{customer.Job.Tip} kr extra." : ""));
    }

    private void OnExplainNotReady()
    {
        var customer = _day!.NextCustomer!;
        var firstMiss = customer.Pickup!.MissedPickups == 0;
        _day.ExplainNotReady();

        CustomerServed?.Invoke(customer, false, firstMiss
            ? $"{customer.Job.CustomerName} will come back on the next open day. Not happy about it."
            : $"{customer.Job.CustomerName} took their {customer.Job.Device.Model.Name} back, furious.");
    }

    private void OnQuickFixHandBack()
    {
        var job = _day!.QuickFixJob!;
        var lostSomething = job.AppHelp is { Damage: > 0 };
        _day.CompleteQuickFix();
        QuickFixFinished?.Invoke(!lostSomething, lostSomething
            ? $"+{job.Price} kr. {job.CustomerName} pays, but won't forget what disappeared."
            : $"+{job.Price} kr! {(job.AppHelp is null ? "Quick fix done." : $"{job.CustomerName} leaves with a smile.")}");
    }

    private void OnQuickFixCancel()
    {
        _day!.CancelQuickFix();
        QuickFixFinished?.Invoke(false, "The customer left without their fix...");
    }
}