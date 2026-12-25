using System;
using System.Linq;
using Godot;
using RepairGame.Core.Apps;
using RepairGame.Core.Days;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

/// <summary>
/// The player's own phone, behind Tab. It starts on the home screen, where every app is an icon. The notes are an app too,
/// but <see cref="NotesPanel"/> draws them, because N opens them directly.
/// Lives in <see cref="GameSession"/> so it works everywhere, and pauses the game like the notes do.
/// </summary>
public partial class PhonePanel : CanvasLayer
{
    private const string Store = "AppShop";
    private const string Todo = "To do", MessagesApp = "Messages", Notes = "Notes", CalendarApp = "Calendar", Bank = "Bank", WeatherApp = "Weather";
    private const int AppsPerRow = 3;
    private const int OwnedFromStart = 7;
    private const float AppWidth = 112;
    private const int WeatherDays = 3;

    private PhoneCase _case = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Layer = 80;
        Visible = false;
        ProcessMode = ProcessModeEnum.Always;

        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        _case = new PhoneCase();
        _case.HomePressed += () => Tap(ShowHome);
        AddChild(_case);
    }

    // --- Opening and closing ---

    public void Open() => Open(ShowHome);
    public void OpenTodo() => Open(ShowTodo);
    public void OpenMessages() => Open(ShowMessages);

    private void Open(Action showPage)
    {
        Visible = true;
        GetTree().Paused = true;
        Session.Sounds.Play("click");
        _case.ShowTime();
        showPage();
        _case.SlideIn();
    }

    // Tab has to be caught before the buttons get it, because Godot uses it to move between them.
    public override void _Input(InputEvent @event)
    {
        if (!Visible || @event is not InputEventKey { Pressed: true, Echo: false, AltPressed: false, Keycode: Key.Tab })
            return;

        Close();
        GetViewport().SetInputAsHandled();
    }

    // The game is paused, so this is the only place that hears the keys.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        var key = @event is InputEventKey { Pressed: true, Echo: false } pressed ? pressed.Keycode : Key.None;
        if (key == Key.N)
            OpenNotes();
        else if (@event.IsActionPressed("cancel"))
            Close();
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    private void Close()
    {
        Visible = false;
        GetTree().Paused = false;
    }

    private void OpenNotes()
    {
        Close();
        Session.OpenNotes();
    }

    private static void Tap(Action showPage)
    {
        Session.Sounds.Play("click");
        showPage();
    }

    // --- Home screen ---

    private void ShowHome()
    {
        UiFactory.Clear(_case.Content);

        // The fourth row of apps needs the space of the weather.
        var installed = Session.Workshop.Apps.Installed;
        var weather = Skins.CreateText($"{DescribeWeather(Session.DayNumber)}, {Seasons.Of(Session.DayNumber).ToString().ToLowerInvariant()}", Skins.Dim);
        weather.HorizontalAlignment = HorizontalAlignment.Center;
        weather.Visible = installed.Count <= AppsPerRow * 3 - OwnedFromStart;
        _case.Content.AddChild(weather);

        // The most important thing, without opening anything.
        var now = Session.Goal ?? Session.CurrentHint;
        if (now != "")
            AddCard(_case.Content, now, Session.Goal is null ? "Right now" : "Your goal right now", isUrgent: Session.Goal is not null, maxLines: 2);
        Session.HasNewGoal = false;

        _case.Content.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });

        var apps = new GridContainer { Columns = AppsPerRow };
        apps.AddThemeConstantOverride("h_separation", 0);
        apps.AddThemeConstantOverride("v_separation", 0);
        _case.Content.AddChild(apps);

        var urgent = TodoList.For(Session.Day, Session.Workshop).Count(item => item.IsUrgent);
        AddApp(apps, Todo, ShowTodo, urgent);
        AddApp(apps, MessagesApp, ShowMessages, Session.MessageLog.UnreadCount);
        AddApp(apps, Notes, OpenNotes);
        AddApp(apps, CalendarApp, ShowCalendar);
        AddApp(apps, Bank, ShowBank);
        AddApp(apps, WeatherApp, ShowWeather);
        AddApp(apps, Store, ShowStore);
        foreach (var app in installed)
            AddApp(apps, AppShop.Get(app).Name, () => OpenOwnApp(app), app == OwnApp.Scanner && Session.HasNewFind ? 1 : 0);

        var keys = Skins.CreateText("Tab / Esc to close", Skins.Dim);
        keys.HorizontalAlignment = HorizontalAlignment.Center;
        _case.Content.AddChild(keys);
    }

    private static void AddApp(Container apps, string name, Action open, int count = 0)
    {
        // The whole square is the button, with the icon and the name on top of it.
        var button = new Button
        {
            Name = name,
            CustomMinimumSize = new Vector2(AppWidth, 80),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            FocusMode = Control.FocusModeEnum.None
        };
        button.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        button.AddThemeStyleboxOverride("hover", Skins.CreateBox("#ffffff18", 8));
        button.AddThemeStyleboxOverride("pressed", Skins.CreateBox("#ffffff30", 8));
        button.Pressed += () => Tap(open);
        apps.AddChild(button);

        button.AddChild(new AppIcon(name) { Position = new Vector2((AppWidth - AppIcon.TileSize) / 2, 0) });
        var label = Skins.CreateText(name, Skins.Bright);
        label.Position = new Vector2(0, 57);
        label.Size = new Vector2(AppWidth, 26);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        button.AddChild(label);

        if (count == 0)
            return;

        var badge = new PanelContainer { Position = new Vector2(72, -4), CustomMinimumSize = new Vector2(24, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        var red = Skins.CreateBox("#d8483e", 10);
        red.ContentMarginLeft = red.ContentMarginRight = 6;
        badge.AddThemeStyleboxOverride("panel", red);
        var number = Skins.CreateText(count > 9 ? "9+" : $"{count}", Colors.White);
        number.HorizontalAlignment = HorizontalAlignment.Center;
        badge.AddChild(number);
        button.AddChild(badge);
    }

    // --- Apps ---

    /// <returns>The list that the app fills. It scrolls when there is more than the screen has room for.</returns>
    private VBoxContainer StartApp(string name)
    {
        UiFactory.Clear(_case.Content);
        _case.Content.AddChild(PhoneCase.CreateAppBar(name));

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        _case.Content.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(list);
        return list;
    }

    private void ShowTodo()
    {
        var list = StartApp(Todo);
        Session.HasNewGoal = false;

        if (Session.Goal is { } goal)
            AddCard(list, goal, "Your goal right now", isUrgent: true);
        else if (Session.CurrentHint != "")
            AddCard(list, Session.CurrentHint, "Right now");

        var items = TodoList.For(Session.Day, Session.Workshop);
        foreach (var item in items)
            AddCard(list, item.Text, item.Detail, item.IsUrgent);

        if (items.Count == 0 && Session.Goal is null)
            AddCard(list, "Nothing promised to anybody.", "Enjoy it");
    }

    private void ShowMessages()
    {
        var list = StartApp(MessagesApp);
        Session.MessageLog.MarkAsRead();

        foreach (var message in Session.MessageLog.Messages)
            AddCard(list, message.Text, message.Time);
    }

    private void ShowCalendar()
    {
        var list = StartApp(CalendarApp);
        var workshop = Session.Workshop;

        for (var day = Session.DayNumber; day <= Session.DayNumber + WorkDay.MaxDaysAhead; day++)
        {
            var plans = workshop.RepairShelf.Where(d => d.PickupDay == day).Select(d => $"{d.Job.CustomerName} picks up at {GameTime.Format(d.PickupMinute)}")
                .Concat(workshop.Bookings.AcceptedOn(day).Select(b => $"{b.Job.CustomerName} comes in at {GameTime.Format(b.Minute)}"))
                .ToList();
            var isOff = workshop.DaysOff.Contains(day);
            if (isOff)
                plans.Insert(0, "Day off");
            if (Rent.IsRentDay(day))
                plans.Add("Rent");

            AddCard(list, plans.Count == 0 ? "-" : string.Join("\n", plans), Calendar.Describe(day, Session.DayNumber), isOff);
        }
    }

    private void ShowBank()
    {
        var list = StartApp(Bank);
        var workshop = Session.Workshop;
        AddCard(list, $"{workshop.Wallet.Balance} kr", "In the account", isUrgent: true);

        var report = Session.Day.Report;
        AddCard(list, $"{(report.Profit > 0 ? "+" : "")}{report.Profit} kr", "Today so far");
        AddCard(list, $"{Rent.WeeklyAmount(workshop.Upgrades)} kr", Rent.DaysUntilRent(Session.DayNumber) switch
        {
            0 => "Rent, tonight",
            1 => "Rent, tomorrow night",
            var days => $"Rent, in {days} days"
        });
        if (workshop.RentDebt > 0)
            AddCard(list, $"{workshop.RentDebt} kr", "You owe the landlord", isUrgent: true);
    }

    private void ShowWeather()
    {
        var list = StartApp(WeatherApp);
        for (var day = Session.DayNumber; day < Session.DayNumber + WeatherDays; day++)
            AddCard(list, DescribeWeather(day), Calendar.Describe(day, Session.DayNumber));
        list.AddChild(Skins.CreateText("Nobody knows more than that. Not even the app.", Skins.Dim, wraps: true));
    }

    private static string DescribeWeather(int day) => Weather.IsSnowy(day) ? "Snow" : Weather.IsRainy(day) ? "Rain" : "Clear";

    private static void AddCard(Container list, string text, string detail, bool isUrgent = false, int maxLines = -1)
    {
        var card = new PanelContainer();
        list.AddChild(card);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 0);
        card.AddChild(column);
        column.AddChild(Skins.CreateText(detail, Skins.Dim, wraps: true));
        var words = Skins.CreateText(text, isUrgent ? Skins.Gold : Skins.Bright, wraps: true);
        words.MaxLinesVisible = maxLines;
        words.TextOverrunBehavior = maxLines > 0 ? TextServer.OverrunBehavior.TrimEllipsis : TextServer.OverrunBehavior.NoTrimming;
        column.AddChild(words);
    }
}
