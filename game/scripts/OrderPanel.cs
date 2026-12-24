using System;
using System.Linq;
using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

public partial class OrderPanel : PanelContainer
{
    public event Action<string>? OrderPlaced;

    /// <summary>True at Nilla's: one part at a time, straight onto the shelf, for a bit more money.</summary>
    public bool IsDealer { get; init; }

    private enum Page { Parts, Accessories, Calendar, Bookings }

    private Page _page = Page.Parts;
    private Label _infoLabel = null!;
    private HBoxContainer _pageTabs = null!;

    private Workshop? _workshop;
    private WorkDay? _day;
    private DeviceModel _selectedModel = DeviceCatalog.All[0];

    private Label _cashLabel = null!;
    private HBoxContainer _modelTabs = null!;
    private VBoxContainer _rows = null!;

    public override void _Ready()
    {
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 16);
        AddChild(margin);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 12);
        margin.AddChild(root);

        var title = new Label { Text = IsDealer ? "NILLA'S PARTS" : "THE COMPUTER" };
        title.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(14));
        root.AddChild(title);

        _pageTabs = new HBoxContainer { Visible = !IsDealer };
        _pageTabs.AddThemeConstantOverride("separation", 6);
        root.AddChild(_pageTabs);

        _infoLabel = new Label();
        root.AddChild(_infoLabel);

        _cashLabel = new Label();
        root.AddChild(_cashLabel);

        _modelTabs = new HBoxContainer();
        _modelTabs.AddThemeConstantOverride("separation", 6);
        root.AddChild(_modelTabs);

        _rows = new VBoxContainer();
        _rows.AddThemeConstantOverride("separation", 6);
        root.AddChild(_rows);

        var closeButton = new Button { Text = "Close" };
        closeButton.Pressed += () => Visible = false;
        root.AddChild(closeButton);

        Visible = false;
    }

    // The notes can be opened on top of this, and change what can be ordered.
    public override void _EnterTree() => GameSession.Instance.Notes.Closed += OnNotesClosed;
    public override void _ExitTree() => GameSession.Instance.Notes.Closed -= OnNotesClosed;

    private void OnNotesClosed()
    {
        if (Visible)
            Refresh();
    }

    public void Open(Workshop workshop, WorkDay day)
    {
        _workshop = workshop;
        _day = day;
        _selectedModel = day.QuickFixJob?.Device.Model
        ?? day.NextCustomer?.Job.Device.Model
        ?? _selectedModel;
        _page = Page.Parts;
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        ShowPage();

        // Back to its smallest size, so a short page isn't as big as the long one before it.
        // Deferred, because the texts haven't been measured yet.
        CallDeferred(Control.MethodName.ResetSize);
    }

    private void ShowPage()
    {
        if (_workshop is null)
            return;

        _cashLabel.Text = $"Cash: {_workshop.Wallet.Balance} kr";

        UiFactory.Clear(_modelTabs);
        UiFactory.Clear(_rows);
        RefreshPageTabs();
        _modelTabs.Visible = _page == Page.Parts;

        if (_page == Page.Accessories)
        {
            ShowAccessories();
            return;
        }

        if (_page == Page.Calendar)
        {
            ShowCalendar();
            return;
        }

        if (_page == Page.Bookings)
        {
            ShowBookings();
            return;
        }

        _infoLabel.Text = IsDealer
            ? "You can use these today. The computer is cheaper, but slower."
            : $"Orders arrive tomorrow morning. {Workshop.BulkThreshold}+ of the same part gives a bulk discount.";

        foreach (var model in RepairServices.OfferedModels(_workshop))
        {
            var tab = new Button
            {
                Text = model.Name,
                ToggleMode = true,
                ButtonPressed = model == _selectedModel
            };
            tab.Pressed += () => SelectModel(model);
            _modelTabs.AddChild(tab);
        }

        foreach (var type in _selectedModel.Components)
            _rows.AddChild(CreateRow(PartKey.For(_selectedModel, type)));

        _rows.AddChild(new HSeparator());
        _rows.AddChild(IsDealer ? CreateScrapButton() : CreateNotesButton());
    }

    // --- Pages ---

    private void RefreshPageTabs()
    {
        UiFactory.Clear(_pageTabs);
        AddPageTab(Page.Parts, "Parts");
        AddPageTab(Page.Accessories, "Accessories");
        AddPageTab(Page.Calendar, "Calendar");

        if (_workshop!.Upgrades.Has(UpgradeType.BookingPage))
            AddPageTab(Page.Bookings, $"Bookings ({_workshop.Bookings.Requests.Count()} new)");
    }

    private void AddPageTab(Page page, string text)
    {
        var tab = new Button { Text = text, ToggleMode = true, ButtonPressed = page == _page };
        tab.Pressed += () =>
        {
            _page = page;
            Refresh();
        };
        _pageTabs.AddChild(tab);
    }

    private void ShowAccessories()
    {
        _infoLabel.Text = "Suggest these to customers when they pay. Listen to what they say!\nThey hang on the hooks tomorrow morning.";

        foreach (var accessory in AccessoryCatalog.All)
        {
            var shelf = _workshop!.Accessories;
            var row = CreateRowBox();
            row.AddChild(CreateCell(accessory.Name, 150));
            row.AddChild(CreateCell($"In stock: {shelf.GetCount(accessory.Type)}", 120));
            row.AddChild(CreateCell($"Ordered: {shelf.GetOrdered(accessory.Type)}", 120));
            row.AddChild(CreateCell($"Sells for {accessory.Price} kr", 178));

            foreach (var quantity in new[] { 1, 5 })
            {
                var button = new Button
                {
                    Text = $"+{quantity} ({_workshop.GetAccessoryCost(accessory.Type, quantity)} kr)",
                    Disabled = !_workshop.CanOrderAccessories(accessory.Type, quantity)
                };
                button.Pressed += () => OnAccessoriesPressed(accessory, quantity);
                row.AddChild(button);
            }

            _rows.AddChild(row);
        }
    }

    private void ShowCalendar()
    {
        var day = _day!;
        _infoLabel.Text = "Plan your days off. Nobody is promised anything on those days.\nPeople you have already promised must come another day: -1 reputation each.";

        for (var date = day.DayNumber; date <= day.DayNumber + WorkDay.MaxDaysAhead; date++)
        {
            var row = CreateRowBox();
            row.AddChild(CreateCell(Calendar.Describe(date, day.DayNumber), 140));

            var isOff = _workshop!.DaysOff.Contains(date);
            var plans = new Label
            {
                Text = isOff ? "DAY OFF" : DescribePlans(date),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(400, 0),
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            row.AddChild(plans);

            var picked = date;
            var button = new Button
            {
                Text = isOff ? "Open anyway" : "Day off",
                CustomMinimumSize = new Vector2(140, 0),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                Disabled = isOff ? !day.CanCancelDayOff(date) : !day.CanTakeOff(date)
            };
            button.Pressed += () =>
            {
                if (isOff)
                    day.CancelDayOff(picked);
                else
                    day.TakeOff(picked);
                Refresh();
            };
            row.AddChild(button);
            _rows.AddChild(row);
        }
    }

    private string DescribePlans(int date)
    {
        var pickups = _workshop!.RepairShelf.Where(d => d.PickupDay == date).Select(d => d.Job.CustomerName).ToList();
        var booked = _workshop.Bookings.AcceptedOn(date).Select(b => $"{b.Job.CustomerName} {GameTime.Format(b.Minute)}").ToList();

        return pickups.Count + booked.Count == 0 ? "-" : string.Join("\n", new[]
        {
            pickups.Count > 0 ? $"Pickup: {string.Join(", ", pickups)}" : "",
            booked.Count > 0 ? $"Booked: {string.Join(", ", booked)}" : ""
        }.Where(text => text != ""));
    }

    private void ShowBookings()
    {
        var bookings = _workshop!.Bookings;
        _infoLabel.Text = $"They say what's wrong in advance, so you have time to order parts.\nAt most {BookingCalendar.MaxPerDay} a day.";

        foreach (var booking in bookings.Requests.ToList())
        {
            var row = CreateRowBox();
            row.AddChild(CreateBookingText(booking));

            var accept = new Button { Text = "Accept", Disabled = !bookings.CanAccept(booking), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            accept.Pressed += () =>
            {
                bookings.Accept(booking);
                OrderPlaced?.Invoke($"{booking.Job.CustomerName} is booked: {DescribeTime(booking)}, {booking.Job.Device.Model.Name}.");
                Refresh();
            };
            row.AddChild(accept);

            var decline = new Button { Text = "No", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            decline.Pressed += () =>
            {
                bookings.Decline(booking);
                Refresh();
            };
            row.AddChild(decline);
            _rows.AddChild(row);
        }

        var accepted = bookings.Accepted.ToList();
        if (accepted.Count > 0)
        {
            _rows.AddChild(new HSeparator());
            _rows.AddChild(new Label { Text = "YOUR CALENDAR" });
            foreach (var booking in accepted)
                _rows.AddChild(CreateBookingText(booking));
        }
        else if (_rows.GetChildCount() == 0)
        {
            _rows.AddChild(new Label { Text = "Nothing right now. New requests come in every morning." });
        }
    }

    private Label CreateBookingText(Booking booking)
    {
        var job = booking.Job;
        return new Label
        {
            Text = $"{DescribeTime(booking)}: {job.CustomerName}, {job.Device.Model.Name}, {job.Price} kr\n\"{job.Complaint}\"",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(600, 0),
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
    }

    private string DescribeTime(Booking booking)
    {
        return $"{Calendar.Describe(booking.Day, _day!.DayNumber)} {GameTime.Format(booking.Minute)}";
    }

    private static HBoxContainer CreateRowBox()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        return row;
    }

    private static Label CreateCell(string text, float width) =>
        new() { Text = text, CustomMinimumSize = new Vector2(width, 0) };

    private void OnAccessoriesPressed(AccessoryInfo accessory, int quantity)
    {
        _day!.OrderAccessories(accessory.Type, quantity);
        OrderPlaced?.Invoke($"Ordered {quantity}x {accessory.Name}. On the hooks tomorrow.");
        Refresh();
    }

    // --- Parts ---

    private void SelectModel(DeviceModel model)
    {
        _selectedModel = model;
        Refresh();
    }

    private HBoxContainer CreateRow(PartKey part)
    {
        var workshop = _workshop!;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);

        var pending = workshop.PendingOrders
            .Where(o => o.Part == part)
            .Sum(o => o.Quantity);

        row.AddChild(new Label { Text = UiFactory.ShortName(part.Component), CustomMinimumSize = new Vector2(150, 0) });
        row.AddChild(new Label { Text = $"In stock: {workshop.Inventory.GetCount(part)}", CustomMinimumSize = new Vector2(120, 0) });
        row.AddChild(new Label { Text = $"Ordered: {pending}", CustomMinimumSize = new Vector2(120, 0) });

        if (IsDealer)
        {
            var buy = new Button { Text = $"Buy ({workshop.GetDealerPrice(part)} kr)", Disabled = !_day!.CanBuyFromDealer(part) };
            buy.Pressed += () => OnDealerPressed(part);
            row.AddChild(buy);
            return row;
        }

        foreach (var quantity in new[] { 1, Workshop.BulkThreshold })
        {
            var button = new Button
            {
                Text = $"+{quantity} ({workshop.GetOrderCost(part, quantity)} kr)",
                Disabled = !workshop.CanOrder(part, quantity)
            };
            button.Pressed += () => OnOrderPressed(part, quantity);
            row.AddChild(button);
        }

        return row;
    }

    private Button CreateNotesButton()
    {
        var count = _workshop!.Notes.Parts.Values.Sum();
        var button = new Button
        {
            Text = count > 0 ? $"Order everything in your notes: {count} part(s), {_day!.NotedPartsCost} kr" : "No parts in your notes (N)",
            Disabled = !_day!.CanOrderNotedParts
        };
        button.Pressed += () =>
        {
            _day.OrderNotedParts();
            OrderPlaced?.Invoke($"Ordered {count} part(s) from your notes. They arrive tomorrow.");
            Refresh();
        };
        return button;
    }

    private Button CreateScrapButton()
    {
        var count = _workshop!.ScrapParts;
        var button = new Button
        {
            Text = count > 0 ? $"Sell your {count} old part(s) for {count * PartsDealer.ScrapPrice} kr" : "No old parts to sell",
            Disabled = !_day!.CanSellScrap
        };
        button.Pressed += () =>
        {
            var price = _day.SellScrap();
            OrderPlaced?.Invoke($"+{price} kr! \"Broken isn't the same as useless,\" says Nilla, and counts the screws.");
            Refresh();
        };
        return button;
    }

    private void OnDealerPressed(PartKey part)
    {
        _day!.BuyFromDealer(part);
        OrderPlaced?.Invoke($"One {part.DisplayName}, ready to use. It's on your shelf.");
        Refresh();
    }

    private void OnOrderPressed(PartKey part, int quantity)
    {
        var order = _day!.OrderParts(part, quantity);
        OrderPlaced?.Invoke($"Ordered {quantity}× {part.DisplayName} for {order.Cost} kr. Arrives tomorrow.");
        Refresh();
    }
}