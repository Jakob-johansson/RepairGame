using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Player;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

public partial class GameSession : Node
{
    public const string ShopScene = "res://scenes/shop_view.tscn";
    public const string StorageScene = "res://scenes/storage_view.tscn";
    public const string BenchScene = "res://scenes/bench_view.tscn";
    public const string TitleScene = "res://scenes/title_view.tscn";
    public const string ApartmentScene = "res://scenes/apartment_view.tscn";

    public const string TownScene = "res://scenes/town_view.tscn";
    public const string SuneScene = "res://scenes/sune_view.tscn";
    public const string MarketScene = "res://scenes/market_view.tscn";

    public const string CafeScene = "res://scenes/cafe_view.tscn";
    public const string BarScene = "res://scenes/bar_view.tscn";
    public const string LongTableScene = "res://scenes/long_table_view.tscn";
    public const string ParkScene = "res://scenes/park_view.tscn";

    private const string DialoguePath = "res://assets/dialogue/dialogue.json";
    private const string JournalPath = "res://assets/journal/journal.json";

    public const string FromShop = "from_shop";
    public const string FromStorage = "from_storage";
    public const string FromBench = "from_bench";
    public const string FromApartment = "from_apartment";
    public const string FromTown = "from_town";
    public const string FromAlley = "from_alley";
    public const string FromMarket = "from_market";

    public const string FromCafe = "from_cafe";
    public const string FromBar = "from_bar";
    public const string FromPark = "from_park";

    private const int StartingBalance = 1000;
    private const float FadeSeconds = 0.25f;
    private const float SleepFadeSeconds = 0.8f;

    public static GameSession Instance { get; private set; } = null!;

    public float GameMinutesPerSecond { get; set; } = 1f;

    private readonly System.Random _random = new();
    private readonly PriceList _priceList = PriceList.Default();
    private RepairJobGenerator _generator = null!;
    private float _minuteAccumulator;
    private ColorRect _fade = null!;
    private readonly PauseMenu _menu = new();
    private string _continueScene = ApartmentScene;
    private int _slot = 1;
    private int _lastBalance;

    // How a new game looked before its first day began.
    private SaveGame _firstMorning = null!;

    public SoundPlayer Sounds { get; } = new();
    public NotesPanel Notes { get; } = new();
    private readonly PhonePanel _phone = new();
    private readonly NoticeStack _notices = new();
    private readonly CaptionLine _caption = new();
    private readonly HintMemory _hints = new();
    private string _message = "";
    private string? _shownGoal;

    public Workshop Workshop { get; private set; } = null!;
    public WorkDay Day { get; private set; } = null!;
    public int DayNumber { get; private set; }
    public bool IsTransitioning { get; private set; }
    public string ArrivalPoint { get; private set; } = "";

    /// <summary>News, like something ordered or sold. It shows up as a notice, and stays in the phone. For what happens in front of the player, see <see cref="Say"/>.</summary>
    public string Message
    {
        get => _message;
        set
        {
            _message = value;
            if (value == "")
            {
                _caption.Clear();
                return;
            }

            _notices.Add(value);
            Sounds.PlayShyly("notice");
            Log(value);
        }
    }

    /// <summary>Something that happens right here, as text at the bottom of the screen. It isn't kept in the phone.</summary>
    public void Say(string text)
    {
        _message = text;
        _caption.Show(text);
    }

    /// <summary>Like <see cref="Say"/>, but important enough to be found in the phone afterwards.</summary>
    public void Announce(string text)
    {
        Say(text);
        Log(text);
    }

    /// <summary>What happened during the night, until the player has read it in the flat. Null on quiet mornings.</summary>
    public IReadOnlyList<NewsItem>? UnreadMorning { get; set; }

    /// <summary>True until the player looks at what the scanner app has found.</summary>
    public bool HasNewFind { get; set; }

    public bool IsCaptionShowing => _caption.IsShowing;

    private void Log(string text) =>
        MessageLog.Add(text, $"{Calendar.WeekdayOf(DayNumber)} {GameTime.Format(Day.CurrentTime)}");

    public MessageLog MessageLog { get; } = new();

    /// <summary>What the player could do in the room they are in, see <see cref="SetHint"/>.</summary>
    public string CurrentHint { get; private set; } = "";

    /// <summary>True until the player looks at the phone.</summary>
    public bool HasNewGoal { get; set; }

    public RepairJob? SelectedBenchJob { get; set; }

    /// <summary>How many pages of Dad's notebook the player has read.</summary>
    public int NotebookPagesRead { get; set; }

    public DialogueLibrary Dialogues { get; private set; } = null!;

    /// <summary>Dad's repair tips.</summary>
    public IReadOnlyList<JournalPage> Journal { get; private set; } = [];

    /// <summary>What the tutorial wants the player to do next, or null.</summary>
    public string? Goal => Tutorial.NextGoal(Day, Workshop, NotebookPagesRead, SeenDialogues);

    /// <summary>Ids of the dialogues the player has already had.</summary>
    public HashSet<string> SeenDialogues { get; } = new();

    /// <summary>The last customer who said something, so nobody repeats themselves on the same visit.</summary>
    public WaitingCustomer? LastTalkedTo { get; set; }

    private readonly HashSet<string> _talkedToToday = new();

    /// <summary>True while someone is talking, so nobody loses patience in the middle of a conversation.</summary>
    public bool IsClockPaused { get; set; }

    public override void _EnterTree()
    {
        Instance = this;

        // Before the first scene is built, so it gets the right colours.
        GameSettings.Load();
        ArtStyle.ApplyTheme();

        // Closing the window asks first, see _Notification.
        GetTree().AutoAcceptQuit = false;
    }

    public override void _Ready()
    {
        _generator = new RepairJobGenerator(_random, _priceList)
        {
            VagueChance = VagueCustomers,
            GuessChance = 0.4,
            AppHelpChance = 0.2,
            SeasonalChance = 0.3,
            MoistureChance = 0.1
        };
        Dialogues = LoadData(DialoguePath, DialogueLibrary.FromJson, new DialogueLibrary([]));
        Journal = LoadData<IReadOnlyList<JournalPage>>(JournalPath, JournalPage.ListFromJson, []);

        BuildFade();
        AddChild(Sounds);
        AddChild(_notices);
        AddChild(_caption);
        AddChild(Notes);
        AddChild(_phone);
        AddChild(_menu);

        // The game is loaded before the title screen, which shows the day. Any scene can also be started on its own from Godot.
        LoadLastNight();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
            Quit();
    }

    // --- Title screen and quitting ---

    /// <summary>True when there is a game to continue.</summary>
    public bool HasGame { get; private set; }

    /// <summary>Why the save couldn't be read, or empty.</summary>
    public string LoadProblem { get; private set; } = "";

    public bool IsAtTitle => GetTree().CurrentScene is TitleView;

    /// <summary>Goes back to the last time the player went to bed, in the game that was played last. Without any games it's a new one.</summary>
    private void LoadLastNight()
    {
        LoadProblem = "";
        HasGame = SaveFile.NewestFirst().Any(TryLoad);

        if (!HasGame)
            ResetGame(SaveFile.FirstEmpty() ?? 1, new PlayerProfile());
    }

    /// <summary>Starts the morning that was saved in one of the games.</summary>
    public void ContinueGame(int slot)
    {
        if (IsTransitioning)
            return;

        if (slot != _slot && !TryLoad(slot))
        {
            // Shows what went wrong, and whatever can still be played.
            var problem = LoadProblem;
            LoadLastNight();
            LoadProblem = problem;
            GetTree().ReloadCurrentScene();
            return;
        }

        Continue();
    }

    public void DeleteGame(int slot)
    {
        try
        {
            SaveFile.Delete(slot);
        }
        catch (System.Exception e)
        {
            GD.PushError($"Could not delete game {slot}: {e}");
        }

        LoadLastNight();
    }

    /// <summary>Starts the morning that was saved last.</summary>
    public void Continue()
    {
        HasGame = true;
        LoadProblem = "";
        ChangeScene(_continueScene, ArrivalPoint);
    }

    /// <summary>Starts from day 1 in an empty place. The first morning is saved at once, so the new character isn't lost.</summary>
    public void StartNewGame(int slot, PlayerProfile player)
    {
        if (IsTransitioning)
            return;

        ResetGame(slot, player);
        Continue();
        if (!TryWrite(_firstMorning))
            Announce("The game could not be saved! Your progress is only kept until you quit.");
    }

    /// <summary>Leaves the day as it is. Only sleeping saves, so the title screen shows last night's game again.</summary>
    public void GoToTitle() => ChangeScene(TitleScene, "");

    /// <summary>The window's X. The first time it only warns that today is lost, the second time it closes the game.</summary>
    private void Quit()
    {
        if (IsAtTitle || _menu.IsWarningAboutQuitting)
            GetTree().Quit();
        else
            _menu.OpenWithQuitWarning();
    }

    private void ResetGame(int slot, PlayerProfile player)
    {
        ClearGame();
        _slot = slot;
        Workshop = new Workshop(new Wallet(StartingBalance), _priceList) { Player = player };
        _lastBalance = Workshop.Wallet.Balance;
        _firstMorning = SaveGameMapper.Capture(Workshop, DayNumber, NotebookPagesRead, SeenDialogues);
        StartNextDay();
    }

    // Everything that isn't in the save has to be forgotten too, or it would follow along into another game.
    private void ClearGame()
    {
        DayNumber = 0;
        NotebookPagesRead = 0;
        SeenDialogues.Clear();
        SelectedBenchJob = null;
        LastTalkedTo = null;
        MessageLog.Clear();
        _notices.Clear();
        _caption.Clear();
        _hints.Clear();
        _shownGoal = null;
        _message = "";
        UnreadMorning = null;
        HasNewFind = false;
        _continueScene = ApartmentScene;
    }

    // Godot moves between buttons with Tab, so the phone has to take the key before them.
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, AltPressed: false, Keycode: Key.Tab } || GetTree().Paused || !CanTakeOutPhone)
            return;

        OpenPhone();
        GetViewport().SetInputAsHandled();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (TryShortcut(@event))
            (GetTree().CurrentScene as TitleView)?.RefreshSettings();
        else if (@event.IsActionPressed("cancel") && !IsAtTitle && !IsTransitioning)
            _menu.Open();
        else if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.N })
            OpenNotes();
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    /// <summary>Lets the notices that are showing now fade away.</summary>
    public void DismissNotices() => _notices.FadeAll();

    /// <summary>For panels with buttons in the top right corner.</summary>
    public bool HasNoticesAtBottom { set => _notices.IsAtBottom = value; }

    private bool CanTakeOutPhone => !IsAtTitle && !IsTransitioning && !IsClockPaused;

    public void OpenPhone()
    {
        if (CanTakeOutPhone)
            _phone.Open();
    }

    /// <summary>Opens the phone where the text of a notice can be found.</summary>
    public void OpenPhoneAt(bool messages)
    {
        if (!CanTakeOutPhone)
            return;

        if (messages)
            _phone.OpenMessages();
        else
            _phone.OpenTodo();
    }

    /// <summary>
    /// Called every frame by the room the player is in. Only what is new becomes a notice.
    /// A goal from the tutorial goes before the hint, and is shown once.
    /// </summary>
    /// <param name="canShowGoal">False where a notice would be in the way. Then the goal waits until the next room.</param>
    public void SetHint(string hint, bool canShowGoal = true)
    {
        // A goal stays when the player walks around, but a hint is only true in its own room.
        if (hint != CurrentHint && _shownGoal is null)
            _notices.FadeHint();
        CurrentHint = hint;
        if (IsTransitioning)
            return;

        var goal = Goal;
        if (canShowGoal && goal != _shownGoal)
        {
            _shownGoal = goal;
            _notices.FadeHint();
            HasNewGoal = goal is not null;
            if (goal is not null)
                _notices.Add($"Goal: {goal}", new Color("#ffc870"), isHint: true);
        }

        if (goal is null && _hints.TryShow(hint, DayNumber))
            _notices.Add(hint, new Color("#c8c0ea"), isHint: true);
    }

    public void OpenNotes()
    {
        // Not in the middle of a conversation, or on the title screen.
        if (IsAtTitle || IsTransitioning || IsClockPaused)
            return;

        var job = GetTree().CurrentScene is BenchView ? SelectedBenchJob : Day.NextCustomer?.Job ?? SelectedBenchJob;
        Notes.Open(job?.Device.Model);
    }

    /// <summary>The keys that work everywhere: F11 and M.</summary>
    public bool TryShortcut(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
            return false;

        if (key.Keycode == Key.M)
            SwitchSound();
        else if (key.Keycode == Key.F11)
            GameSettings.SetFullscreen(!GameSettings.IsFullscreen);
        else
            return false;

        return true;
    }

    // It's up to the player to find the fault, so some customers don't know what's wrong.
    private const double VagueCustomers = 0.4;

    private void SwitchSound()
    {
        GameSettings.SetMuted(!GameSettings.IsMuted);
        Say(GameSettings.IsMuted ? "Sound off. Press M to turn it on again." : "Sound on.");
    }

    // One place that hears all money, so a new way to earn or spend never needs its own sound.
    private void PlayMoneySound()
    {
        var balance = Workshop.Wallet.Balance;
        if (balance != _lastBalance)
            Sounds.Play(balance > _lastBalance ? "coin" : "pay");

        _lastBalance = balance;
    }

    public override void _Process(double delta)
    {
        PlayMoneySound();
        Sounds.SetRain(Weather.IsRainy(DayNumber), GetTree().CurrentScene is StreetView or ParkView);

        if (Day.IsOver || IsAtTitle || IsTransitioning || IsClockPaused)
            return;

        var speed = OS.IsDebugBuild() && Input.IsActionPressed("fast_forward")
            ? GameMinutesPerSecond * 20
            : GameMinutesPerSecond;

        _minuteAccumulator += (float)delta * speed;
        var minutes = (int)_minuteAccumulator;

        if (minutes > 0)
        {
            _minuteAccumulator -= minutes;
            var wasClosed = Day.IsClosed;
            var hadLateAd = Day.LateAd is not null;
            Day.Advance(minutes);
            if (Day.LateAd is { } ad && !hadLateAd)
                AnnounceFind(ad);
            if (Day.IsClosed && !wasClosed)
                AnnounceClosing();
        }
    }

    private void AnnounceFind(UsedAd ad)
    {
        HasNewFind = true;
        Sounds.Play("notice");
        Announce($"Your phone buzzes. The scanner found a {ad.Model.Name} for {ad.Price} kr!");
    }

    private void AnnounceClosing()
    {
        Sounds.Play("clock");
        var waiting = Day.Queue.Count + (Day.QuickFixJob is null ? 0 : 1);
        Announce("Five o'clock, the shop is closed. " + waiting switch
        {
            0 => "The evening is yours.",
            1 => "One customer is still waiting.",
            _ => $"{waiting} customers are still waiting."
        });
    }

    /// <param name="rent">What the landlord took during the night, if it was Sunday.</param>
    public void StartNextDay(RentResult? rent = null)
    {
        DayNumber++;
        Day = new WorkDay(DayNumber, Workshop, _generator, _random);
        _minuteAccumulator = 0;
        ArrivalPoint = "";
        _talkedToToday.Clear();
        _notices.Clear();

        var news = MorningNews.List(Day, Workshop, SeenDialogues, SmallSurprises.Find(Workshop, DayNumber)).ToList();
        if (rent is not null)
            news.Add(new NewsItem(NewsKind.Rent, rent.IsPaid
                ? $"The landlord collected {rent.Amount} kr in rent."
                : $"You couldn't pay the rent. You owe {Workshop.RentDebt} kr now, and can't buy upgrades until it's paid."));
        HasNewFind = Day.ScannerFinds.Count > 0;

        // A morning with news gets a paper of its own. The phone keeps it all for later.
        var text = MorningNews.Describe(news, DayNumber);
        // The radio alone only gets a paper when it knows something about tomorrow.
        var hasTip = TownDays.On(DayNumber + 1, Workshop) is not null;
        UnreadMorning = news.Any(n => n.Kind != NewsKind.Quiet && (n.Kind != NewsKind.Radio || hasTip)) ? news : null;
        if (UnreadMorning is null)
            Message = text;
        else
            Log(text);
    }

    /// <summary>
    /// What someone in town wants to say, or null if they have already talked to the player today.
    /// Getting a forgotten phone back is always worth another conversation.
    /// </summary>
    public Dialogue? FindTownDialogue(string person, TownPlace? place = null) =>
        ForgottenBox.IsReadyFor(Workshop, person) && Dialogues.HasMet(person, SeenDialogues)
            && Dialogues.FindUnlocked(person, DialogueMoment.Return, SeenDialogues) is { } thanks ? thanks
            : _talkedToToday.Add(person)
            ? Dialogues.FindSpecial(person, SeenDialogues) ?? Dialogues.FindForCustomer(
                person, DialogueMoment.Town, SeenDialogues, Workshop.Relationships.GetFriendship(person), DayNumber, place,
                Weather.IsRainy(DayNumber))
            : null;

    /// <summary>Dad's Sunday call, until somebody answers.</summary>
    public bool IsPhoneRinging => SundayCalls.IsTime(Day) && !_talkedToToday.Contains(SundayCalls.Caller);

    public Dialogue? AnswerPhone()
    {
        RememberTalkingToDad();
        return SundayCalls.Find(Dialogues, Day, SeenDialogues);
    }

    /// <summary>He only calls once in an evening, wherever the player answered.</summary>
    public void RememberTalkingToDad() => _talkedToToday.Add(SundayCalls.Caller);

    /// <summary>Turns the sign on the door. From now on time passes and customers come in.</summary>
    public void OpenShop()
    {
        if (Day.IsDayOff)
            Day.CancelDayOff(DayNumber);

        var ingasJob = IngaStory.ShouldVisit(Workshop, DayNumber, SeenDialogues)
            ? IngaStory.CreateJob(_priceList, Workshop.PriceMultiplier, SeenDialogues)
            : null;

        // One story at a time. Viggo can wait a day.
        var viggosJob = ingasJob is null && ViggoStory.ShouldVisit(Workshop, SeenDialogues)
            ? ViggoStory.CreateJob(_priceList, Workshop.PriceMultiplier)
            : null;

        var storyJob = ingasJob ?? viggosJob;
        if (storyJob is null && CustomerStories.Next(Workshop, DayNumber, SeenDialogues) is { } visit)
            storyJob = CustomerStories.CreateJob(visit, _priceList, Workshop.PriceMultiplier);

        Day.OpenShop(storyJob);
        _minuteAccumulator = 0;
        Say("You turn the sign on the door. The shop is open!");
    }

    /// <summary>Fades to black, saves, starts the next day and fades back in. The player stays in the apartment.</summary>
    public void Sleep()
    {
        if (IsTransitioning)
            return;

        IsTransitioning = true;

        var tween = CreateTween();
        tween.TweenProperty(_fade, "modulate:a", 1f, SleepFadeSeconds);
        tween.TweenCallback(Callable.From(SaveAndStartNextDay));
        tween.TweenInterval(0.5f);
        tween.TweenProperty(_fade, "modulate:a", 0f, SleepFadeSeconds);
        tween.TweenCallback(Callable.From(() => { IsTransitioning = false; }));
    }

    /// <summary>Fades to black and back, and then it's evening on a day off.</summary>
    public void RestUntilEvening()
    {
        if (IsTransitioning || !Day.CanRest)
            return;

        IsTransitioning = true;

        var tween = CreateTween();
        tween.TweenProperty(_fade, "modulate:a", 1f, SleepFadeSeconds);
        tween.TweenCallback(Callable.From(() =>
        {
            Day.RestUntilEvening();
            Say("You wake up with a book on your face. It's five o'clock, and the evening is all yours.");
        }));
        tween.TweenInterval(0.3f);
        tween.TweenProperty(_fade, "modulate:a", 0f, SleepFadeSeconds);
        tween.TweenCallback(Callable.From(() => { IsTransitioning = false; }));
    }

    public void ChangeScene(string scenePath, string arrivalPoint)
    {
        if (IsTransitioning)
            return;

        IsTransitioning = true;
        ArrivalPoint = arrivalPoint;
        if (SoundOfGoingTo(scenePath) is { } sound)
            Sounds.Play(sound);

        var tween = CreateTween();
        tween.TweenProperty(_fade, "modulate:a", 1f, FadeSeconds);
        tween.TweenCallback(Callable.From(() =>
        {
            GetTree().ChangeSceneToFile(scenePath);
            if (scenePath == TitleScene)
                LoadLastNight();
        }));
        tween.TweenProperty(_fade, "modulate:a", 0f, FadeSeconds);
        tween.TweenCallback(Callable.From(() => { IsTransitioning = false; }));
    }

    // Only real doors sound like doors. The steps are heard anyway.
    private string? SoundOfGoingTo(string scenePath)
    {
        var from = GetTree().CurrentScene;
        return scenePath switch
        {
            TitleScene => null,
            BenchScene => "pick_up",
            ShopScene when from is BenchView => "pick_up",
            ApartmentScene when from is StorageView => "stairs",
            StorageScene when from is ApartmentView => "stairs",
            ShopScene when from is TownView => "shop_door",
            TownScene when from is ShopView => "shop_door",
            TownScene or MarketScene or ParkScene when from is StreetView or ParkView => null,
            _ => "door"
        };
    }

    // The only place that saves. It's done before the new day starts. Loading then simply plays that morning again, with deliveries and customers.
    private void SaveAndStartNextDay()
    {
        // The rent is taken before saving, so loading can't take it twice.
        var rent = Rent.IsRentDay(DayNumber) ? Workshop.CollectRent() : null;

        TownProjects.PassNight(Workshop, DayNumber, SeenDialogues);
        Workshop.Diary.Write(Day, _talkedToToday);
        var saved = TryWrite(SaveGameMapper.Capture(Workshop, DayNumber, NotebookPagesRead, SeenDialogues));
        StartNextDay(rent);
        Sounds.Play("morning");

        if (!saved)
            Announce("The game could not be saved! Your progress is only kept until you quit.");
    }

    private bool TryWrite(SaveGame save)
    {
        try
        {
            SaveFile.Write(_slot, save);
            return true;
        }
        catch (System.Exception e)
        {
            GD.PushError($"Saving failed: {e}");
            return false;
        }
    }

    /// <summary>False if the save is broken. Then <see cref="LoadProblem"/> says what happened to it.</summary>
    private bool TryLoad(int slot)
    {
        ClearGame();
        _slot = slot;

        try
        {
            var save = SaveFile.Read(slot);
            Workshop = SaveGameMapper.RestoreWorkshop(save, _priceList);
            DayNumber = save.CompletedDays;
            NotebookPagesRead = save.NotebookPagesRead;
            SeenDialogues.UnionWith(save.SeenDialogues ?? []);
            _lastBalance = Workshop.Wallet.Balance;

            if (save.Day is { } day)
                ContinueDay(save, day);
            else
                StartNextDay();

            return true;
        }
        catch (System.Exception e)
        {
            GD.PushError($"Loading failed: {e}");
        }

        try
        {
            LoadProblem = $"One of your games could not be read. The file is kept as {SaveFile.SetAsideBroken(slot)}.";
        }
        catch (System.Exception e)
        {
            GD.PushError($"Could not set the broken save aside: {e}");
            LoadProblem = "One of your games could not be read, and the file could not be moved.";
        }

        return false;
    }

    // Older versions also saved in the middle of the day. Those saves still open where they left off.
    private void ContinueDay(SaveGame save, SavedDay day)
    {
        try
        {
            Day = new WorkDay(day, DayNumber + 1, Workshop, _generator, _random);
        }
        catch (System.Exception e)
        {
            // Better to lose half a day than the whole shop.
            GD.PushError($"The saved day could not be read, so it starts over: {e}");
            StartNextDay();
            return;
        }

        DayNumber++;
        _talkedToToday.UnionWith(day.TalkedToToday ?? []);
        LastTalkedTo = day.LastTalkedTo is { } place && place < Day.Queue.Count ? Day.Queue[place] : null;
        ArrivalPoint = save.ArrivalPoint ?? "";
        Say("Welcome back!");

        if (save.Scene is { } scene && ResourceLoader.Exists(scene))
            _continueScene = scene;
    }

    private static T LoadData<T>(string path, System.Func<string, T> read, T fallback)
    {
        try
        {
            return read(FileAccess.GetFileAsString(path));
        }
        catch (System.Exception e)
        {
            // The game still works without these texts, so a typo in the file shouldn't stop it.
            GD.PushError($"Could not read {path}: {e}");
            return fallback;
        }
    }

    private void BuildFade()
    {
        var layer = new CanvasLayer { Layer = 100 };
        AddChild(layer);

        _fade = new ColorRect
        {
            Color = Colors.Black,
            Modulate = new Color(1, 1, 1, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _fade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_fade);
    }
}
