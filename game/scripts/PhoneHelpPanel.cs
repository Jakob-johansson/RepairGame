using System;
using System.Linq;
using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Apps;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

/// <summary>
/// A customer's phone, tablet or laptop, held up so the player can tap around in it. Everything on its screen is built again
/// after every tap, from what <see cref="AppHelp"/> says. A slow phone really is slow, until it has been fixed.
/// </summary>
public partial class PhoneHelpPanel : Control
{
    /// <summary>How big the device is held up, and how much fits on its screen.</summary>
    private sealed record Layout(Rect2 Body, Rect2 Screen, int IconsPerRow, float RowHeight);

    private static readonly Layout PhoneLayout = new(new Rect2(640, 50, 334, 580), new Rect2(656, 80, 302, 488), 3, 44);
    private static readonly Layout TabletLayout = new(new Rect2(600, 50, 444, 580), new Rect2(620, 80, 404, 488), 4, 44);
    private static readonly Layout LaptopLayout = new(new Rect2(600, 50, 532, 450), new Rect2(616, 66, 500, 418), 5, 40);
    private static readonly Rect2 LaptopBase = new(590, 500, 552, 130);

    private const float SlowSeconds = 0.7f;

    /// <summary>How long the player watches the photos being copied. On the clock it takes longer.</summary>
    private const float CopySeconds = 2.6f;

    /// <summary>How many taps there are between two ads.</summary>
    private const int TapsPerAd = 3;

    private static readonly Color Ink = new("#262a38");
    private static readonly Color Faded = new("#6a7084");

    private static readonly string[] Ads = ["YOU WON A TOASTER!", "Hot soup in YOUR area!", "Your screen is 900% dusty!", "Click to stop clicking!"];

    // How dark the screen is for every step of brightness.
    private static readonly float[] Darkness = [0.84f, 0.6f, 0.15f, 0.06f, 0];

    private CustomerCard _customerCard = null!;
    private Label _complaintLabel = null!;
    private Label _answerLabel = null!;
    private Label _priceLabel = null!;
    private Button _askButton = null!;
    private PixelCanvas _case = null!;
    private Control _screen = null!;
    private Control _page = null!;
    private Control _ad = null!;
    private ColorRect _screenBack = null!;
    private Label _dots = null!;
    private Button _homeButton = null!;
    private ColorRect _dark = null!;
    private ColorRect _wait = null!;

    private Layout _layout = PhoneLayout;
    private WorkDay _day = null!;
    private Action _showPage = null!;
    private RepairJob? _shownJob;
    private int _taps;
    private float _waitLeft;

    // The USB stick, and the bar that fills up while the photos move to it.
    private PixelCanvas _stick = null!;
    private ColorRect? _copyBar;
    private float _copyLeft;

    /// <summary>The player is done, or wants to do something else first.</summary>
    public event Action? Closed;

    private Rect2 ScreenRect => _layout.Screen;
    private float ContentWidth => ScreenRect.Size.X - 20;

    private static GameSession Session => GameSession.Instance;
    private AppHelp Help => _day.AppHelp!;
    private bool Spots => Session.Workshop.SpotsAppProblem(Help.Problem);

    // The letters on the phone follow the setting that some customers need help with.
    private int FontSize => Help.TextSize switch { 1 => 16, AppHelp.MaxTextSize => 48, _ => 32 };

    public override void _Ready()
    {
        Size = new Vector2(1152, 648);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        AddChild(UiFactory.CreateRect(new Vector2(0, 64), new Vector2(1152, 584), new Color(0, 0, 0, 0.55f)));

        BuildCustomerCard();
        BuildPhone();
    }

    public void Open(WorkDay day)
    {
        _day = day;
        if (day.QuickFixJob is not { AppHelp: { IsApproved: false } } job)
            return;

        Visible = true;
        if (_shownJob != job)
        {
            _shownJob = job;
            _taps = 0;
            _answerLabel.Text = "";
        }

        _customerCard.Show(job.CustomerName, job.Device.Model, "HELP WITH APPS");
        ShowDevice(job.Device.Model);
        _waitLeft = 0;
        _copyLeft = 0; // put down in the middle of it, the copying starts over
        _ad.Visible = false;
        _showPage = ShowHome;
        ShowNow();
    }

    // The phone thinks for a moment after every tap when something slows it down.
    public override void _Process(double delta)
    {
        if (!Visible)
            return;

        if (_copyLeft > 0)
        {
            CopyPhotos((float)delta);
            return;
        }

        if (_waitLeft <= 0)
            return;

        _waitLeft -= (float)delta;
        if (_waitLeft <= 0)
            ShowNow();
    }

    // --- Building ---

    private void BuildCustomerCard()
    {
        var card = new PanelContainer { Position = new Vector2(130, 110), CustomMinimumSize = new Vector2(430, 0) };
        AddChild(card);
        var margin = UiFactory.CreateMargin(18);
        card.AddChild(margin);

        var content = UiFactory.CreateColumn(12);
        margin.AddChild(content);

        _customerCard = new CustomerCard();
        content.AddChild(_customerCard);
        _complaintLabel = CreateWrapped(content);
        _complaintLabel.AddThemeColorOverride("font_color", new Color("#f6dcae"));
        _priceLabel = Skins.CreateText("", Skins.Gold);
        content.AddChild(_priceLabel);
        content.AddChild(UiFactory.CreateDivider());
        _answerLabel = CreateWrapped(content);
        _answerLabel.AddThemeColorOverride("font_color", new Color("#ffd166"));
        _answerLabel.CustomMinimumSize = new Vector2(390, 78);

        _askButton = UiFactory.CreateMenuButton("Is it better now?", Ask);
        _askButton.Icon = UiIcons.Get("yes");
        content.AddChild(_askButton);
        var close = UiFactory.CreateMenuButton("", () => Closed?.Invoke());
        Keys.Write(close, "Put it down ({cancel})");
        close.ThemeTypeVariation = UiFactory.DangerButton;
        content.AddChild(close);
    }

    private static Label CreateWrapped(Container parent)
    {
        var label = UiFactory.CreateLabel();
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(390, 0);
        parent.AddChild(label);
        return label;
    }

    private void BuildPhone()
    {
        _stick = new PixelCanvas();
        AddChild(_stick);
        _case = new PixelCanvas();
        AddChild(_case);

        _screen = new Control { ClipContents = true };
        AddChild(_screen);
        _screenBack = UiFactory.CreateRect(Vector2.Zero, ScreenRect.Size, new Color("#e4e7f0"));
        _screen.AddChild(_screenBack);

        _page = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _screen.AddChild(_page);

        _ad = new Control { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        _screen.AddChild(_ad);

        _dark = UiFactory.CreateRect(Vector2.Zero, ScreenRect.Size, Colors.Black);
        _screen.AddChild(_dark);

        // Catches the clicks while the phone is thinking.
        _wait = UiFactory.CreateRect(Vector2.Zero, ScreenRect.Size, new Color(1, 1, 1, 0.55f));
        _wait.MouseFilter = MouseFilterEnum.Stop;
        _screen.AddChild(_wait);
        _dots = UiFactory.CreateLabel("...", 24);
        _dots.AddThemeColorOverride("font_color", Ink);
        _wait.AddChild(_dots);

        // The home button on the device itself.
        _homeButton = new Button
        {
            Text = "Home",
            CustomMinimumSize = new Vector2(120, 0),
            FocusMode = FocusModeEnum.None
        };
        _homeButton.Pressed += () => Tap(ShowHome);
        AddChild(_homeButton);
    }

    /// <summary>Fits the screen to the device, and draws the device around it.</summary>
    private void ShowDevice(DeviceModel model)
    {
        _layout = model.Category switch
        {
            DeviceCategory.Tablet => TabletLayout,
            DeviceCategory.Laptop => LaptopLayout,
            _ => PhoneLayout
        };

        _screen.Position = ScreenRect.Position;
        foreach (var part in new[] { _screen, _screenBack, _page, _ad, _dark, _wait })
            part.Size = ScreenRect.Size;
        _dots.Position = new Vector2(ScreenRect.Size.X / 2 - 24, 190);
        _homeButton.Position = new Vector2(_layout.Body.GetCenter().X - 60, model.IsScrewed ? 588 : 577);

        var color = model.Id switch
        {
            "qelvo-3" => "#3f78b5",
            "pomelo-x" or "pomelo-slate" => "#d98d88",
            "lumo-book" => "#9aa4ad",
            "pomelo-mini" => "#dca83c",
            "lumo-kite" => "#4f9c8c",
            "pomelo-royal" => "#8c3350",
            "qelvo-tile" => "#4a7ab4",
            "pomelo-petal" => "#a88ccc",
            "qelvo-brick" => "#7c8a70",
            "pomelo-leaf" => "#ecd4cc",
            "lumo-quill" => "#44567c",
            _ => "#3c3f4c"
        };
        var body = _layout.Body;
        var plug = model.IsScrewed ? LaptopBase.Position + new Vector2(0, 40) : body.Position + new Vector2(0, 300);
        _stick.Clear();
        _stick.Box(plug.X - 8, plug.Y + 4, 12, 12, "#c4c1da").Box(plug.X - 28, plug.Y, 22, 20, "#c8583e").Rect(plug.X - 24, plug.Y + 4, 4, 4, "#8df0a8");
        _case.Clear();
        _case.Box(body.Position.X, body.Position.Y, body.Size.X, body.Size.Y, color)
            .Box(body.Position.X + 8, body.Position.Y + 8, body.Size.X - 16, body.Size.Y - 16, "#1c1e28");

        if (model.IsScrewed)
            DrawKeyboard(color);
        else
            _case.Rect(body.GetCenter().X - 24, body.Position.Y + 17, 48, 4, "#4a4e5c");
    }

    private void DrawKeyboard(string color)
    {
        var (x, y) = (LaptopBase.Position.X, LaptopBase.Position.Y);
        _case.Box(x, y, LaptopBase.Size.X, LaptopBase.Size.Y, color).Box(x + 20, y + 10, LaptopBase.Size.X - 40, 74, "#262830");
        for (var row = 0; row < 3; row++)
            for (var keyX = x + 28 + row * 6; keyX + 24 <= x + LaptopBase.Size.X - 28; keyX += 28)
                _case.Rect(keyX, y + 16 + row * 22, 24, 18, "#4a4e5c").Rect(keyX, y + 16 + row * 22, 24, 2, "#6a7084");
    }

    // --- Tapping ---

    private bool IsBusy => _waitLeft > 0 || _copyLeft > 0 || _ad.Visible;

    private void Tap(Action showPage) => Tap(showPage, "tap");

    private void Tap(Action showPage, string sound)
    {
        if (IsBusy)
            return;

        _taps++;
        _showPage = showPage;
        Session.Sounds.Play(sound);

        if (Help.IsSlow)
        {
            _waitLeft = SlowSeconds;
            _wait.Visible = true;
            return;
        }

        ShowNow();
        if (Help.AdSender is { } sender && _taps % TapsPerAd == 0)
            ShowAd(sender);
    }

    /// <summary>Does something to the phone, and lets the customer react if it was a mistake.</summary>
    private void Do(Func<AppResult> action, Action showPage, string sound)
    {
        if (IsBusy)
            return;

        var result = action();
        _answerLabel.Text = result.Message;
        Tap(showPage, result.IsMistake ? "oops" : sound);
    }

    private void Ask()
    {
        if (_copyLeft > 0)
            return;

        var name = _shownJob!.CustomerName;
        var answer = _day.AskAboutApps();
        if (Help.IsApproved)
        {
            Session.Sounds.Play("right");
            Session.Message = $"\"{answer}\" says {name}. Time to get paid.";
            Closed?.Invoke();
            return;
        }

        Session.Sounds.Play("nope");
        _answerLabel.Text = $"\"{answer}\"";
        RefreshCard();
    }

    private void RefreshCard()
    {
        _complaintLabel.Text = $"\"{_shownJob!.Complaint}\"";
        _priceLabel.Text = $"Pays {_shownJob.Price} kr";
    }

    private void ShowNow()
    {
        _wait.Visible = false;
        _stick.Visible = Help.ArePhotosOnStick || _copyLeft > 0;
        UiFactory.Clear(_page);
        _dark.Color = new Color(0, 0, 0, Darkness[Help.Brightness - 1]);
        RefreshCard();
        _showPage();
    }

    private void ShowAd(string sender)
    {
        UiFactory.Clear(_ad);
        _ad.Visible = true;
        _ad.AddChild(UiFactory.CreateRect(Vector2.Zero, ScreenRect.Size, new Color(0, 0, 0, 0.5f)));
        var left = (ScreenRect.Size.X - 270) / 2;
        _ad.AddChild(UiFactory.CreateRect(new Vector2(left, 110), new Vector2(270, 210), new Color("#c8283c")));
        _ad.AddChild(UiFactory.CreateRect(new Vector2(left + 6, 116), new Vector2(258, 198), new Color("#ffd94a")));

        AddText(_ad, Ads[_taps / TapsPerAd % Ads.Length], new Rect2(left + 18, 160, 234, 90), new Color("#a01828"), centered: true);
        AddText(_ad, $"Ad from {sender}", new Rect2(left + 18, 280, 234, 30), new Color("#6a5a20"), centered: true);

        var close = CreateButton("x", "#c8283c", Colors.White, () =>
        {
            _ad.Visible = false;
            Session.Sounds.Play("tap");
        });
        close.Position = new Vector2(left + 226, 120);
        close.CustomMinimumSize = new Vector2(34, 34);
        _ad.AddChild(close);
        Session.Sounds.Play("bell");
    }

    // --- Pages ---

    private void ShowHome()
    {
        AddText(_page, GameTime.Format(_day.CurrentTime), new Rect2(12, 4, 120, 30), Faded);

        var icons = Help.Apps.Select(app => (app.Name, Open: (Action)(() => ShowApp(app)), IsSuspect: Spots && Help.IsSuspect(app)))
            .Append(("Photos", ShowPhotos, false))
            .Append(("Setup", ShowSettings, false))
            .ToList();

        for (var i = 0; i < icons.Count; i++)
        {
            var (name, open, isSuspect) = icons[i];
            var button = CreateButton("", "#e4e7f0", Ink, () => Tap(open));
            button.Position = new Vector2(7 + i % _layout.IconsPerRow * 97, 44 + i / _layout.IconsPerRow * 116);
            button.CustomMinimumSize = new Vector2(94, 108);
            _page.AddChild(button);
            button.AddChild(new AppIcon(name) { Position = new Vector2(19, 8) });
            AddText(button, name, new Rect2(-6, 68, 106, 34), Ink, centered: true);
            if (isSuspect)
                AddTag(button, "?", new Vector2(66, 2));
        }
    }

    private void ShowApp(PhoneApp app)
    {
        var list = StartPage(app.Name, ShowHome);
        AddLine(list, app.About, Ink);
        AddLine(list, $"Made by {app.Maker}", Faded);
        AddLine(list, $"Opened {DescribeDays(app.DaysSinceOpened)}", Faded);
        AddLine(list, $"Installed {DescribeDays(app.DaysSinceInstalled)}", Faded);
        AddLine(list, $"{FormatGb(app.SizeGb)}", Faded);
        AddLine(list, $"Can: {app.CanDo}", Ink);
        list.AddChild(CreateButton("Remove app", "#c8505a", Colors.White, () => Tap(() => ConfirmRemove(app))));
    }

    private void ConfirmRemove(PhoneApp app)
    {
        var list = StartPage("Are you sure?", () => ShowApp(app));
        AddLine(list, $"Remove {app.Name} and everything in it?", Ink);
        list.AddChild(CreateButton("Remove", "#c8505a", Colors.White, () => Do(() => Help.Uninstall(app), ShowHome, "app_gone")));
        list.AddChild(CreateButton("Keep it", "#ffffff", Ink, () => Tap(() => ShowApp(app))));
    }

    private void ShowSettings()
    {
        var list = StartPage("Settings", ShowHome);
        AddRow(list, "Storage", $"{FormatGb(Help.FreeGb)} free", () => Tap(ShowStorage));
        AddRow(list, "Running now", "", () => Tap(ShowRunning));
        AddRow(list, "Display", "", () => Tap(ShowDisplay));
    }

    private void ShowStorage()
    {
        var list = StartPage("Storage", ShowSettings);
        AddLine(list, $"{FormatGb(Help.FreeGb)} free of {AppHelp.StorageGb:0} GB", Help.FreeGb < AppHelp.FreeGbNeeded ? new Color("#b8303c") : Ink);

        // The biggest first, just like on a real phone.
        var things = Help.Apps.Select(app => (app.Name, Size: app.SizeGb, Open: (Action)(() => ShowApp(app))))
            .Append(("Photo trash", Help.TrashGb, ShowPhotos))
            .Append(("Photos", Help.HasPhotos ? AppHelp.PhotosGb : 0, ShowPhotos))
            .OrderByDescending(t => t.Item2).Take(7);
        foreach (var (name, size, open) in things)
            AddRow(list, name, FormatGb(size), () => Tap(open));
    }

    private void ShowRunning()
    {
        var list = StartPage("Running now", ShowSettings);
        AddLine(list, "Tap an app to stop it.", Faded);
        foreach (var app in Help.Apps.Where(a => a.Load > 0).OrderBy(a => a.Name))
        {
            var row = AddRow(list, app.Name, Help.LoadOf(app) is > 0 and var load ? $"{load}%" : "stopped",
                () => Do(() => Help.Stop(app), ShowRunning, "app_gone"));
            if (Spots && Help.IsSuspect(app))
                AddTag(row, "?", new Vector2(ContentWidth - 112, 6));
        }
    }

    private void ShowDisplay()
    {
        var list = StartPage("Display", ShowSettings);
        AddStepper(list, "Text size", Help.TextSize, AppHelp.MaxTextSize, Help.SetTextSize,
            Spots && Help.TextSize != Help.WantedTextSize);
        AddStepper(list, "Brightness", Help.Brightness, AppHelp.MaxBrightness, Help.SetBrightness,
            Spots && Help.Brightness < AppHelp.BrightEnough);

        var sample = AddLine(list, "Dear all, there is cake.", Ink);
        sample.AddThemeFontSizeOverride("font_size", 16 * Help.TextSize);
    }

    private void ShowPhotos()
    {
        var list = StartPage("Photos", ShowHome);
        AddLine(list, Help.HasPhotos ? $"4 812 photos, {FormatGb(AppHelp.PhotosGb)}."
            : Help.ArePhotosOnStick ? "No photos here. They are all on the USB stick." : "No photos here. Not one.", Ink);
        AddLine(list, $"In the trash: {FormatGb(Help.TrashGb)}", Faded);

        if (Help.TrashGb > 0)
            list.AddChild(CreateButton("Empty the trash", "#5a7fc0", Colors.White, () => Do(Help.EmptyTrash, ShowPhotos, "page")));
        if (!Help.HasPhotos)
            return;

        // The button is there without a stick too, so the player sees what could have been done.
        var sticks = Session.Workshop.Accessories.GetCount(Accessory.UsbStick);
        var hasAdapter = Session.Workshop.Upgrades.Has(UpgradeType.UsbAdapter);
        var move = CreateButton("Move to a USB stick", _day.CanMovePhotos ? "#4a8a6a" : "#b9c0d4", _day.CanMovePhotos ? Colors.White : Faded, () => Tap(SuggestStick));
        move.Disabled = !_day.CanMovePhotos;
        list.AddChild(move);
        AddLine(list, !hasAdapter ? "Takes a USB adapter. The builders have one."
            : sticks == 0 ? "Out of USB sticks. Order more on the computer." : $"USB sticks left: {sticks}", Faded);
        list.AddChild(CreateButton("Delete photos", "#c8505a", Colors.White, () => Tap(ConfirmDeletePhotos)));
    }

    // Asking comes first, and the answer says if it's a good idea.
    private void ConfirmDeletePhotos()
    {
        _answerLabel.Text = $"\"{Help.PhotoOpinion}\"";
        var list = StartPage("Are you sure?", ShowPhotos);
        AddLine(list, "Delete all 4 812 photos? They can't be brought back.", Ink);
        list.AddChild(CreateButton("Delete them", "#c8505a", Colors.White, () => Do(Help.DeletePhotos, ShowPhotos, "app_gone")));
        list.AddChild(CreateButton("Keep them", "#ffffff", Ink, () => Tap(ShowPhotos)));
    }

    private void SuggestStick()
    {
        _answerLabel.Text = "\"On a stick? So I get to keep them all?\"";
        var list = StartPage("USB stick", ShowPhotos);
        AddLine(list, $"Copy 4 812 photos to a USB stick, so they don't fill up the {_shownJob!.Device.Model.Category.ToString().ToLowerInvariant()}?", Ink);
        AddLine(list, $"Takes {WorkDay.PhotoMinutes} minutes. The customer pays {AccessoryCatalog.Get(Accessory.UsbStick).Price} kr for the stick.", Faded);
        list.AddChild(CreateButton("Copy them", "#4a8a6a", Colors.White, () => Tap(StartCopying)));
        list.AddChild(CreateButton("Not now", "#ffffff", Ink, () => Tap(ShowPhotos)));
    }

    private void StartCopying()
    {
        _copyLeft = CopySeconds;
        _stick.Visible = true;
        var list = StartPage("Copying...", ShowPhotos);
        AddLine(list, "Don't pull out the stick.", Ink);
        var back = new ColorRect { Color = new Color("#b9c0d4"), CustomMinimumSize = new Vector2(ContentWidth, 24) };
        _copyBar = UiFactory.CreateRect(Vector2.Zero, new Vector2(0, 24), new Color("#4a8a6a"));
        back.AddChild(_copyBar);
        list.AddChild(back);
    }

    private void CopyPhotos(float delta)
    {
        _copyLeft -= delta;
        if (_copyLeft > 0)
        {
            // In steps, like a real one.
            _copyBar!.Size = new Vector2(Mathf.Floor((1 - _copyLeft / CopySeconds) * 20) / 20 * ContentWidth, 24);
            return;
        }

        _copyBar = null;
        _answerLabel.Text = _day.MovePhotos().Message;
        _showPage = ShowPhotos;
        Session.Sounds.Play("notice");
        ShowNow();
    }

    // --- Things on the screen ---

    /// <summary>A page with a title and a back button. Returns the list to fill.</summary>
    private VBoxContainer StartPage(string title, Action back)
    {
        _page.AddChild(UiFactory.CreateRect(Vector2.Zero, new Vector2(ScreenRect.Size.X, 46), new Color("#c9cfe0")));
        var backButton = CreateButton("<", "#c9cfe0", Ink, () => Tap(back));
        backButton.Position = new Vector2(4, 5);
        backButton.CustomMinimumSize = new Vector2(38, 36);
        _page.AddChild(backButton);
        AddText(_page, title, new Rect2(50, 8, ContentWidth - 42, 32), Ink);

        var list = new VBoxContainer { Position = new Vector2(10, 56), Size = new Vector2(ContentWidth, 0) };
        list.AddThemeConstantOverride("separation", 6);
        _page.AddChild(list);
        return list;
    }

    private Label AddLine(Container list, string text, Color color)
    {
        var label = CreateText(text, color);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(ContentWidth, 0);
        list.AddChild(label);
        return label;
    }

    private Button AddRow(Container list, string text, string value, Action onPressed)
    {
        var row = CreateButton(text, "#ffffff", Ink, onPressed);
        row.Alignment = HorizontalAlignment.Left;
        row.CustomMinimumSize = new Vector2(ContentWidth, _layout.RowHeight);
        list.AddChild(row);

        var label = AddText(row, value, new Rect2(ContentWidth - 142, (_layout.RowHeight - 34) / 2, 132, 34), Faded);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        return row;
    }

    private void AddStepper(Container list, string title, int value, int max, Action<int> set, bool isSuspect)
    {
        var heading = AddLine(list, title, Ink);
        if (isSuspect)
            AddTag(heading, "?", new Vector2(ContentWidth - 26, 4));

        var row = UiFactory.CreateRow(6);
        list.AddChild(row);
        row.AddChild(CreateStep("-", () => set(value - 1)));
        for (var i = 1; i <= max; i++)
            row.AddChild(new ColorRect
            {
                Color = i <= value ? new Color("#5a7fc0") : new Color("#b9c0d4"),
                CustomMinimumSize = new Vector2(24, 24),
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            });
        row.AddChild(CreateStep("+", () => set(value + 1)));
    }

    private Button CreateStep(string text, Action change)
    {
        var button = CreateButton(text, "#ffffff", Ink, () =>
        {
            change();
            Tap(ShowDisplay);
        });
        button.CustomMinimumSize = new Vector2(44, 44);
        return button;
    }

    private Button CreateButton(string text, string color, Color ink, Action onPressed)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, ClipText = true, CustomMinimumSize = new Vector2(0, 44) };
        var fill = new Color(color);
        foreach (var (state, shade) in new[] { ("normal", fill), ("disabled", fill), ("hover", fill.Darkened(0.07f)), ("pressed", fill.Darkened(0.18f)) })
        {
            var box = new StyleBoxFlat { BgColor = shade, ContentMarginLeft = 10, ContentMarginRight = 10 };
            box.SetCornerRadiusAll(4);
            button.AddThemeStyleboxOverride(state, box);
        }
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_disabled_color" })
            button.AddThemeColorOverride(state, ink);
        button.AddThemeFontSizeOverride("font_size", FontSizeOrNormal);
        button.Pressed += onPressed;
        return button;
    }

    private int FontSizeOrNormal => _shownJob is null ? 32 : FontSize;

    private Label CreateText(string text, Color color)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", FontSizeOrNormal);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("line_spacing", -4);
        return label;
    }

    private Label AddText(Control parent, string text, Rect2 place, Color color, bool centered = false)
    {
        var label = CreateText(text, color);
        label.ClipText = !centered || place.Size.Y < 40;
        label.AutowrapMode = label.ClipText ? TextServer.AutowrapMode.Off : TextServer.AutowrapMode.WordSmart;
        label.HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Position = place.Position;
        label.Size = place.Size;
        parent.AddChild(label);
        return label;
    }

    /// <summary>What experience, or the scanner, points at.</summary>
    private static void AddTag(Control parent, string text, Vector2 corner)
    {
        var tag = UiFactory.CreateRect(corner, new Vector2(24, 26), new Color("#e0a030"));
        var label = UiFactory.CreateLabel(text);
        label.AddThemeColorOverride("font_color", Colors.White);
        label.Position = new Vector2(7, -3);
        tag.AddChild(label);
        parent.AddChild(tag);
    }

    // A point and not a comma, no matter what language the computer has.
    private static string FormatGb(double size) => $"{Math.Max(0, size).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} GB";

    private static string DescribeDays(int days) => days switch
    {
        0 => "today",
        1 => "yesterday",
        < 60 => $"{days} days ago",
        < 365 => $"{days / 30} months ago",
        _ => "over a year ago"
    };
}
