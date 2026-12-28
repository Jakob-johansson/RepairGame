using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

public partial class GameSession : Node
{
    private const string DialoguePath = "res://assets/dialogue/dialogue.json";
    private const string JournalPath = "res://assets/journal/journal.json";

    public static GameSession Instance { get; private set; } = null!;

    public float GameMinutesPerSecond { get; set; } = 1f;

    private readonly System.Random _random = new();
    private readonly PriceList _priceList = PriceList.Default();
    private RepairJobGenerator _generator = null!;
    // Hands are slower than a real repairer's, so a few screws would eat half the morning.
    private const float ClockSpeedAtBench = 0.4f;

    private float _minuteAccumulator;
    private readonly PauseMenu _menu = new();
    private int _lastBalance;

    public SoundPlayer Sounds { get; } = new();
    private readonly MusicPlayer _music = new();
    public NotesPanel Notes { get; } = new();
    private readonly PhonePanel _phone = new();
    private readonly NoticeStack _notices = new();
    private readonly CaptionLine _caption = new();
    private readonly HintMemory _hints = new();
    private string? _shownGoal;

    public Workshop Workshop { get; private set; } = null!;
    public WorkDay Day { get; private set; } = null!;
    public int DayNumber { get; private set; }

    /// <summary>News, like something ordered or sold. It shows up as a notice, and stays in the phone. For what happens in front of the player, see <see cref="Say"/>.</summary>
    public string Message
    {
        set
        {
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
    public void Say(string text) => _caption.Show(text);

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
            MoistureChance = 0.1,
            WhiteLieChance = 0.35
        };
        Dialogues = LoadData(DialoguePath, DialogueLibrary.FromJson, new DialogueLibrary([]));
        Journal = LoadData<IReadOnlyList<JournalPage>>(JournalPath, JournalPage.ListFromJson, []);

        BuildFade();
        AddChild(Sounds);
        AddChild(_music);
        AddChild(_notices);
        AddChild(_caption);
        AddChild(Notes);
        AddChild(_phone);
        AddChild(_menu);
        AddChild(new Gamepad());

        // The game is loaded before the title screen, which shows the day. Any scene can also be started on its own from Godot.
        LoadLastNight();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
            Quit();
        else if (what == NotificationApplicationFocusOut)
            LeaveWindow();
        else if (what == NotificationApplicationFocusIn)
            GameSettings.SetAway(false);
    }

    /// <summary>The player went to another program. The menu is only needed while the clock is going.</summary>
    private void LeaveWindow()
    {
        GameSettings.SetAway(true);
        if (GameSettings.PausesWhenAway && IsClockRunning && Day.HasOpened && !GetTree().Paused)
            _menu.Open();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (TryShortcut(@event))
            (GetTree().CurrentScene as TitleView)?.RefreshSettings();
        else if (@event.IsActionPressed("cancel") && !IsAtTitle && !IsTransitioning)
            _menu.Open();
        else if (@event.IsActionPressed("phone"))
            OpenPhone();
        else if (@event.IsActionPressed("notes"))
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

        if (goal is null && GameSettings.ShowsTips && _hints.TryShow(hint, DayNumber))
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

    /// <summary>The keys that work everywhere: sound and full screen.</summary>
    public bool TryShortcut(InputEvent @event)
    {
        if (@event.IsActionPressed("mute"))
            SwitchSound();
        else if (@event.IsActionPressed("fullscreen"))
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
        Say(GameSettings.IsMuted ? Keys.Fill("Sound off. Press {mute} to turn it on again.") : "Sound on.");
    }

    // One place that hears all money, so a new way to earn or spend never needs its own sound.
    private void PlayMoneySound()
    {
        var balance = Workshop.Wallet.Balance;
        if (balance != _lastBalance)
            Sounds.Play(balance > _lastBalance ? "coin" : "pay");

        _lastBalance = balance;
    }

    private bool IsClockRunning => !Day.IsOver && !IsAtTitle && !IsTransitioning && !IsClockPaused;

    public override void _Process(double delta)
    {
        PlayMoneySound();
        _music.Update(GetTree().CurrentScene, Day.IsOver, (float)delta);
        Sounds.SetRain(Weather.IsRainy(DayNumber), GetTree().CurrentScene is StreetView or ParkView);

        if (!IsClockRunning)
            return;

        var speed = OS.IsDebugBuild() && Input.IsActionPressed("fast_forward")
            ? GameMinutesPerSecond * 20
            : GameMinutesPerSecond;

        if (GetTree().CurrentScene is BenchView)
            speed *= ClockSpeedAtBench;

        _minuteAccumulator += (float)delta * speed * GameSettings.DayFactor;
        var minutes = (int)_minuteAccumulator;

        if (minutes > 0)
        {
            _minuteAccumulator -= minutes;
            var wasClosed = Day.IsClosed;
            var hadLateAd = Day.LateAd is not null;
            var wereHere = Day.Queue.ToHashSet();
            Day.Advance(minutes);
            if (Day.Queue.Any(customer => !wereHere.Contains(customer)))
                RingDoorBell();
            if (Day.LateAd is { } ad && !hadLateAd)
                AnnounceFind(ad);
            if (Day.IsClosed && !wasClosed)
                AnnounceClosing();
        }
    }

    // In the shop the bell rings when the player sees the door open, see ShopView. Everywhere else in the house this is how they know.
    private void RingDoorBell()
    {
        switch (GetTree().CurrentScene)
        {
            case BenchView:
                Sounds.Play("shop_door");
                break;
            case StorageView or ApartmentView:
                Sounds.Play("shop_door", -8); // through a wall
                break;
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
}
