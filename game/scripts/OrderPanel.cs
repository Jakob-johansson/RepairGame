using System;
using System.Linq;
using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

public partial class OrderPanel : PanelContainer
{
    public event Action<string>? OrderPlaced;

    /// <summary>True at Nilla's: one part at a time, straight onto the shelf, for a bit more money.</summary>
    public bool IsDealer { get; init; }

    private enum Page { Parts, Accessories, Bookings }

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
    }

    // --- Pages ---

    private void RefreshPageTabs()
    {
        UiFactory.Clear(_pageTabs);
        AddPageTab(Page.Parts, "Parts");
        AddPageTab(Page.Accessories, "Accessories");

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
        var day = (booking.Day - _day!.DayNumber) switch
        {
            0 => "Today",
            1 => "Tomorrow",
            _ => Calendar.WeekdayOf(booking.Day).ToString()
        };
        return $"{day} {GameTime.Format(booking.Minute)}";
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