using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;

/// <summary>How the day went, read at the bed before going to sleep.</summary>
public partial class DaySummaryPanel : PanelContainer
{
    public event Action? SleepPressed;

    private Label _report = null!;
    private Label _tomorrow = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        // The notices have the space to the right of it.
        Position = new Vector2(24, 78);
        Visible = false;
        Skins.MakePaper(this);

        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 22);
        AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 18);
        margin.AddChild(content);

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 36);
        content.AddChild(columns);
        _report = CreateColumn(columns, 370);
        _tomorrow = CreateColumn(columns, 390);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        content.AddChild(actions);
        actions.AddChild(UiFactory.CreateMenuButton("Good night", () =>
        {
            Visible = false;
            SleepPressed?.Invoke();
        }, 180));
        actions.AddChild(UiFactory.CreateMenuButton("Not yet", () => Visible = false, 140));
    }

    private static Label CreateColumn(Container parent, float width)
    {
        var label = UiFactory.CreateLabel();
        label.CustomMinimumSize = new Vector2(width, 0);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        parent.AddChild(label);
        return label;
    }

    public void Open()
    {
        var report = Session.Day.Report;
        var workshop = Session.Workshop;
        var otherCosts = report.PhonesCost + report.AccessoriesCost;

        _report.Text =
            (Session.Day.IsDayOff ? $"Day {report.DayNumber} was a day off\n\n" : $"Day {report.DayNumber} is over\n\n") +
            $"Repairs completed: {report.CompletedJobs}" + (report.CleanJobs > 0 ? $" ({report.CleanJobs} flawless)\n" : "\n") +
            $"Devices dropped off: {report.DroppedOff}\n" +
            DescribeSales(report) +
            $"Earned: {report.Earned} kr\n" +
            $"Spent on parts: {report.PartsCost} kr\n" +
            (otherCosts != 0 ? $"Spent on things to sell: {otherCosts} kr\n" : "") +
            $"Profit: {report.Profit} kr\n\n" +
            $"Customers who gave up: {report.LostCustomers}\n" +
            $"Turned away: {report.TurnedAway}" + (report.LostToRival > 0 ? $"  |  FixItFast: {report.LostToRival}\n" : "\n") +
            $"Missed pickups: {report.MissedPickups}\n" +
            $"Reputation: {(report.ReputationChange > 0 ? "+" : "")}{report.ReputationChange} (now {workshop.Reputation.Value}/100)\n\n" +
            $"Cash: {workshop.Wallet.Balance} kr";
        _tomorrow.Text = $"{DescribeRent(report.DayNumber)}\n\n{DescribeServices(report.DayNumber + 1)}";
        Visible = true;

        // Back to its smallest size, once the new texts have been measured.
        CallDeferred(Control.MethodName.ResetSize);
    }

    // One line at most, so the report always fits on the screen.
    private static string DescribeSales(DayReport report)
    {
        var sold = new List<string>();
        if (report.PhonesSold > 0)
            sold.Add($"{report.PhonesSold} phone(s)");
        if (report.AccessoriesSold > 0)
            sold.Add($"{report.AccessoriesSold} extra(s)");

        return sold.Count > 0 ? $"Sold: {string.Join(", ", sold)}\n" : "";
    }

    private static string DescribeRent(int today)
    {
        var workshop = Session.Workshop;
        var when = Rent.DaysUntilRent(today) switch
        {
            0 => "tonight",
            1 => "tomorrow night",
            var days => $"on Sunday, in {days} days"
        };

        return $"Rent: {Rent.WeeklyAmount(workshop.Upgrades)} kr {when}."
            + (workshop.RentDebt > 0 ? $"\nYou also owe the landlord {workshop.RentDebt} kr. Pay it at the computer, under Builders." : "");
    }

    private static string DescribeServices(int nextDay)
    {
        var workshop = Session.Workshop;
        var allTypes = Enum.GetValues<ComponentType>();
        var offered = allTypes.Where(t => RepairServices.IsOffered(t, nextDay, workshop)).ToList();
        var locked = allTypes.Except(offered)
            .Select(t => $"{UiFactory.ShortName(t)} ({RepairServices.DescribeUnlock(t)})")
            .ToList();

        var text = $"Tomorrow you repair: {string.Join(", ", offered.Select(UiFactory.ShortName))}";
        return locked.Count > 0 ? $"{text}\n\nLocked: {string.Join(", ", locked)}" : text;
    }
}
