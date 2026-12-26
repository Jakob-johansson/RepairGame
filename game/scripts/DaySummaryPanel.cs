using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;

/// <summary>How the day went and what waits tomorrow, read at the bed before going to sleep.</summary>
public partial class DaySummaryPanel : PanelContainer
{
    private const int MostOnList = 5;

    public event Action? SleepPressed;

    private Label _title = null!;
    private Label _mood = null!;
    private VBoxContainer _receipt = null!;
    private VBoxContainer _shop = null!;
    private VBoxContainer _tomorrow = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Position = new Vector2(120, 76);
        CustomMinimumSize = new Vector2(912, 0);
        Visible = false;
        Skins.MakePaper(this);

        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 18);
        AddChild(margin);
        var content = CreateColumn(14);
        margin.AddChild(content);

        var header = CreateRow(14);
        content.AddChild(header);
        header.AddChild(UiIcons.Create(UiIcons.Get("moon"), Skins.PaperRed));
        _title = Skins.CreateText("", Skins.PaperInk);
        header.AddChild(_title);
        _mood = Skins.CreateText("", Faded);
        _mood.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _mood.HorizontalAlignment = HorizontalAlignment.Right;
        header.AddChild(_mood);

        var columns = CreateRow(18);
        content.AddChild(columns);

        // A receipt of its own, a bit lighter than the page it lies on.
        var receipt = new PanelContainer { CustomMinimumSize = new Vector2(300, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
        receipt.AddThemeStyleboxOverride("panel", Skins.CreateBox("#fbf5e6", 2, "#d8c498", 2, 14));
        var left = CreateColumn(16);
        columns.AddChild(left);
        left.AddChild(receipt);
        _receipt = CreateColumn(4);
        receipt.AddChild(_receipt);

        var right = CreateColumn(12);
        right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        columns.AddChild(right);
        _shop = CreateColumn(6);
        right.AddChild(_shop);
        right.AddChild(new ColorRect { Color = new Color("#c9ae7c"), CustomMinimumSize = new Vector2(0, 2) });
        _tomorrow = CreateColumn(6);
        right.AddChild(_tomorrow);

        var actions = CreateRow(12);
        left.AddChild(actions);
        actions.AddChild(UiFactory.CreateMenuButton("Good night", () =>
        {
            Visible = false;
            SleepPressed?.Invoke();
        }, 160));
        actions.AddChild(UiFactory.CreateMenuButton("Not yet", () => Visible = false, 128));
    }

    private static readonly Color Faded = new("#8a7458");
    private static readonly Color Green = new("#4c7a3c");

    public void Open()
    {
        var day = Session.Day;
        var report = day.Report;
        _title.Text = $"{Calendar.WeekdayOf(report.DayNumber).ToString().ToUpperInvariant()}, DAY {report.DayNumber}";
        _mood.Text = Describe(day);

        ShowReceipt(report);
        ShowShop(report);
        ShowTomorrow(TomorrowList.For(day, Session.Workshop));
        Session.Message = ""; // whatever was said last would be in the way of the buttons
        UiFactory.ShowSnug(this);
    }

    private static string Describe(WorkDay day)
    {
        var report = day.Report;
        return day.IsDayOff ? "A day off. The sign stayed on CLOSED."
            : report.LostCustomers + report.MissedPickups > 1 ? "A hard day. Tomorrow is a new one."
            : report.CompletedJobs >= 6 ? "Your hands are tired, in a good way."
            : report.Profit >= 1500 ? "Dad would have whistled at that number."
            : report.CompletedJobs == 0 ? "A slow one. The kettle got more work than you."
            : "A good day in the shop.";
    }

    private void ShowReceipt(DayReport report)
    {
        UiFactory.Clear(_receipt);
        var heading = Skins.CreateText("- MONEY -", Skins.PaperInk);
        heading.HorizontalAlignment = HorizontalAlignment.Center;
        _receipt.AddChild(heading);
        AddSum("Earned", report.Earned, Skins.PaperInk);
        AddSum("Parts", -report.PartsCost, Skins.PaperInk);
        if (report.PhonesCost != 0)
            AddSum("Used devices", -report.PhonesCost, Skins.PaperInk);
        if (report.AccessoriesCost != 0)
            AddSum("Extras", -report.AccessoriesCost, Skins.PaperInk);

        // Torn along a dotted line, like the ones from the till.
        _receipt.AddChild(Skins.CreateText(". . . . . . . . . . . . . . . . . . . . . . . . . . .", new Color("#c9ae7c")));
        AddSum(report.Profit < 0 ? "Loss" : "Profit", report.Profit, report.Profit < 0 ? Skins.PaperRed : Green, isSigned: true);
        AddSum("In the cash box", Session.Workshop.Wallet.Balance, Skins.PaperInk);
    }

    private void AddSum(string name, int sum, Color color, bool isSigned = false)
    {
        var row = CreateRow(8);
        _receipt.AddChild(row);
        var label = Skins.CreateText(name, color);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);
        row.AddChild(Skins.CreateText($"{(isSigned && sum > 0 ? "+" : "")}{sum} kr", color));
    }

    private void ShowShop(DayReport report)
    {
        UiFactory.Clear(_shop);

        var stars = CreateRow(10);
        _shop.AddChild(stars);
        stars.AddChild(new StarRating { Value = Session.Workshop.Reputation.Value });
        stars.AddChild(Skins.CreateText(report.ReputationChange switch
        {
            > 0 => $"+{report.ReputationChange}, people talk well about you",
            < 0 => $"{report.ReputationChange}, people were not happy",
            _ => "The same as yesterday"
        }, report.ReputationChange switch { > 0 => Green, < 0 => Skins.PaperRed, _ => Faded }));

        // Only what really happened. A list of zeros says nothing.
        var facts = new HFlowContainer();
        facts.AddThemeConstantOverride("h_separation", 20);
        facts.AddThemeConstantOverride("v_separation", 4);
        _shop.AddChild(facts);
        AddFact("wrench", report.CompletedJobs, "repaired", Skins.PaperInk);
        AddFact("star", report.CleanJobs, "flawless", Green);
        AddFact("phone", report.DroppedOff, "left with you", Skins.PaperInk);
        AddFact("coin", report.PhonesSold, "device(s) sold", Green);
        AddFact("bag", report.AccessoriesSold, "extra(s) sold", Green);
        AddFact("clock", report.LostCustomers, "gave up waiting", Skins.PaperRed);
        AddFact("no", report.TurnedAway, "turned away", Skins.PaperRed);
        AddFact("door", report.LostToRival, "went to FixItFast", Skins.PaperRed);
        AddFact("cross", report.MissedPickups, "missed pickup(s)", Skins.PaperRed);
        if (facts.GetChildCount() == 0)
            facts.AddChild(Skins.CreateText("Nobody came, and nobody left angry.", Faded));

        void AddFact(string icon, int count, string text, Color color)
        {
            if (count == 0)
                return;

            var row = CreateRow(6);
            row.AddChild(UiIcons.Create(UiIcons.Get(icon), color));
            row.AddChild(Skins.CreateText($"{count} {text}", color));
            facts.AddChild(row);
        }
    }

    private void ShowTomorrow(IReadOnlyList<TodoItem> items)
    {
        UiFactory.Clear(_tomorrow);
        _tomorrow.AddChild(Skins.CreateText("BEFORE YOU SLEEP", Skins.PaperInk));
        if (items.Count == 0)
            _tomorrow.AddChild(Skins.CreateText("Nothing to remember. Sleep well.", Faded));

        foreach (var item in items.Take(MostOnList))
        {
            var row = CreateRow(10);
            _tomorrow.AddChild(row);
            row.AddChild(UiIcons.Create(UiIcons.Get(item.IsUrgent ? "no" : "right"), item.IsUrgent ? Skins.PaperRed : Faded));
            row.AddChild(Skins.CreateText(item.Text, item.IsUrgent ? Skins.PaperRed : Skins.PaperInk, wraps: true));
            var detail = Skins.CreateText(item.Detail, Faded, wraps: true);
            detail.HorizontalAlignment = HorizontalAlignment.Right;
            detail.SizeFlagsStretchRatio = 0.5f;
            row.AddChild(detail);
        }

        if (items.Count > MostOnList)
            _tomorrow.AddChild(Skins.CreateText($"...and {items.Count - MostOnList} more. The list in your phone has everything.", Faded));
    }

    private static HBoxContainer CreateRow(int separation)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }

    private static VBoxContainer CreateColumn(int separation)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", separation);
        return column;
    }
}
