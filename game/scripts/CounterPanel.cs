using System;
using System.Collections.Generic;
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

    private WorkDay? _day;

    private VBoxContainer _quickFixSection = null!;
    private Label _quickFixLabel = null!;
    private Button _quickFixHandBackButton = null!;

    private VBoxContainer _accessorySection = null!;
    private Label _accessoryLabel = null!;
    private readonly Dictionary<Accessory, Button> _accessoryButtons = new();

    private Label _nextTitle = null!;
    private Label _nextLabel = null!;
    private Button _openShopButton = null!;
    private Button _handBackButton = null!;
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

    public override void _Ready()
    {
        var content = UiFactory.CreatePanelContent(this, "COUNTER");

        _quickFixSection = new VBoxContainer();
        _quickFixSection.AddThemeConstantOverride("separation", 8);
        content.AddChild(_quickFixSection);

        _quickFixSection.AddChild(UiFactory.CreateLabel("AT THE COUNTER", 13));
        _quickFixLabel = CreateWrappedLabel();
        _quickFixSection.AddChild(_quickFixLabel);

        var quickFixRow = CreateRow(_quickFixSection);
        _quickFixHandBackButton = AddButton(quickFixRow, "", OnQuickFixHandBack);
        AddButton(quickFixRow, "Give up on it", OnQuickFixCancel);
        _quickFixSection.AddChild(new HSeparator());

        _nextTitle = UiFactory.CreateLabel("NEXT IN LINE", 13);
        content.AddChild(_nextTitle);
        _nextLabel = CreateWrappedLabel();
        content.AddChild(_nextLabel);

        var morningRow = CreateRow(content);
        _openShopButton = AddButton(morningRow, "", () => OpenShopPressed?.Invoke());
        _dayOffButton = AddButton(morningRow, "", OnDayOff);

        var pickupRow = CreateRow(content);
        _handBackButton = AddButton(pickupRow, "", OnHandBackPickup);
        _notReadyButton = AddButton(pickupRow, "Sorry, it's not ready yet", OnExplainNotReady);

        var newJobRow = CreateRow(content);
        _fixNowButton = AddButton(newJobRow, "Fix it now", OnFixNow);
        _twoHoursButton = AddButton(newJobRow, "", () => OnDropOff(PickupPromise.InTwoHours));
        _beforeClosingButton = AddButton(newJobRow, "", () => OnDropOff(PickupPromise.BeforeClosing));

        // The arrows choose a day later in the week.
        var laterRow = CreateRow(content);
        _earlierDayButton = AddButton(laterRow, " < ", () => _laterIndex--);
        _laterButton = AddButton(laterRow, "", OnDropOffLater);
        _laterButton.CustomMinimumSize = new Vector2(250, 0);
        _laterDayButton = AddButton(laterRow, " > ", () => _laterIndex++);

        var haggleRow = CreateRow(content);
        _matchButton = AddButton(haggleRow, "", OnMatchPrice);
        _convinceButton = AddButton(haggleRow, "", OnConvince);

        _sellButton = AddButton(CreateRow(content), "", OnSellPhone);

        BuildAccessorySection(content);

        var turnAwayRow = CreateRow(content);
        _turnAwayButton = AddButton(turnAwayRow, "Turn away", OnTurnAway);

        Visible = false;
    }

    public override void _Process(double delta)
    {
        if (Visible && _day is not null)
            Refresh();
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
        _accessorySection = new VBoxContainer();
        _accessorySection.AddThemeConstantOverride("separation", 8);
        content.AddChild(_accessorySection);

        _accessorySection.AddChild(new HSeparator());
        _accessorySection.AddChild(UiFactory.CreateLabel("ANYTHING ELSE?", 13));
        _accessoryLabel = CreateWrappedLabel();
        _accessorySection.AddChild(_accessoryLabel);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        _accessorySection.AddChild(grid);

        foreach (var accessory in AccessoryCatalog.All)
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

    private static HBoxContainer CreateRow(Container parent)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        parent.AddChild(row);
        return row;
    }

    private static Button AddButton(HBoxContainer row, string text, Action onPressed)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None };
        button.Pressed += onPressed;
        row.AddChild(button);
        return button;
    }

    // --- Refreshing ---

    private void Refresh()
    {
        var day = _day!;
        RefreshQuickFix(day);
        RefreshNextCustomer(day);
        RefreshAccessories(day);
    }

    private void RefreshQuickFix(WorkDay day)
    {
        var job = day.QuickFixJob;
        _quickFixSection.Visible = job is not null;

        if (job is null)
            return;

        _quickFixLabel.Text = job.Device.IsWorking
            ? $"{job.CustomerName}'s {job.Device.Model.Name} is fixed. They're waiting right here."
            : $"{job.CustomerName} is waiting for their {job.Device.Model.Name}. Fix it at the bench.";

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
            button.Text = $"{info.Name} {info.Price} kr ({GameSession.Instance.Workshop.Accessories.GetCount(type)} left)";
            button.Disabled = !day.CanSuggest(type);
        }
    }

    private void RefreshNextCustomer(WorkDay day)
    {
        var next = day.NextCustomer;
        var pickup = next?.Pickup;
        var newJob = next is { HasNewJob: true } ? next.Job : null;
        var showPromises = newJob is { IsQuickFix: false } && !day.IsHaggling;

        _handBackButton.Visible = pickup is not null;
        _notReadyButton.Visible = pickup is not null && day.CanExplainNotReady;
        _fixNowButton.Visible = newJob is { IsQuickFix: true };
        _twoHoursButton.Visible = showPromises;
        _beforeClosingButton.Visible = showPromises;
        _laterButton.Visible = showPromises;
        _earlierDayButton.Visible = showPromises;
        _laterDayButton.Visible = showPromises;
        _turnAwayButton.Visible = newJob is not null;
        _sellButton.Visible = next is { IsBuying: true };
        _matchButton.Visible = day.IsHaggling;
        _convinceButton.Visible = day.IsHaggling;
        _openShopButton.Visible = !day.HasOpened;
        _dayOffButton.Visible = !day.HasOpened && day.CanTakeOff(day.DayNumber);
        _nextTitle.Visible = day.HasOpened;
        _nextLabel.Visible = true;

        // Whoever is paying at the counter comes first. It also keeps the panel from growing taller than the screen.
        if (day.QuickFixJob is { } quickFix && day.AccessoryCustomer == quickFix)
        {
            foreach (var control in new Control[]
                     {
                         _nextTitle, _nextLabel, _handBackButton, _notReadyButton, _fixNowButton, _twoHoursButton,
                         _beforeClosingButton, _laterButton, _earlierDayButton, _laterDayButton, _turnAwayButton, _sellButton,
                         _matchButton, _convinceButton
                     })
                control.Visible = false;
            return;
        }

        if (!day.HasOpened)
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
            return;
        }

        if (next is null)
        {
            _nextLabel.Text = "No one is waiting.";
            return;
        }

        var job = next.Job;

        if (next.IsBuying)
        {
            _nextLabel.Text = next.Errand is not null
                ? $"{job.CustomerName} is here for the {job.Device.Model.Name} you promised to find."
                : $"{job.CustomerName} wants to buy your {job.Device.Model.Name}:\n\"It looks as good as new!\"";
            _sellButton.Text = $"Sell it (+{job.Price} kr)";
            return;
        }

        if (pickup is not null)
        {
            _nextLabel.Text = $"{job.CustomerName} is here to pick up their {job.Device.Model.Name}."
                + (pickup.MissedPickups > 0 ? "\nThis is their second visit. They don't look happy." : "");

            _handBackButton.Text = $"Hand back (+{job.Price} kr)";
            _handBackButton.Disabled = !day.CanHandBackPickup;
            return;
        }

        _nextLabel.Text = (next.HasBooked ? "BOOKED  " : "") +
            $"{job.CustomerName} with a {job.Device.Model.Name}:\n\"{job.Complaint}\"\n" +
            (job.IsQuickFix
                ? $"Quick fix, pays {job.Price} kr. They'll wait at the counter."
                : $"Repair, pays {job.Price} kr. They can leave it with you.");

        if (next.RivalPrice is { } rivalPrice)
        {
            var chance = FixItFast.ConvinceChance(GameSession.Instance.Workshop.Reputation);
            _nextLabel.Text += $"\n\"FixItFast does it for {rivalPrice} kr. Why should I come here?\"";
            _matchButton.Text = $"Do it for {rivalPrice} kr";
            _convinceButton.Text = $"\"We do it properly\" ({DescribeChance(chance)})";
            return;
        }

        if (job.IsQuickFix)
        {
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

        _laterButton.Text = $"{Calendar.Describe(days[_laterIndex], day.DayNumber)} ({GameTime.Format(WorkDay.TomorrowPickupTime)})"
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
        CustomerServed?.Invoke(customer, true, $"{customer.Job.CustomerName} waits at the counter. Fix it at the bench.");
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
        GameSession.Instance.Message = "You leave the sign on CLOSED. A day off!";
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

    private void OnHandBackPickup()
    {
        var customer = _day!.NextCustomer!;
        _day.HandBackPickup();
        CustomerServed?.Invoke(customer, true,
            $"+{customer.Job.Price} kr! {customer.Job.CustomerName} picked up their {customer.Job.Device.Model.Name}.");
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
        var price = _day!.QuickFixJob!.Price;
        _day.CompleteQuickFix();
        QuickFixFinished?.Invoke(true, $"+{price} kr! Quick fix done.");
    }

    private void OnQuickFixCancel()
    {
        _day!.CancelQuickFix();
        QuickFixFinished?.Invoke(false, "The customer left without their fix...");
    }
}