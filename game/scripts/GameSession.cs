using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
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
    private int _lastBalance;

    public SoundPlayer Sounds { get; } = new();
    public NotesPanel Notes { get; } = new();

    public Workshop Workshop { get; private set; } = null!;
    public WorkDay Day { get; private set; } = null!;
    public int DayNumber { get; private set; }
    public bool IsTransitioning { get; private set; }
    public string ArrivalPoint { get; private set; } = "";
    public string Message { get; set; } = "";
    public RepairJob? SelectedBenchJob { get; set; }

    /// <summary>How many pages of Dad's notebook the player has read.</summary>
    public int NotebookPagesRead { get; set; }

    public DialogueLibrary Dialogues { get; private set; } = null!;

    /// <summary>Dad's repair tips.</summary>
    public IReadOnlyList<JournalPage> Journal { get; private set; } = [];

    /// <summary>The day whose summary has already been shown, so it only comes up by itself once.</summary>
    public int SummarySeenOnDay { get; set; }

    /// <summary>What the tutorial wants the player to do next, or null.</summary>
    public string? Goal => Tutorial.NextGoal(Day, Workshop, NotebookPagesRead, SeenDialogues);

    /// <summary>Ids of the dialogues the player has already had.</summary>
    public HashSet<string> SeenDialogues { get; } = new();

    /// <summary>The last customer who said something, so nobody repeats themselves on the same visit.</summary>
    public WaitingCustomer? LastTalkedTo { get; set; }

    private readonly HashSet<string> _talkedToToday = new();

    /// <summary>True while someone is talking, so nobody loses patience in the middle of a conversation.</summary>
    public bool IsClockPaused { get; set; }

    /// <summary>Who the player is talking to right now, or null. If the game is closed now, they start over next time.</summary>
    public string? TalkingTo { get; set; }

    public override void _EnterTree()
    {
        Instance = this;

        // Before the first scene is built, so it gets the right colours.
        GameSettings.Load();
        ArtStyle.ApplyTheme();

        // Closing the window saves first, see _Notification.
        GetTree().AutoAcceptQuit = false;
    }

    public override void _Ready()
    {
        _generator = new RepairJobGenerator(_random, _priceList);
        Dialogues = LoadData(DialoguePath, DialogueLibrary.FromJson, new DialogueLibrary([]));
        Journal = LoadData<IReadOnlyList<JournalPage>>(JournalPath, JournalPage.ListFromJson, []);

        BuildFade();
        AddChild(Sounds);
        AddChild(Notes);
        AddChild(_menu);

        // The game is loaded before the title screen, which shows the day. Any scene can also be started on its own from Godot.
        var loadProblem = "";
        HasGame = SaveFile.Exists && TryLoad(out loadProblem);
        LoadProblem = loadProblem;

        if (!HasGame)
            ResetGame();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
            SaveAndQuit();
    }

    // --- Title screen and quitting ---

    /// <summary>True when there is a game to continue.</summary>
    public bool HasGame { get; private set; }

    /// <summary>Why the save couldn't be read, or empty.</summary>
    public string LoadProblem { get; private set; } = "";

    private bool IsAtTitle => GetTree().CurrentScene is TitleView;

    /// <summary>Goes back to where the player was.</summary>
    public void Continue()
    {
        HasGame = true;
        LoadProblem = "";
        ChangeScene(_continueScene, ArrivalPoint);
    }

    public void StartNewGame()
    {
        if (IsTransitioning)
            return;

        try
        {
            SaveFile.SetAsideOld();
        }
        catch (System.Exception e)
        {
            GD.PushError($"Could not keep a copy of the old game: {e}");
        }

        ResetGame();
        Continue();
    }

    public void GoToTitle()
    {
        _continueScene = GetTree().CurrentScene?.SceneFilePath ?? ApartmentScene;
        ChangeScene(TitleScene, ArrivalPoint);
    }

    /// <summary>Saves and closes the game. If saving fails, the player decides what to do.</summary>
    public void SaveAndQuit()
    {
        if (IsAtTitle || TrySave())
            GetTree().Quit();
        else
            _menu.OpenWithSaveProblem();
    }

    private void ResetGame()
    {
        Workshop = new Workshop(new Wallet(StartingBalance), _priceList);
        DayNumber = 0;
        NotebookPagesRead = 0;
        SeenDialogues.Clear();
        SelectedBenchJob = null;
        LastTalkedTo = null;
        SummarySeenOnDay = 0;
        _lastBalance = Workshop.Wallet.Balance;
        _continueScene = ApartmentScene;
        StartNextDay();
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

    public void OpenNotes()
    {
        // Not in the middle of a conversation, or on the title screen.
        if (IsAtTitle || IsTransitioning || IsClockPaused)
            return;

        var job = GetTree().CurrentScene is BenchView ? SelectedBenchJob : Day.NextCustomer?.Job ?? SelectedBenchJob;
        Notes.Open(job?.Device.Model);
    }

    /// <summary>The keys that work everywhere: F2, F11 and M.</summary>
    public bool TryShortcut(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
            return false;

        if (key.Keycode == Key.F2)
            SwitchLook();
        else if (key.Keycode == Key.M)
            SwitchSound();
        else if (key.Keycode == Key.F11)
            GameSettings.SetFullscreen(!GameSettings.IsFullscreen);
        else
            return false;

        return true;
    }

    // The scene is built again in the other style. Nothing is lost, because the game itself lives here and not in the scene.
    public void SwitchLook()
    {
        if (IsTransitioning || IsClockPaused)
            return;

        ArtStyle.Toggle();
        Message = ArtStyle.IsModern ? "Evening style. Press F2 for the classic look." : "Classic look. Press F2 for the evening style.";
        GetTree().ReloadCurrentScene();
    }

    private void SwitchSound()
    {
        GameSettings.SetMuted(!GameSettings.IsMuted);
        Message = GameSettings.IsMuted ? "Sound off. Press M to turn it on again." : "Sound on.";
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
            Day.Advance(minutes);
        }
    }

    public void StartNextDay()
    {
        DayNumber++;
        Day = new WorkDay(DayNumber, Workshop, _generator, _random);
        _minuteAccumulator = 0;
        ArrivalPoint = "";
        _talkedToToday.Clear();

        Message = DayNumber == 1
            ? "Your first morning in the flat above Dad's shop. A/D to walk, E to interact, Esc for the menu."
            : DayNumber == MarketDistrict.OpensOnDay ? $"Good morning! The road to the market square is open. {DescribeDeliveries()}"
            : DayNumber == FixItFast.BuildsFromDay ? $"Good morning! Somebody is hammering at the end of the street. {DescribeDeliveries()}"
            : DayNumber == FixItFast.OpensOnDay ? $"Good morning! A trumpet woke you up. FixItFast opens today, at the end of the street. {DescribeDeliveries()}"
            : Day.IsDayOff ? $"Good morning! It's your day off. The sign stays on CLOSED. {DescribeDeliveries()}"
            : FixItFast.HasSale(DayNumber) && !FixItFast.HasTruce(Workshop) ? $"Good morning! It's Fast Thursday at FixItFast, so more people will compare prices. {DescribeDeliveries()}"
            : Weather.IsRainy(DayNumber) ? $"Good morning! It's raining, so it will be a slow day. {DescribeDeliveries()}"
            : $"Good morning! {DescribeDeliveries()}";

        if (LongTable.IsPlannedFor(Workshop, DayNumber, SeenDialogues))
            Message = "Good morning! Tonight is the night. After closing, people are coming to the shop.";

        var requests = Workshop.Bookings.Requests.Count();
        if (requests > 0)
            Message += requests == 1 ? " Somebody wants to book a time. See the computer." : $" {requests} people want to book a time. See the computer.";
    }

    /// <summary>What someone in town wants to say, or null if they have already talked to the player today.</summary>
    public Dialogue? FindTownDialogue(string person, TownPlace? place = null) =>
        _talkedToToday.Add(person)
            ? Dialogues.FindSpecial(person, SeenDialogues) ?? Dialogues.FindForCustomer(
                person, DialogueMoment.Town, SeenDialogues, Workshop.Relationships.GetFriendship(person), DayNumber, place)
            : null;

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

        Day.OpenShop(ingasJob ?? viggosJob);
        _minuteAccumulator = 0;
        Message = "You turn the sign on the door. The shop is open!";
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
            Message = "You wake up with a book on your face. It's five o'clock, and the evening is all yours.";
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
        Sounds.Play(scenePath == BenchScene ? "pick_up" : "door");

        var tween = CreateTween();
        tween.TweenProperty(_fade, "modulate:a", 1f, FadeSeconds);
        tween.TweenCallback(Callable.From(() =>
        {
            // Every door saves, so a crash or the stop button in Godot never costs more than a few minutes.
            if (scenePath != TitleScene)
                TrySaveIn(scenePath);

            GetTree().ChangeSceneToFile(scenePath);
        }));
        tween.TweenProperty(_fade, "modulate:a", 0f, FadeSeconds);
        tween.TweenCallback(Callable.From(() => { IsTransitioning = false; }));
    }

    // Saves before the new day starts. Loading then simply plays that morning again, with deliveries and customers.
    private void SaveAndStartNextDay()
    {
        // The rent is taken before saving, so loading can't take it twice.
        var rent = Rent.IsRentDay(DayNumber) ? Workshop.CollectRent() : null;

        var saved = TryWrite(SaveGameMapper.Capture(Workshop, DayNumber, NotebookPagesRead, SeenDialogues));
        StartNextDay();
        Sounds.Play("morning");

        if (rent is not null)
            Message += rent.IsPaid
                ? $" The landlord collected {rent.Amount} kr in rent."
                : $" You couldn't pay the rent. You owe {Workshop.RentDebt} kr now, and can't buy upgrades until it's paid.";

        if (!saved)
            Message = "The game could not be saved! Your progress is only kept until you quit.";
    }

    /// <summary>Saves the game as it is right now, in the middle of the day.</summary>
    public bool TrySave() => TrySaveIn(GetTree().CurrentScene?.SceneFilePath);

    private bool TrySaveIn(string? scene)
    {
        // A conversation that isn't finished starts over, so nobody forgets to say something important.
        var lastTalkedTo = TalkingTo is null ? LastTalkedTo : null;
        var talkedTo = _talkedToToday.Where(p => p != TalkingTo);

        return TryWrite(SaveGameMapper.Capture(Workshop, DayNumber - 1, NotebookPagesRead, SeenDialogues) with
        {
            Day = Day.Capture(lastTalkedTo, talkedTo),
            Scene = scene,
            ArrivalPoint = ArrivalPoint
        });
    }

    private static bool TryWrite(SaveGame save)
    {
        try
        {
            SaveFile.Write(save);
            return true;
        }
        catch (System.Exception e)
        {
            GD.PushError($"Saving failed: {e}");
            return false;
        }
    }

    private bool TryLoad(out string problem)
    {
        problem = "";

        try
        {
            var save = SaveFile.Read();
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
            SaveFile.SetAsideBroken();
            problem = "Your save could not be read, so a new game was started. The old file is kept as save.json.broken.";
        }
        catch (System.Exception e)
        {
            GD.PushError($"Could not set the broken save aside: {e}");
            problem = "Your save could not be read. Quit before sleeping, or it will be overwritten!";
        }

        return false;
    }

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
        Message = "Welcome back!";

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

    private string DescribeDeliveries()
    {
        if (Day.DeliveredThisMorning.Count == 0)
            return "No deliveries today.";

        var items = Day.DeliveredThisMorning
            .GroupBy(o => o.Part)
            .Select(g => $"{g.Sum(o => o.Quantity)}x {g.Key.DisplayName}");

        return $"Delivery in the storage room: {string.Join(", ", items)}";
    }
}