namespace RepairGame.Core.Apps;

/// <summary>Makes up what is on a customer's phone. All apps are fictional.</summary>
public class AppHelpGenerator(Random random)
{
    private static readonly Dictionary<AppProblem, string[]> Complaints = new()
    {
        [AppProblem.Slow] = ["It's so slow. I press, and then I wait.", "It takes a coffee break every time I touch it."],
        [AppProblem.StrangeAds] = ["Strange ads pop up all the time.", "It says I won a toaster. Every ten minutes."],
        [AppProblem.HardToRead] = ["I can't read anything on it.", "My eyes give up on this screen."]
    };

    // Apps that people really use. The big one is there to be tempting.
    private static readonly (string Name, string About, string Maker, double SizeGb, string CanDo)[] Everyday =
    [
        ("Blab", "Chat with friends.", "Blab Inc", 4.8, "Read contacts"),
        ("Banko", "Your money.", "Banko Bank", 0.3, "Send notices"),
        ("Wayo", "Maps and buses.", "Wayo Maps", 1.4, "See where you are"),
        ("Tunes", "Music everywhere.", "Tunehouse", 2.1, "Play sound"),
        ("Soupy", "Recipes, mostly soup.", "Soupy Kitchen", 0.4, "Send notices"),
        ("Cloudy", "Will it rain?", "Cloudy Weather", 0.2, "See where you are"),
        ("Stepster", "Counts your steps.", "Stepster", 0.3, "Count steps"),
        ("Meowbox", "Cats. Only cats.", "Meow Media", 0.9, "Send notices")
    ];

    private static readonly (string Name, string About, string Maker)[] Games =
    [
        ("Farmly", "Grow turnips with friends.", "Turnip Games"),
        ("Kartoo", "Racing with shopping carts.", "Cart Blanche"),
        ("Blockbop", "Blocks fall. You bop.", "Bop Studio")
    ];

    // They promise something small, and ask for far too much.
    private static readonly (string Name, string About, string Maker)[] Shady =
    [
        ("Torch+", "A flashlight.", "Glowworks"),
        ("SpeedUp", "Makes everything 900% faster.", "Zoomsoft"),
        ("WallPop", "Free wallpapers.", "Popwall Media"),
        ("CoinRain", "Get rich by tapping.", "Rainmakers")
    ];

    private const string ShadyCanDo = "Read contacts, show things on top of other apps";

    public (string Complaint, AppHelp Help) Generate()
    {
        var problem = Enum.GetValues<AppProblem>()[random.Next(3)];
        var complaint = Complaints[problem][random.Next(2)];

        return (complaint, problem switch
        {
            AppProblem.Slow => random.Next(2) == 0 ? CreateFullPhone() : CreateStuckApp(),
            AppProblem.StrangeAds => CreateAds(),
            _ => random.Next(3) == 0 ? CreateDarkScreen() : CreateOddText()
        });
    }

    // The trash is not enough on its own, and neither is the old game.
    internal AppHelp CreateFullPhone()
    {
        var apps = PickEveryday(5, mustHave: "Blab");
        apps.Add(CreateGame(sizeGb: 4 + random.Next(5) * 0.3, daysSinceOpened: random.Next(120, 400)));
        return new AppHelp(AppProblem.Slow, Shuffle(apps), freeGb: 0.4, trashGb: 2 + random.Next(6) * 0.2);
    }

    internal AppHelp CreateStuckApp()
    {
        var apps = PickEveryday(6);
        apps[0] = apps[0] with { Load = random.Next(78, 96) };
        return new AppHelp(AppProblem.Slow, Shuffle(apps), freeGb: 14);
    }

    // A game that is just as new as the bad app, so the date alone isn't proof.
    internal AppHelp CreateAds()
    {
        var apps = PickEveryday(5);
        apps.Add(CreateGame(sizeGb: 1.1, daysSinceOpened: 0) with { DaysSinceInstalled = random.Next(2, 7) });
        var (name, about, maker) = Shady[random.Next(Shady.Length)];
        apps.Add(new PhoneApp(name, about, maker, 0.1, random.Next(1, 4), random.Next(4, 8), ShadyCanDo, random.Next(4, 12), IsShady: true));
        return new AppHelp(AppProblem.StrangeAds, Shuffle(apps), freeGb: 14);
    }

    internal AppHelp CreateOddText()
    {
        var isHuge = random.Next(3) == 0;
        return new AppHelp(AppProblem.HardToRead, PickEveryday(6), freeGb: 14,
            textSize: isHuge ? AppHelp.MaxTextSize : 1, wantedTextSize: isHuge ? 2 : random.Next(2, 4));
    }

    internal AppHelp CreateDarkScreen() =>
        new(AppProblem.HardToRead, PickEveryday(6), freeGb: 14, brightness: 1);

    private PhoneApp CreateGame(double sizeGb, int daysSinceOpened)
    {
        var (name, about, maker) = Games[random.Next(Games.Length)];
        return new PhoneApp(name, about, maker, sizeGb, daysSinceOpened, daysSinceOpened + random.Next(5, 60), "Send notices", 0);
    }

    private List<PhoneApp> PickEveryday(int count, string? mustHave = null) => Everyday
        .OrderByDescending(a => a.Name == mustHave).ThenBy(_ => random.Next()).Take(count)
        .Select(a => new PhoneApp(a.Name, a.About, a.Maker, a.SizeGb, random.Next(0, 9), random.Next(90, 700), a.CanDo, random.Next(1, 7)))
        .ToList();

    private List<PhoneApp> Shuffle(List<PhoneApp> apps) => apps.OrderBy(_ => random.Next()).ToList();
}
