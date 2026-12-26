using System.Linq;
using Godot;
using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Shop;

/// <summary>My week, and the bookings from the shop's own page.</summary>
public partial class OrderPanel
{
    // --- Calendar ---

    /// <summary>One column per day. The calendar shows exactly a week.</summary>
    private void ShowCalendar()
    {
        var day = _day!;
        var week = UiFactory.CreateRow(6);
        _content.AddChild(week);

        for (var date = day.DayNumber; date <= day.DayNumber + WorkDay.MaxDaysAhead; date++)
            week.AddChild(CreateDay(date));

        _content.AddChild(Skins.CreateText("If you take a day off, everybody you have promised that day must come another day: -1 reputation each.", Skins.FadedInk, wraps: true));
    }

    private PanelContainer CreateDay(int date)
    {
        var day = _day!;
        var isOff = _workshop!.DaysOff.Contains(date);
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 330) };
        card.AddThemeStyleboxOverride("panel", Skins.CreateBox(isOff ? "#e2dbe8" : "#ffffff", 4, date == day.DayNumber ? "#b0483e" : "#dccfca", 2, 5));

        var column = UiFactory.CreateColumn(4);
        card.AddChild(column);
        column.AddChild(Skins.CreateText(date == day.DayNumber ? "Today" : $"{Calendar.WeekdayOf(date)}"[..3], date == day.DayNumber ? new Color("#b0483e") : Skins.Ink));
        column.AddChild(Skins.CreateText($"Day {date}", Skins.FadedInk));

        var plans = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        plans.AddThemeConstantOverride("separation", 3);
        column.AddChild(plans);

        if (isOff)
            plans.AddChild(Skins.CreateText("DAY OFF", new Color("#6a4fb0")));
        foreach (var pickup in _workshop.RepairShelf.Where(d => d.PickupDay == date))
            AddPlan(plans, $"{GameTime.Format(pickup.PickupMinute)} pickup\n{ShortName(pickup.Job.CustomerName)}", "#d6e6f6");
        foreach (var booking in _workshop.Bookings.AcceptedOn(date))
            AddPlan(plans, $"{GameTime.Format(booking.Minute)} visit\n{ShortName(booking.Job.CustomerName)}", "#e2d8f6");
        if (Rent.IsRentDay(date))
            AddPlan(plans, "Rent", "#f6dcc8");

        var button = CreateButton(isOff ? "Open" : "Day off", () =>
        {
            if (isOff)
                day.CancelDayOff(date);
            else
                day.TakeOff(date);
            Refresh();
        });
        button.Disabled = isOff ? !day.CanCancelDayOff(date) : !day.CanTakeOff(date);
        column.AddChild(button);
        return card;
    }

    // A day is too narrow for "Grandma".
    private static string ShortName(string customer) => customer.Split(' ')[^1];

    private static void AddPlan(Container plans, string text, string color)
    {
        var plan = new PanelContainer();
        plan.AddThemeStyleboxOverride("panel", Skins.CreateBox(color, 3, margin: 4));
        plan.AddChild(Skins.CreateText(text, Skins.Ink, wraps: true));
        plans.AddChild(plan);
    }

    // --- Bookings ---

    private void ShowBookings()
    {
        var bookings = _workshop!.Bookings;
        foreach (var booking in bookings.Requests.ToList())
        {
            var row = AddBooking(booking);

            // A day can be full. Then the customer is offered the next one that isn't.
            var otherDay = bookings.IsFull(booking.Day) ? bookings.FindOtherDay(booking, _workshop.DaysOff) : booking.Day;
            if (otherDay != booking.Day)
                row.GetChild(0).AddChild(Skins.CreateText($"{DescribeDay(booking.Day)} is full, you have {BookingCalendar.MaxPerDay} booked.", new Color("#a8483a"), wraps: true));
            var accept = CreateButton(otherDay == booking.Day ? "Accept" : $"Offer {DescribeDay(otherDay)}", () =>
            {
                bookings.AcceptOn(booking, otherDay);
                OrderPlaced?.Invoke($"{booking.Job.CustomerName} is booked: {DescribeTime(booking)}, {booking.Job.Device.Model.Name}.");
                Refresh();
            });
            accept.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(accept);

            var decline = CreateButton("No", () =>
            {
                bookings.Decline(booking);
                Refresh();
            });
            decline.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(decline);
        }

        var accepted = bookings.Accepted.ToList();
        if (accepted.Count > 0)
        {
            _content.AddChild(Skins.CreateText("Booked", Skins.FadedInk));
            foreach (var booking in accepted)
                AddBooking(booking);
        }
        else if (_content.GetChildCount() == 0)
        {
            _content.AddChild(Skins.CreateText("Nothing right now. New requests come in every morning.", Skins.FadedInk));
        }
    }

    private HBoxContainer AddBooking(Booking booking)
    {
        var card = new PanelContainer();
        _content.AddChild(card);
        var row = UiFactory.CreateRow(10);
        card.AddChild(row);

        var job = booking.Job;
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 0);
        words.AddChild(Skins.CreateText($"{DescribeTime(booking)}: {job.CustomerName}, {job.Device.Model.Name}, {job.Price} kr", Skins.Ink));
        words.AddChild(Skins.CreateText($"\"{job.Complaint}\"", Skins.FadedInk, wraps: true));
        row.AddChild(words);
        return row;
    }

    private string DescribeDay(int day) => Calendar.Describe(day, _day!.DayNumber);

    private string DescribeTime(Booking booking) =>
        $"{DescribeDay(booking.Day)} {GameTime.Format(booking.Minute)}";
}
