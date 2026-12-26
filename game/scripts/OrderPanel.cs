using System;
using System.Linq;
using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Home;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

/// <summary>
/// The computer: a screen with a browser, where every tab is a website. Nilla's stall shows the same things for sale,
/// but on a wooden table instead of a screen.
/// </summary>
public partial class OrderPanel : Control
{
    public event Action<string>? OrderPlaced;
    public event Action<Furniture>? FurnitureBought;

    /// <summary>True at Nilla's: one part at a time, straight onto the shelf, for a bit more money.</summary>
    public bool IsDealer { get; init; }

    /// <summary>The computer in the flat, where things for the flat can be bought too.</summary>
    public bool IsAtHome { get; init; }

    private enum Page { Parts, Accessories, Chips, Used, Cart, Calendar, Bookings, Builders, Decor, Home }

    /// <param name="Accent">The colour of the header and the buttons.</param>
    private sealed record Site(string Address, string Name, string Slogan, string Accent, string Background);

    private const string PartsShop = "sparely.shop";

    private const int CardsPerRow = 4;
    private const float TopBar = 64;
    private const float PageMargin = 14;
    private const float BarHeight = 40;

    // Almost the whole window. The notices are at the bottom while it's open.
    private static readonly Rect2 Screen = new(20, 14, 1112, 556);

    private static readonly Site Stall = new("", "Nilla's parts", "Use them today. The computer is cheaper.", "#7a5236", "#c9a77c");

    private Page _page = Page.Parts;
    private UsedAd? _openAd;
    private Workshop? _workshop;
    private WorkDay? _day;
    private DeviceModel _selectedModel = DeviceCatalog.All[0];

    private HBoxContainer _tabs = null!;
    private Label _address = null!;
    private Panel _pageBack = null!;
    private PanelContainer _header = null!;
    private Label _siteName = null!;
    private Label _slogan = null!;
    private Label _cashLabel = null!;
    private Button _cartButton = null!;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _content = null!;

    private static float ContentWidth => Screen.Size.X - PageMargin * 2 - 12;

    private Site CurrentSite => IsDealer ? Stall : _page switch
    {
        Page.Parts => new($"www.{PartsShop}/{_selectedModel.Id}", "Sparely", $"Here tomorrow. {Workshop.BulkThreshold} are cheaper!", "#2f6fae", "#eef2f8"),
        Page.Accessories => new($"www.{PartsShop}/accessories", "Sparely", "On your hooks tomorrow.", "#2f6fae", "#eef2f8"),
        Page.Chips => new($"www.{PartsShop}/chips", "Sparely", "In your mailbox tomorrow.", "#2f6fae", "#eef2f8"),
        Page.Cart => new($"www.{PartsShop}/your-order", "Sparely", "Change your mind until you go to bed.", "#2f6fae", "#eef2f8"),
        Page.Used => new("www.rummage.market" + (_openAd is null ? "/devices" : $"/ad-by-{_openAd.Seller.ToLowerInvariant().Replace(' ', '-')}"), "Rummage", "Everybody sells. Nobody checks.", "#b0522f", "#faf3ec"),
        Page.Calendar => new("my.calendar/week", "My week", "Nobody is promised anything on a day off.", "#b0483e", "#f8f1ee"),
        Page.Builders => new("www.hammerandson.build/your-shop", "Hammer & Son", "We start at once, and sing while we work.", "#a8642a", "#f8f2e8"),
        Page.Decor => new("www.hammerandson.build/paint-and-posters", "Hammer & Son", "Hold the mouse over something, and see it on your wall.", "#a8642a", "#f8f2e8"),
        Page.Home => new("www.nestling.shop", "Nestling", "Things for the flat. None of them earn any money.", "#3f7f52", "#f0f5ec"),
        _ => new("our-shop.book/requests", "Our shop", $"They say what's wrong first. At most {BookingCalendar.MaxPerDay} a day.", "#6a4fb0", "#f3f0fa")
    };

    public override void _Ready()
    {
        // Below the bar at the top, so the phone and the menu can still be reached.
        Position = new Vector2(0, TopBar);
        Size = new Vector2(1152, 648 - TopBar);
        MouseFilter = MouseFilterEnum.Stop;
        AddChild(UiFactory.CreateRect(Vector2.Zero, Size, new Color(0, 0, 0, 0.5f)));

        var frame = new Panel { Position = Screen.Position - Vector2.One * 10, Size = Screen.Size + Vector2.One * 20 };
        frame.AddThemeStyleboxOverride("panel", IsDealer
            ? Skins.CreateBox("#6a4c30", 6, "#422d1c", 3)
            : Skins.CreateBox("#1c1930", 10, "#4a4660", 3));
        AddChild(frame);

        var top = Screen.Position.Y;
        if (!IsDealer)
        {
            BuildBrowser();
            top += BarHeight * 2;
        }

        BuildPage(new Rect2(Screen.Position.X, top, Screen.Size.X, Screen.End.Y - top));

        var close = new Button { Text = "x", FocusMode = FocusModeEnum.None, Size = new Vector2(34, 32) };
        close.Position = new Vector2(Screen.End.X - 38, Screen.Position.Y + 4);
        close.Theme = Skins.Website("#c0504a");
        close.Pressed += () => Visible = false;
        AddChild(close);

        Visible = false;
        VisibilityChanged += () => GameSession.Instance.HasNoticesAtBottom = Visible;
    }

    private void BuildBrowser()
    {
        AddBack(new Rect2(Screen.Position, new Vector2(Screen.Size.X, BarHeight)), "#3a3654");
        _tabs = new HBoxContainer { Position = Screen.Position + new Vector2(8, 6) };
        _tabs.AddThemeConstantOverride("separation", 4);
        AddChild(_tabs);

        var bar = AddBack(new Rect2(Screen.Position + new Vector2(0, BarHeight), new Vector2(Screen.Size.X, BarHeight)), "#e4e0ee");
        var field = new Panel { Position = new Vector2(10, 5), Size = new Vector2(Screen.Size.X - 20, BarHeight - 10) };
        field.AddThemeStyleboxOverride("panel", Skins.CreateBox("#ffffff", 10, "#c4bfd6", 2));
        bar.AddChild(field);
        _address = Skins.CreateText("", Skins.FadedInk);
        _address.Position = new Vector2(14, 1);
        field.AddChild(_address);
    }

    private void BuildPage(Rect2 area)
    {
        _pageBack = AddBack(area, "#ffffff");

        _header = new PanelContainer { Size = new Vector2(area.Size.X, 0) };
        _pageBack.AddChild(_header);
        var line = UiFactory.CreateRow(18);
        _header.AddChild(line);
        _siteName = Skins.CreateText("", Colors.White);
        line.AddChild(_siteName);
        _slogan = Skins.CreateText("", new Color(1, 1, 1, 0.8f));
        _slogan.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _slogan.ClipText = true;
        line.AddChild(_slogan);
        _cartButton = CreateButton("", () => GoTo(Page.Cart));
        foreach (var state in new[] { "normal", "hover", "pressed" })
            _cartButton.AddThemeStyleboxOverride(state, Skins.CreateBox(state == "normal" ? "#ffffff" : "#dfe9f6", 4, margin: 2));
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            _cartButton.AddThemeColorOverride(state, Skins.Ink);
        line.AddChild(_cartButton);
        _cashLabel = Skins.CreateText("", Colors.White);
        line.AddChild(_cashLabel);

        // Room for the cross in the corner, when there is no browser around the page.
        if (IsDealer)
            line.AddChild(new Control { CustomMinimumSize = new Vector2(30, 0) });

        _scroll = new ScrollContainer
        {
            Position = new Vector2(PageMargin, 52),
            Size = new Vector2(area.Size.X - PageMargin - 2, area.Size.Y - 54),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        _pageBack.AddChild(_scroll);
        _content = new VBoxContainer { CustomMinimumSize = new Vector2(ContentWidth, 0) };
        _content.AddThemeConstantOverride("separation", 10);
        _scroll.AddChild(_content);
    }

    private Panel AddBack(Rect2 area, string color)
    {
        var back = new Panel { Position = area.Position, Size = area.Size };
        back.AddThemeStyleboxOverride("panel", Skins.CreateBox(color, 0));
        AddChild(back);
        return back;
    }

    // The notes can be opened on top of this, and change what can be ordered.
    public override void _EnterTree() => GameSession.Instance.Notes.Closed += OnNotesClosed;
    public override void _ExitTree()
    {
        GameSession.Instance.Notes.Closed -= OnNotesClosed;
        GameSession.Instance.HasNoticesAtBottom = false;
    }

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
        Visible = true;
        GoTo(Page.Parts);
    }

    // --- Pages ---

    private void GoTo(Page page)
    {
        _page = page;
        _openAd = null;
        _scroll.ScrollVertical = 0;
        Refresh();
    }

    private void Refresh()
    {
        if (_workshop is null)
            return;

        var site = CurrentSite;
        _pageBack.Theme = Skins.Website(site.Accent);
        _pageBack.AddThemeStyleboxOverride("panel", Skins.CreateBox(site.Background, 0));
        _header.AddThemeStyleboxOverride("panel", Skins.CreateBox(site.Accent, 0, margin: 8));
        _siteName.Text = site.Name;
        _slogan.Text = site.Slogan;
        _cashLabel.Text = $"Cash: {_workshop.Wallet.Balance} kr";

        var inCart = _workshop.PendingOrders.Sum(o => o.Quantity) + _workshop.Accessories.Ordered.Values.Sum() + _workshop.Chips.OrderedCount;
        _cartButton.Text = $"Your order ({inCart})";
        _cartButton.Visible = !IsDealer && _page is Page.Parts or Page.Accessories or Page.Chips;

        if (!IsDealer)
        {
            _address.Text = site.Address;
            RefreshTabs();
        }

        UiFactory.Clear(_content);
        switch (_page)
        {
            case Page.Parts: ShowParts(); break;
            case Page.Accessories: ShowAccessories(); break;
            case Page.Chips: ShowChips(); break;
            case Page.Used: ShowAds(); break;
            case Page.Cart: ShowCart(); break;
            case Page.Calendar: ShowCalendar(); break;
            case Page.Builders: ShowUpgrades(); break;
            case Page.Decor: ShowDecor(); break;
            case Page.Home: ShowFurniture(); break;
            case Page.Bookings: ShowBookings(); break;
        }
    }

    private void RefreshTabs()
    {
        UiFactory.Clear(_tabs);
        AddTab(Page.Parts, "Parts");
        AddTab(Page.Accessories, "Extras");
        if (_workshop!.Upgrades.Has(UpgradeType.MicroSolderingStation))
            AddTab(Page.Chips, "Chips");
        if (_day!.DayNumber >= UsedAdGenerator.FirstDay)
            AddTab(Page.Used, "Used");
        AddTab(Page.Calendar, "Calendar");
        AddTab(Page.Builders, "Builders");
        AddTab(Page.Decor, "Decor");
        if (IsAtHome)
            AddTab(Page.Home, "Home");

        if (_workshop!.Upgrades.Has(UpgradeType.BookingPage))
            AddTab(Page.Bookings, $"Bookings ({_workshop.Bookings.Requests.Count()} new)");
    }

    private void AddTab(Page page, string text)
    {
        var isOpen = page == (_page == Page.Cart ? Page.Parts : _page);
        var tab = CreateButton(text, () => GoTo(page));
        tab.CustomMinimumSize = new Vector2(0, BarHeight - 6);

        // The open tab has the same colour as the line with the address, so they belong together.
        foreach (var state in new[] { "normal", "hover", "pressed" })
        {
            var box = Skins.CreateBox(isOpen ? "#e4e0ee" : state == "hover" ? "#5f5a80" : "#4d486c", 0);
            box.CornerRadiusTopLeft = box.CornerRadiusTopRight = 8;
            box.ContentMarginLeft = box.ContentMarginRight = 13;
            tab.AddThemeStyleboxOverride(state, box);
        }
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            tab.AddThemeColorOverride(state, isOpen ? Skins.Ink : Skins.Bright);
        _tabs.AddChild(tab);
    }

    // --- Things for sale ---

    private void ShowParts()
    {
        // First what kind it is, and then only those models.
        var offered = RepairServices.OfferedModels(_workshop!);
        var kinds = CreateFlow();
        foreach (var kind in offered.Select(m => m.Category).Distinct())
        {
            var first = offered.First(m => m.Category == kind);
            var button = CreateButton(" " + kind.Plural(), () =>
            {
                _selectedModel = first;
                Refresh();
            });
            button.Icon = UiIcons.For(first);
            button.ToggleMode = true;
            button.ButtonPressed = kind == _selectedModel.Category;
            kinds.AddChild(button);
        }
        if (kinds.GetChildCount() > 1)
            _content.AddChild(kinds);

        var models = CreateFlow();
        foreach (var model in offered.Where(m => m.Category == _selectedModel.Category))
        {
            var button = CreateButton(model.Name, () =>
            {
                _selectedModel = model;
                Refresh();
            });
            button.ToggleMode = true;
            button.ButtonPressed = model == _selectedModel;
            models.AddChild(button);
        }
        _content.AddChild(models);

        var grid = AddGrid();
        foreach (var type in _selectedModel.Components)
            grid.AddChild(CreatePartCard(PartKey.For(_selectedModel, type)));

        _content.AddChild(IsDealer ? CreateScrapButton() : CreateNotesButton());
    }

    private PanelContainer CreatePartCard(PartKey part)
    {
        var workshop = _workshop!;
        var picture = BenchView.CreatePartIcon(part.Model, part.Component, new Rect2(0, 0, 64, 64));
        picture.CustomMinimumSize = new Vector2(64, 64);

        var (card, buttons) = CreateProduct(picture, UiFactory.ShortName(part.Component),
            workshop.Inventory.GetUsedCount(part) is > 0 and var used ? $"Stock: {workshop.Inventory.GetCount(part)} +{used} used" : $"In stock: {workshop.Inventory.GetCount(part)}", workshop.GetOrdered(part));

        if (IsDealer)
        {
            var hasUsed = _day!.UsedParts.Contains(part);
            AddBuyButton(buttons, hasUsed ? $"New {workshop.GetDealerPrice(part)} kr" : $"Buy ({workshop.GetDealerPrice(part)} kr)", _day.CanBuyFromDealer(part), () => OnDealerPressed(part));
            if (hasUsed)
                AddBuyButton(buttons, $"Used {workshop.GetUsedPrice(part)} kr", _day.CanBuyUsed(part), () =>
                {
                    _day.BuyUsed(part);
                    OrderPlaced?.Invoke($"One used {part.DisplayName}. \"Four of five work. Measure it!\" says Nilla.");
                    Refresh();
                });
            return card;
        }

        foreach (var quantity in new[] { 1, Workshop.BulkThreshold })
            AddBuyButton(buttons, $"{quantity}: {workshop.GetOrderCost(part, quantity)} kr", workshop.CanOrder(part, quantity),
                () => OnOrderPressed(part, quantity));
        return card;
    }

    private void ShowAccessories()
    {
        var shelf = _workshop!.Accessories;
        var grid = AddGrid();
        foreach (var accessory in AccessoryCatalog.All.Where(a => _workshop!.Sells(a.Type)))
        {
            var picture = new Control { CustomMinimumSize = new Vector2(64, 64) };
            var canvas = new PixelCanvas();
            picture.AddChild(canvas);
            AccessoryArt.Draw(canvas, accessory.Type);

            var (card, buttons) = CreateProduct(picture, accessory.Name,
                $"In stock: {shelf.GetCount(accessory.Type)}\nSells: {accessory.Price} kr", shelf.GetOrdered(accessory.Type));
            foreach (var quantity in new[] { 1, 5 })
                AddBuyButton(buttons, $"{quantity}: {_workshop.GetAccessoryCost(accessory.Type, quantity)} kr",
                    _workshop.CanOrderAccessories(accessory.Type, quantity), () => OnAccessoriesPressed(accessory, quantity));
            grid.AddChild(card);
        }
    }

    private void ShowChips()
    {
        var workshop = _workshop!;
        _content.AddChild(Skins.CreateText("For broken motherboards. The same chips fit every model.", Skins.Ink, wraps: true));
        var grid = AddGrid();
        foreach (var chip in Enum.GetValues<BoardChip>())
        {
            var (card, buttons) = CreateProduct(CreateChipPicture(chip, 64), $"{chip} chip",
                $"In stock: {workshop.Chips.GetCount(chip)}", workshop.Chips.GetOrdered(chip));
            foreach (var quantity in new[] { 1, 5 })
                AddBuyButton(buttons, $"{quantity}: {Workshop.GetChipCost(quantity)} kr", workshop.CanOrderChips(quantity), () =>
                {
                    _day!.OrderChips(chip, quantity);
                    OrderPlaced?.Invoke($"Ordered {quantity} x {chip} chip. In the drawer at the station tomorrow.");
                    Refresh();
                });
            grid.AddChild(card);
        }
    }

    private static Control CreateChipPicture(BoardChip chip, float size) => new TextureRect
    {
        Texture = ArtStyle.Find($"bench/chip_{chip.ToString().ToLowerInvariant()}"),
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.Nearest,
        MouseFilter = MouseFilterEnum.Ignore
    };

    // --- Cards ---

    private GridContainer AddGrid()
    {
        var grid = new GridContainer { Columns = CardsPerRow };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 10);
        _content.AddChild(grid);
        return grid;
    }

    private static (PanelContainer Card, VBoxContainer Column) CreateCard()
    {
        var card = new PanelContainer
        {
            CustomMinimumSize = new Vector2((ContentWidth - (CardsPerRow - 1) * 12) / CardsPerRow, 0),
            SizeFlagsVertical = SizeFlags.Fill
        };
        var column = UiFactory.CreateColumn(6);
        card.AddChild(column);
        return (card, column);
    }

    /// <summary>A picture with a few words beside it, and a row for the buttons below.</summary>
    private static (PanelContainer Card, HBoxContainer Buttons) CreateProduct(Control picture, string name, string details, int ordered)
    {
        var (card, column) = CreateCard();
        var top = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        top.AddThemeConstantOverride("separation", 12);
        column.AddChild(top);

        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        frame.AddThemeStyleboxOverride("panel", Skins.CreateBox("#dfe3ec", 3, margin: 6));
        frame.AddChild(picture);
        top.AddChild(frame);

        var words = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        words.AddThemeConstantOverride("separation", 0);
        words.AddChild(Skins.CreateText(name, Skins.Ink));
        words.AddChild(Skins.CreateText(details, Skins.FadedInk));
        words.AddChild(Skins.CreateText(ordered > 0 ? $"Ordered: {ordered}" : " ", new Color("#2f7f4f")));
        top.AddChild(words);

        var buttons = UiFactory.CreateRow(6);
        column.AddChild(buttons);
        return (card, buttons);
    }

    private static void AddBuyButton(Container parent, string text, bool canBuy, Action buy)
    {
        var button = CreateButton(text, buy);
        button.Disabled = !canBuy;
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        parent.AddChild(button);
    }

    private static Button CreateButton(string text, Action run)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None };
        button.Pressed += run;
        return button;
    }

    // Starts a new line when the buttons don't fit.
    private static HFlowContainer CreateFlow()
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 6);
        flow.AddThemeConstantOverride("v_separation", 6);
        return flow;
    }

    // --- Buying ---

    private Button CreateNotesButton()
    {
        var count = _workshop!.Notes.Parts.Values.Sum();
        var button = CreateButton(count > 0 ? $"Order everything in your notes: {count} part(s), {_day!.NotedPartsCost} kr" : Keys.Fill("No parts in your notes ({notes})"), () =>
        {
            _day!.OrderNotedParts();
            OrderPlaced?.Invoke($"Ordered {count} part(s) from your notes. They arrive tomorrow.");
            Refresh();
        });
        button.Disabled = !_day!.CanOrderNotedParts;
        return button;
    }

    private Button CreateScrapButton()
    {
        var count = _workshop!.ScrapParts;
        var button = CreateButton(count > 0 ? $"Sell your {count} old part(s) for {count * PartsDealer.ScrapPrice} kr" : "No old parts to sell", () =>
        {
            var price = _day!.SellScrap();
            OrderPlaced?.Invoke($"+{price} kr! \"Broken isn't the same as useless,\" says Nilla, and counts the screws.");
            Refresh();
        });
        button.Disabled = !_day!.CanSellScrap;
        return button;
    }

    private void OnAccessoriesPressed(AccessoryInfo accessory, int quantity)
    {
        _day!.OrderAccessories(accessory.Type, quantity);
        OrderPlaced?.Invoke($"Ordered {quantity} x {accessory.Name}. On the hooks tomorrow.");
        Refresh();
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
        OrderPlaced?.Invoke($"Ordered {quantity} x {part.DisplayName} for {order.Cost} kr. Arrives tomorrow.");
        Refresh();
    }
}
