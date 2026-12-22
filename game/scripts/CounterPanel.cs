using System;
using Godot;
using RepairGame.Core.Days;

public partial class CounterPanel : PanelContainer
{
    public event Action<WaitingCustomer, bool, string>? CustomerServed;
    public event Action<bool, string>? QuickFixFinished;
    public event Action? OpenShopPressed;

    private WorkDay? _day;

    private VBoxContainer _quickFixSection = null!;
    private Label _quickFixLabel = null!;
    private Button _quickFixHandBackButton = null!;

    private Label _nextTitle = null!;
    private Label _nextLabel = null!;
    private Button _openShopButton = null!;
    private Button _handBackButton = null!;
    private Button _notReadyButton = null!;
    private Button _fixNowButton = null!;
    private Button _twoHoursButton = null!;
    private Button _beforeClosingButton = null!;
    private Button _tomorrowButton = null!;
    private Button _turnAwayButton = null!;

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

        _openShopButton = AddButton(CreateRow(content), "Open the shop", () => OpenShopPressed?.Invoke());

        var pickupRow = CreateRow(content);
        _handBackButton = AddButton(pickupRow, "", OnHandBackPickup);
        _notReadyButton = AddButton(pickupRow, "Sorry, it's not ready yet", OnExplainNotReady);

        var newJobRow = CreateRow(content);
        _fixNowButton = AddButton(newJobRow, "Fix it now", OnFixNow);
        _twoHoursButton = AddButton(newJobRow, "", () => OnDropOff(PickupPromise.InTwoHours));
        _beforeClosingButton = AddButton(newJobRow, "", () => OnDropOff(PickupPromise.BeforeClosing));
        _tomorrowButton = AddButton(newJobRow, "", () => OnDropOff(PickupPromise.Tomorrow));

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

    private void RefreshNextCustomer(WorkDay day)
    {
        var next = day.NextCustomer;
        var pickup = next?.Pickup;
        var newJob = next is { IsPickup: false } ? next.Job : null;
        var showPromises = newJob is { IsQuickFix: false };

        _handBackButton.Visible = pickup is not null;
        _notReadyButton.Visible = pickup is not null && day.CanExplainNotReady;
        _fixNowButton.Visible = newJob is { IsQuickFix: true };
        _twoHoursButton.Visible = showPromises;
        _beforeClosingButton.Visible = showPromises;
        _tomorrowButton.Visible = showPromises;
        _turnAwayButton.Visible = newJob is not null;
        _openShopButton.Visible = !day.HasOpened;
        _nextTitle.Visible = day.HasOpened;

        if (!day.HasOpened)
        {
            _nextLabel.Text = "The sign on the door says CLOSED. Time stands still until you open, so get ready in peace.";
            return;
        }

        if (next is null)
        {
            _nextLabel.Text = "No one is waiting.";
            return;
        }

        var job = next.Job;

        if (pickup is not null)
        {
            _nextLabel.Text = $"{job.CustomerName} is here to pick up their {job.Device.Model.Name}."
                + (pickup.MissedPickups > 0 ? "\nThis is their second visit. They don't look happy." : "");

            _handBackButton.Text = $"Hand back (+{job.Price} kr)";
            _handBackButton.Disabled = !day.CanHandBackPickup;
            return;
        }

        _nextLabel.Text =
            $"{job.CustomerName} with a {job.Device.Model.Name}:\n\"{job.Complaint}\"\n" +
            (job.IsQuickFix
                ? $"Quick fix, pays {job.Price} kr. They'll wait at the counter."
                : $"Repair, pays {job.Price} kr. They can leave it with you.");

        if (job.IsQuickFix)
        {
            _fixNowButton.Disabled = !day.CanAcceptQuickFix;
            return;
        }

        UpdatePromise(day, _twoHoursButton, PickupPromise.InTwoHours, "In 2 h");
        UpdatePromise(day, _beforeClosingButton, PickupPromise.BeforeClosing, "Today");
        UpdatePromise(day, _tomorrowButton, PickupPromise.Tomorrow, "Tomorrow");
    }

    private static void UpdatePromise(WorkDay day, Button button, PickupPromise promise, string label)
    {
        var (_, minute) = day.GetPickupTime(promise);

        button.Text = $"{label} ({GameTime.Format(minute)})";
        button.Disabled = !day.CanAcceptDropOff(promise);
    }

    private static void ShowPromise(WorkDay day, Button button, PickupPromise promise, string label)
    {
        var (_, minute) = day.GetPickupTime(promise);

        button.Visible = true;
        button.Text = $"{label} ({GameTime.Format(minute)})";
        button.Disabled = !day.CanAcceptDropOff(promise);
    }

    // --- Actions ---

    private void OnFixNow()
    {
        var customer = _day!.NextCustomer!;
        _day.AcceptQuickFix();
        CustomerServed?.Invoke(customer, true, $"{customer.Job.CustomerName} waits at the counter. Fix it at the bench.");
    }

    private void OnDropOff(PickupPromise promise)
    {
        var customer = _day!.NextCustomer!;
        var droppedOff = _day.AcceptDropOff(promise);

        var when = droppedOff.PickupDay == _day.DayNumber
            ? $"today at {GameTime.Format(droppedOff.PickupMinute)}"
            : $"tomorrow at {GameTime.Format(droppedOff.PickupMinute)}";

        CustomerServed?.Invoke(customer, true,
            $"{customer.Job.CustomerName} left their {customer.Job.Device.Model.Name}. Pickup {when}.");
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
            $"+{customer.Job.Price} kr! {customer.Job.CustomerName} picked up their phone.");
    }

    private void OnExplainNotReady()
    {
        var customer = _day!.NextCustomer!;
        var firstMiss = customer.Pickup!.MissedPickups == 0;
        _day.ExplainNotReady();

        CustomerServed?.Invoke(customer, false, firstMiss
            ? $"{customer.Job.CustomerName} will come back tomorrow. Not happy about it."
            : $"{customer.Job.CustomerName} took their phone back, furious.");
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