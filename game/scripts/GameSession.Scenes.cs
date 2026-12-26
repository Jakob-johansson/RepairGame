using System;
using Godot;

/// <summary>All the places in the game, and the black that fades between them.</summary>
public partial class GameSession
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

    private const float FadeSeconds = 0.25f;
    private const float SleepFadeSeconds = 0.8f;

    private ColorRect _fade = null!;

    public bool IsTransitioning { get; private set; }
    public string ArrivalPoint { get; private set; } = "";

    public void ChangeScene(string scenePath, string arrivalPoint)
    {
        if (IsTransitioning)
            return;

        ArrivalPoint = arrivalPoint;
        if (SoundOfGoingTo(scenePath) is { } sound)
            Sounds.Play(sound);

        FadeThrough(FadeSeconds, 0, () =>
        {
            GetTree().ChangeSceneToFile(scenePath);
            if (scenePath == TitleScene)
                LoadLastNight();
        });
    }

    /// <summary>Saves and starts the next day while it's dark. The player stays in the apartment.</summary>
    public void Sleep()
    {
        if (!IsTransitioning)
            FadeThrough(SleepFadeSeconds, 0.5f, SaveAndStartNextDay);
    }

    /// <summary>When it's light again it's evening, on a day off.</summary>
    public void RestUntilEvening()
    {
        if (IsTransitioning || !Day.CanRest)
            return;

        FadeThrough(SleepFadeSeconds, 0.3f, () =>
        {
            Day.RestUntilEvening();
            Say("You wake up with a book on your face. It's five o'clock, and the evening is all yours.");
        });
    }

    /// <summary>Fades to black, does something that nobody should see, and fades back in.</summary>
    private void FadeThrough(float seconds, float secondsInTheDark, Action whileDark)
    {
        IsTransitioning = true;
        var tween = CreateTween();
        tween.TweenProperty(_fade, "modulate:a", 1f, seconds);
        tween.TweenCallback(Callable.From(whileDark));
        if (secondsInTheDark > 0)
            tween.TweenInterval(secondsInTheDark);
        tween.TweenProperty(_fade, "modulate:a", 0f, seconds);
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
