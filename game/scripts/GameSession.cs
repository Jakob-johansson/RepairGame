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

public partial class GameSession : Node
{
    public const string ShopScene = "res://scenes/shop_view.tscn";
    public const string StorageScene = "res://scenes/storage_view.tscn";
    public const string BenchScene = "res://scenes/bench_view.tscn";
    public const string ApartmentScene = "res://scenes/apartment_view.tscn";

    public const string TownScene = "res://scenes/town_view.tscn";
    public const string SuneScene = "res://scenes/sune_view.tscn";

    private const string DialoguePath = "res://assets/dialogue/dialogue.json";
    private const string JournalPath = "res://assets/journal/journal.json";

    public const string FromShop = "from_shop";
    public const string FromStorage = "from_storage";
    public const string FromBench = "from_bench";
    public const string FromApartment = "from_apartment";
    public const string FromTown = "from_town";
    public const string FromAlley = "from_alley";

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
    }

    public override void _Ready()
    {
        _generator = new RepairJobGenerator(_random, _priceList);
        Dialogues = LoadData(DialoguePath, DialogueLibrary.FromJson, new DialogueLibrary([]));
        Journal = LoadData<IReadOnlyList<JournalPage>>(JournalPath, JournalPage.ListFromJson, []);

        BuildFade();

        var loadProblem = "";
        if (!SaveFile.Exists || !TryLoad(out loadProblem))
            Workshop = new Workshop(new Wallet(StartingBalance), _priceList);

        StartNextDay();

        if (loadProblem != "")
            Message = loadProblem;
    }

    public override void _Process(double delta)
    {
        if (Day.IsOver || IsTransitioning || IsClockPaused)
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
            ? "Your first morning in the flat above Dad's shop. A/D to walk, E to interact, Esc to close."
            : $"Good morning! {DescribeDeliveries()}";
    }

    /// <summary>What someone in town wants to say, or null if they have already talked to the player today.</summary>
    public Dialogue? FindTownDialogue(string person) =>
        _talkedToToday.Add(person)
            ? Dialogues.FindForCustomer(
                person, DialogueMoment.Town, SeenDialogues, Workshop.Relationships.GetFriendship(person), DayNumber)
            : null;

    /// <summary>Turns the sign on the door. From now on time passes and customers come in.</summary>
    public void OpenShop()
    {
        var ingasJob = IngaStory.ShouldVisit(Workshop, DayNumber, SeenDialogues)
            ? IngaStory.CreateJob(_priceList, Workshop.PriceMultiplier, SeenDialogues)
            : null;

        Day.OpenShop(ingasJob);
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

    public void ChangeScene(string scenePath, string arrivalPoint)
    {
        if (IsTransitioning)
            return;

        IsTransitioning = true;
        ArrivalPoint = arrivalPoint;

        var tween = CreateTween();
        tween.TweenProperty(_fade, "modulate:a", 1f, FadeSeconds);
        tween.TweenCallback(Callable.From(() => { GetTree().ChangeSceneToFile(scenePath); }));
        tween.TweenProperty(_fade, "modulate:a", 0f, FadeSeconds);
        tween.TweenCallback(Callable.From(() => { IsTransitioning = false; }));
    }

    // Saves before the new day starts. Loading then simply plays that morning again,
    // with deliveries and customers, so the running day never has to be stored.
    private void SaveAndStartNextDay()
    {
        var saved = TrySave();
        StartNextDay();

        if (!saved)
            Message = "The game could not be saved! Your progress is only kept until you quit.";
    }

    private bool TrySave()
    {
        try
        {
            SaveFile.Write(SaveGameMapper.Capture(Workshop, DayNumber, NotebookPagesRead, SeenDialogues));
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