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

    private enum Page { Parts, Accessories, Chips, Used, Cart, Calendar, Bookings, Builders, Home }

    /// <param name="Tab">What the tab in the browser says.</param>
    /// <param name="Accent">The colour of the header and the buttons.</param>
    private sealed record Site(string Tab, string Address, string Name, string Slogan, string Accent, string Background);

    private const string PartsShop = "sparely.shop";

    private const int CardsPerRow = 3;
    private const float TopBar = 64;
    private const float PageMargin = 14;
    private const float BarHeight = 40;

    // The notices have the space to the right of it.
    private static readonly Rect2 Screen = new(26, 14, 850, 552);

    private static readonly Site Stall = new("", "", "Nilla's parts", "Use them today. The computer is cheaper.", "#7a5236", "#c9a77c");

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
        Page.Parts => new("Parts", $"www.{PartsShop}/{_selectedModel.Id}", "Sparely", $"Here tomorrow. {Workshop.BulkThreshold} are cheaper!", "#2f6fae", "#eef2f8"),
        Page.Accessories => new("Extras", $"www.{PartsShop}/accessories", "Sparely", "On your hooks tomorrow.", "#2f6fae", "#eef2f8"),
        Page.Chips => new("Chips", $"www.{PartsShop}/chips", "Sparely", "In your mailbox tomorrow.", "#2f6fae", "#eef2f8"),
        Page.Cart => new("Parts", $"www.{PartsShop}/your-order", "Sparely", "Change your mind until you go to bed.", "#2f6fae", "#eef2f8"),
        Page.Used => new("Used", "www.rummage.market" + (_openAd is null ? "/devices" : $"/ad-by-{_openAd.Seller.ToLowerInvariant().Replace(' ', '-')}"), "Rummage", "Everybody sells. Nobody checks.", "#b0522f", "#faf3ec"),
        Page.Calendar => new("Calendar", "my.calendar/week", "My week", "Nobody is promised anything on a day off.", "#b0483e", "#f8f1ee"),
        Page.Builders => new("Builders", "www.hammerandson.build/your-shop", "Hammer & Son", "We start at once, and sing while we work.", "#a8642a", "#f8f2e8"),
        Page.Home => new("Home", "www.nestling.shop", "Nestling", "Things for the flat. None of them earn any money.", "#3f7f52", "#f0f5ec"),
        _ => new("Bookings", "our-shop.book/requests", "Our shop", $"They say what's wrong first. At most {BookingCalendar.MaxPerDay} a day.", "#6a4fb0", "#f3f0fa")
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
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 18);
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
        var models = CreateFlow();
        foreach (var model in RepairServices.OfferedModels(_workshop!))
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
            $"In stock: {workshop.Inventory.GetCount(part)}", workshop.GetOrdered(part));

        if (IsDealer)
        {
            AddBuyButton(buttons, $"Buy ({workshop.GetDealerPrice(part)} kr)", _day!.CanBuyFromDealer(part), () => OnDealerPressed(part));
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
        foreach (var accessory in AccessoryCatalog.All)
        {
            var picture = new Control { CustomMinimumSize = new Vector2(64, 64) };
            var canvas = new PixelCanvas();
            picture.AddChild(canvas);
            DrawAccessory(canvas, accessory.Type);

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

    // --- Ads for used devices ---

    /// <summary>The list only shows the picture and the price. What is really for sale is in the ad itself.</summary>
    private void ShowAds()
    {
        var day = _day!;
        if (_openAd is { } open)
        {
            ShowAd(open);
            return;
        }

        foreach (var arrived in day.ArrivedAds)
        {
            var news = new PanelContainer();
            news.AddThemeStyleboxOverride("panel", Skins.CreateBox(arrived.IsScam ? "#f6dcd2" : "#deeed8", 4, margin: 10));
            news.AddChild(Skins.CreateText(arrived.Arrival + (arrived.IsScam ? $"\nThe ad did say: \"...{arrived.Sign}...\"" : ""), Skins.Ink, wraps: true));
            _content.AddChild(news);
        }

        foreach (var ad in day.Ads)
        {
            var row = AddAdCard(ad, new Vector2(64, 64));
            var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            words.AddThemeConstantOverride("separation", 0);
            words.AddChild(Skins.CreateText(ad.Title, Skins.Ink));
            words.AddChild(Skins.CreateText($"{ad.Price} kr", new Color("#b0522f")));
            row.AddChild(words);

            var read = CreateButton("Read the ad", () =>
            {
                _openAd = ad;
                _scroll.ScrollVertical = 0;
                Refresh();
            });
            read.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(read);
        }

        var onTheWay = _workshop!.BoughtAds.Count;
        _content.AddChild(Skins.CreateText((onTheWay > 0 ? $"On its way to you: {string.Join(", ", _workshop.BoughtAds.Select(a => a.Model.Name))}. " : "")
            + "New ads every morning.", Skins.FadedInk, wraps: true));
    }

    private void ShowAd(UsedAd ad)
    {
        var row = AddAdCard(ad, new Vector2(170, 210));
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 10);
        words.AddChild(Skins.CreateText(ad.Title, Skins.Ink));
        words.AddChild(Skins.CreateText(ad.Text, Skins.Ink, wraps: true));
        words.AddChild(Skins.CreateText($"Seller: {ad.Seller}. {ad.SellerInfo}", Skins.FadedInk, wraps: true));
        words.AddChild(Skins.CreateText($"{ad.Price} kr + {UsedAd.Shipping} kr shipping. No returns.", new Color("#b0522f"), wraps: true));
        row.AddChild(words);

        _content.AddChild(Skins.CreateText($"A {ad.Model.Name} that works sells for {UsedPhonePrices.Working(ad.Model)} kr in your window.", Skins.FadedInk, wraps: true));

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 12);
        _content.AddChild(buttons);
        buttons.AddChild(CreateButton("Back to the list", () => GoTo(Page.Used)));
        var buy = CreateButton($"Buy it ({ad.Cost} kr)", () =>
        {
            _day!.BuyAd(ad);
            OrderPlaced?.Invoke($"Paid {ad.Cost} kr to {ad.Seller} for the {ad.Model.Name}. It should be here tomorrow.");
            GoTo(Page.Used);
        });
        buy.Disabled = !_day!.CanBuyAd(ad);
        buttons.AddChild(buy);
    }

    private HBoxContainer AddAdCard(UsedAd ad, Vector2 pictureSize)
    {
        var card = new PanelContainer();
        _content.AddChild(card);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        card.AddChild(row);

        // Every ad has the same nice photo. The words are what matters.
        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin };
        frame.AddThemeStyleboxOverride("panel", Skins.CreateBox("#dcc9b4", 3, margin: 6));
        var picture = new Control { CustomMinimumSize = pictureSize };
        frame.AddChild(picture);
        row.AddChild(frame);
        var zoom = pictureSize.X > 100 ? 2f : 1f;
        var canvas = new PixelCanvas { Scale = Vector2.One * zoom };
        picture.AddChild(canvas);
        var middle = pictureSize / zoom / 2;
        DeviceIcons.AddTo(canvas, ad.Model, new Rect2(middle - new Vector2(14, 25), new Vector2(28, 50)));
        return row;
    }

    // --- What arrives tomorrow ---

    private void ShowCart()
    {
        var workshop = _workshop!;
        var total = workshop.PendingOrders.Sum(o => o.Cost)
            + workshop.Accessories.Ordered.Sum(o => o.Value > 0 ? workshop.GetAccessoryCost(o.Key, o.Value) : 0)
            + Workshop.GetChipCost(workshop.Chips.OrderedCount);
        _content.AddChild(Skins.CreateText(total > 0
            ? $"Total: {total} kr, already paid. It arrives tomorrow morning.\nFewer than {Workshop.BulkThreshold} of the same part cost the normal price again."
            : "Nothing is on its way.", total > 0 ? Skins.Ink : Skins.FadedInk, wraps: true));

        foreach (var part in workshop.PendingOrders.Select(o => o.Part).Distinct().ToList())
        {
            var cost = workshop.GetOrderedCost(part);
            AddCartRow(BenchView.CreatePartIcon(part.Model, part.Component, new Rect2(0, 0, 48, 48)),
                part.DisplayName, workshop.GetOrdered(part), cost, quantity => _day!.CancelOrderedParts(part, quantity));
        }

        foreach (var accessory in AccessoryCatalog.All.Where(a => workshop.Accessories.GetOrdered(a.Type) > 0))
        {
            var count = workshop.Accessories.GetOrdered(accessory.Type);
            var cost = workshop.GetAccessoryCost(accessory.Type, count);
            var picture = new Control();
            var canvas = new PixelCanvas { Scale = Vector2.One * 0.75f };
            picture.AddChild(canvas);
            DrawAccessory(canvas, accessory.Type);
            AddCartRow(picture, accessory.Name, count, cost, quantity => _day!.CancelOrderedAccessories(accessory.Type, quantity));
        }

        foreach (var chip in Enum.GetValues<BoardChip>().Where(c => workshop.Chips.GetOrdered(c) > 0))
        {
            var count = workshop.Chips.GetOrdered(chip);
            AddCartRow(CreateChipPicture(chip, 48), $"{chip} chip", count, Workshop.GetChipCost(count), quantity => _day!.CancelOrderedChips(chip, quantity));
        }

        var back = CreateButton("Keep shopping", () => GoTo(Page.Parts));
        back.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _content.AddChild(back);
    }

    private void AddCartRow(Control picture, string name, int count, int cost, Func<int, int> cancel)
    {
        var card = new PanelContainer();
        _content.AddChild(card);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        card.AddChild(row);

        picture.CustomMinimumSize = new Vector2(48, 48);
        row.AddChild(picture);
        var words = Skins.CreateText($"{count} x {name}", Skins.Ink);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(words);
        row.AddChild(Skins.CreateText($"{cost} kr", Skins.FadedInk));

        if (count > 1)
            AddRemoveButton("Remove 1", 1);
        AddRemoveButton(count > 1 ? "Remove all" : "Remove", count);

        void AddRemoveButton(string text, int quantity)
        {
            var button = CreateButton(text, () =>
            {
                var refund = cancel(quantity);
                OrderPlaced?.Invoke($"Took {quantity} x {name} out of your order. {refund} kr back.");
                Refresh();
            });
            button.CustomMinimumSize = new Vector2(130, 0);
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(button);
        }
    }

    // In the middle of 64x64.
    private static void DrawAccessory(PixelCanvas canvas, Accessory type)
    {
        switch (type)
        {
            case Accessory.Case:
                canvas.Box(16, 4, 32, 56, "#c8583e").Rect(20, 8, 24, 48, "#e07a58").Box(22, 10, 10, 10, "#2c2a3a");
                break;
            case Accessory.ScreenGuard:
                canvas.Box(14, 8, 30, 50, "#8ab8d0").Rect(18, 12, 22, 42, "#c4e4f0");
                canvas.Rect(20, 14, 2, 20, "#ffffff").Rect(24, 14, 2, 12, "#ffffff").Box(38, 4, 12, 10, "#e0a848");
                break;
            case Accessory.Cable:
                canvas.Ellipse(32, 34, 24, 22, new Color("#2c2a3a")).Ellipse(32, 34, 18, 16, new Color("#f2eefc"));
                canvas.Ellipse(32, 34, 16, 14, new Color("#2c2a3a")).Ellipse(32, 34, 10, 8, new Color("#f2eefc"));
                canvas.Box(4, 42, 12, 18, "#77719a").Rect(8, 38, 4, 4, "#c4c1da").Box(48, 4, 12, 18, "#77719a").Rect(52, 22, 4, 4, "#c4c1da");
                break;
            case Accessory.PowerBank:
                canvas.Box(12, 6, 40, 54, "#4a4476").Rect(16, 10, 32, 4, "#77719a").Rect(24, 6, 16, 2, "#c4c1da");
                for (var i = 0; i < 4; i++)
                    canvas.Rect(20 + i * 6, 50, 4, 4, i < 3 ? "#8df0a8" : "#2c2a3a");
                canvas.Rect(32, 20, 4, 10, "#e0a848").Rect(26, 28, 10, 4, "#e0a848").Rect(26, 32, 4, 10, "#e0a848");
                break;
            case Accessory.Sleeve:
                canvas.Box(4, 12, 56, 42, "#5f7a8c").Rect(8, 16, 48, 2, "#8aa6b8").Rect(8, 24, 48, 2, "#2c2a3a");
                canvas.Rect(44, 22, 6, 6, "#e0a848").Rect(46, 28, 2, 6, "#e0a848").Rect(12, 42, 14, 6, "#c8583e");
                break;
            case Accessory.Mouse:
                canvas.Rect(30, 2, 4, 14, "#2c2a3a").Box(18, 14, 28, 44, "#77719a").Rect(22, 18, 8, 14, "#9a94bc");
                canvas.Rect(31, 16, 2, 18, "#2c2a3a").Rect(20, 34, 24, 2, "#2c2a3a").Rect(29, 20, 6, 8, "#e0a848");
                break;
        }
    }

    private void ShowFurniture()
    {
        var grid = AddGrid();
        foreach (var furniture in FurnitureCatalog.All)
        {
            var isOwned = _workshop!.Home.Has(furniture.Type);
            var (card, column) = CreateCard();
            var picture = new PanelContainer();
            picture.AddThemeStyleboxOverride("panel", Skins.CreateBox("#cfc4b0", 3, margin: 6));
            picture.AddChild(HomeFurniture.CreateThumbnail(furniture.Type, new Vector2(220, 84)));
            column.AddChild(picture);
            column.AddChild(Skins.CreateText(furniture.Name, Skins.Ink));

            var text = Skins.CreateText(furniture.Description, Skins.FadedInk, wraps: true);
            text.SizeFlagsVertical = SizeFlags.ExpandFill;
            column.AddChild(text);

            AddBuyButton(column, isOwned ? "Yours" : $"Buy ({furniture.Cost} kr)", _workshop.CanBuyFurniture(furniture.Type), () =>
            {
                _workshop.BuyFurniture(furniture.Type);
                FurnitureBought?.Invoke(furniture.Type);
                OrderPlaced?.Invoke($"{furniture.Name}! Two neighbours carry it up the stairs, and stay for coffee.");
                Refresh();
            });
            grid.AddChild(card);
        }
    }

    private void ShowUpgrades()
    {
        if (_workshop!.RentDebt > 0)
        {
            _content.AddChild(Skins.CreateText($"You owe the landlord {_workshop.RentDebt} kr. Nothing can be built until that is paid.", Skins.PaperRed, wraps: true));
            var pay = CreateButton($"Pay the landlord ({_workshop.RentDebt} kr)", () =>
            {
                _workshop.PayRentDebt();
                OrderPlaced?.Invoke("The landlord counts the money twice, and almost smiles.");
                Refresh();
            });
            pay.Disabled = !_workshop.CanPayRentDebt;
            pay.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            _content.AddChild(pay);
        }

        // What is already there goes last.
        foreach (var upgrade in UpgradeCatalog.All.OrderBy(u => _workshop.Upgrades.Has(u.Type)))
        {
            var card = new PanelContainer();
            _content.AddChild(card);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 16);
            card.AddChild(row);

            var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            words.AddThemeConstantOverride("separation", 0);
            words.AddChild(Skins.CreateText(upgrade.Name, Skins.Ink));
            words.AddChild(Skins.CreateText(upgrade.Description, Skins.FadedInk, wraps: true));
            row.AddChild(words);

            var button = CreateButton(DescribeUpgradeButton(upgrade), () => BuyUpgrade(upgrade));
            button.Disabled = !_workshop.CanBuy(upgrade.Type);
            button.CustomMinimumSize = new Vector2(270, 0);
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(button);
        }
    }

    private string DescribeUpgradeButton(Upgrade upgrade) =>
        _workshop!.Upgrades.Has(upgrade.Type) ? "Yours"
        : upgrade.Requires is { } first && !_workshop.Upgrades.Has(first) ? $"First: {UpgradeCatalog.Get(first).Name}"
        : _workshop.Reputation.Value < upgrade.RequiredReputation ? $"Needs {upgrade.RequiredReputation} reputation"
        : $"Buy ({upgrade.Cost} kr)";

    private void BuyUpgrade(Upgrade upgrade)
    {
        _workshop!.BuyUpgrade(upgrade.Type);
        OrderPlaced?.Invoke(upgrade.Type is UpgradeType.Renovation or UpgradeType.Expansion or UpgradeType.GrandShop
            ? "The builders start hammering at once. Go out for a minute, and come back to a new shop!"
            : $"{upgrade.Name}: done!");
        Refresh();
    }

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
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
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

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 6);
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

    // --- Calendar ---

    /// <summary>One column per day. The calendar shows exactly a week.</summary>
    private void ShowCalendar()
    {
        var day = _day!;
        var week = new HBoxContainer();
        week.AddThemeConstantOverride("separation", 6);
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

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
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
            var accept = CreateButton("Accept", () =>
            {
                bookings.Accept(booking);
                OrderPlaced?.Invoke($"{booking.Job.CustomerName} is booked: {DescribeTime(booking)}, {booking.Job.Device.Model.Name}.");
                Refresh();
            });
            accept.Disabled = !bookings.CanAccept(booking);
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
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        card.AddChild(row);

        var job = booking.Job;
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 0);
        words.AddChild(Skins.CreateText($"{DescribeTime(booking)}: {job.CustomerName}, {job.Device.Model.Name}, {job.Price} kr", Skins.Ink));
        words.AddChild(Skins.CreateText($"\"{job.Complaint}\"", Skins.FadedInk, wraps: true));
        row.AddChild(words);
        return row;
    }

    private string DescribeTime(Booking booking) =>
        $"{Calendar.Describe(booking.Day, _day!.DayNumber)} {GameTime.Format(booking.Minute)}";

    // --- Buying ---

    private Button CreateNotesButton()
    {
        var count = _workshop!.Notes.Parts.Values.Sum();
        var button = CreateButton(count > 0 ? $"Order everything in your notes: {count} part(s), {_day!.NotedPartsCost} kr" : "No parts in your notes (N)", () =>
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
