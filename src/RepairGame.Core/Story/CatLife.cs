using RepairGame.Core.Days;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

public enum CatPlace
{
    Park,
    Flat,
    Shop,
    Storage
}

/// <summary>
/// Where Golfen and Balder are during the day, and what the player thinks about it.
/// It follows from the day number and the clock, so it never has to be saved.
/// </summary>
public static class CatLife
{
    /// <summary>A cat stays in the same room for a while, or nobody would ever find it.</summary>
    public const int MinutesInOnePlace = 90;

    /// <summary>Something happens at night every third day.</summary>
    private const int DaysBetweenTricks = 3;

    /// <summary>Golfen wants to be where people are, and Balder wants to be where it's warm. With the shop closed they are at home.</summary>
    public static CatPlace PlaceOf(Cat cat, Workshop workshop, WorkDay day)
    {
        if (!cat.HasMovedIn)
            return CatPlace.Park;
        if (TownHours.CanGoOut(day))
            return CatPlace.Flat;

        var part = (day.CurrentTime - WorkDay.OpeningTime) / MinutesInOnePlace;
        var golfen = Roll(day.DayNumber, part, 1) switch
        {
            _ when part == 0 => CatPlace.Shop, // somebody has to open
            < 6 => CatPlace.Shop,
            < 8 => CatPlace.Storage,
            _ => CatPlace.Flat
        };
        if (cat == workshop.Golfen)
            return golfen;

        // There is only one box in the storage room.
        var isBoxFree = !workshop.Golfen.HasMovedIn || golfen != CatPlace.Storage;
        return Roll(day.DayNumber, part, 2) switch
        {
            < 4 => CatPlace.Shop,
            < 6 when isBoxFree => CatPlace.Storage,
            _ => CatPlace.Flat
        };
    }

    private static int Roll(int dayNumber, int part, int cat) => new Random(dayNumber * 1009 + part * 101 + cat * 13).Next(10);

    // --- What the player thinks ---

    private static readonly string[] GolfenPurrs =
    [
        "Golfen purrs like a broken fan. For once it doesn't need cleaning.",
        "Golfen rolls over and shows a spotted belly. It's a trap, and you fall for it.",
        "Golfen pushes a forehead into your hand, as if it was your idea.",
        "Golfen purrs before you have even started. That's what people call trust.",
        "You find a small screw in Golfen's fur. So that's where it went.",
        "Golfen follows your hand with both eyes, and then with both paws."
    ];

    private static readonly string[] BalderPurrs =
    [
        "Balder purrs so low that you feel it more than you hear it.",
        "Balder lets you scratch one ear. The other one has to be earned.",
        "Balder closes both yellow eyes, and for a moment the whole cat is gone.",
        "Balder is warm like a phone that has been charging all night.",
        "Balder leans on you, very slowly, until you are the one holding the cat up.",
        "You now have black fur on your sleeve. Balder has signed you."
    ];

    private static readonly string[] GolfenIsDone =
    [
        "Golfen has had enough for now, and has things to chase.",
        "Golfen looks at your hand, and then at your shoelaces. The shoelaces win.",
        "Golfen gives you a very soft bite. It means \"later\"."
    ];

    private static readonly string[] BalderIsDone =
    [
        "Balder opens one eye. That was enough for now.",
        "Balder looks at you until you take your hand back.",
        "Balder turns away. You can still look, if you're quiet."
    ];

    /// <summary>When it's petted. Something else is said later the same day.</summary>
    public static string Purr(Cat cat, WorkDay day) => Pick(cat, GolfenPurrs, BalderPurrs, day.DayNumber + day.CurrentTime / MinutesInOnePlace);

    /// <summary>When the player tries again right away.</summary>
    public static string HasHadEnough(Cat cat, int dayNumber) => Pick(cat, GolfenIsDone, BalderIsDone, dayNumber);

    private static string Pick(Cat cat, string[] golfen, string[] balder, int dayNumber) =>
        cat.Name == "Golfen" ? golfen[dayNumber % golfen.Length] : balder[dayNumber % balder.Length];

    // --- Seen from the CatCam ---

    private static readonly Dictionary<CatPlace, string[]> OnCamera = new()
    {
        [CatPlace.Park] = ["Counting ducks.", "Washing one paw, very slowly.", "Looking at something that isn't there.", "Waiting for somebody. Maybe you."],
        [CatPlace.Flat] = ["Asleep on your pillow. The other pillow is not good enough.", "Looking straight into the camera. How long has this been going on?",
            "Hunting a cable. The cable is winning.", "Alone in the flat, and very busy with nothing."],
        [CatPlace.Shop] = ["In the shop, watching you work. No comments so far.", "In the shop. The customers get looked at, one at a time.",
            "Sitting on your stool in the shop. It was warm."],
        [CatPlace.Storage] = ["Sitting in a box from Sparely. The part is on the floor.", "In the storage room. There is a noise behind the shelf, or there was.",
            "Asleep in a box in the storage room. Fragile, this side up."]
    };

    public static string Describe(Cat cat, Workshop workshop, WorkDay day)
    {
        var thoughts = OnCamera[PlaceOf(cat, workshop, day)];
        return thoughts[(day.DayNumber * 3 + day.CurrentTime / MinutesInOnePlace + (cat == workshop.Golfen ? 0 : 1)) % thoughts.Length];
    }

    // --- In the night ---

    private static readonly string[] GolfenNights =
    [
        "Golfen ran through the flat at four in the morning. There was no reason.",
        "Golfen has moved one of your socks to the stairs. You have stopped asking.",
        "Golfen sat on your chest until you woke up. The alarm clock is out of work.",
        "Something small rolled around on the floor all night. Golfen knows what it was, and where it is now."
    ];

    private static readonly string[] BalderNights =
    [
        "Balder slept on your face. You dreamed about a fur hat.",
        "Balder sat on the stairs in the dark, and you almost stepped on two yellow eyes.",
        "Balder has taken the pillow. You were allowed to keep the blanket.",
        "You woke up because somebody was looking at you. Balder says it was nothing."
    ];

    private static readonly string[] NightsTogether =
    [
        "Golfen and Balder had a meeting on your bed last night. You were in the way.",
        "There was a race on the stairs last night. Golfen won. Balder was never in a race, says Balder.",
        "Golfen and Balder slept in a pile. In the morning nobody knew whose tail it was."
    ];

    /// <summary>What the cats did while the player slept, or null. For the morning news.</summary>
    public static string? LastNight(Workshop workshop, int dayNumber)
    {
        string[] nights = [.. workshop.Golfen.HasMovedIn ? GolfenNights : [], .. workshop.Balder.HasMovedIn ? BalderNights : [],
            .. workshop is { Golfen.HasMovedIn: true, Balder.HasMovedIn: true } ? NightsTogether : []];
        var number = dayNumber / DaysBetweenTricks;
        return nights.Length == 0 || dayNumber % DaysBetweenTricks != 0 ? null : nights[number * 5 % nights.Length];
    }

    /// <summary>Everything that can be said about them, for the translation.</summary>
    public static IEnumerable<string> All =>
        [.. GolfenPurrs, .. BalderPurrs, .. GolfenIsDone, .. BalderIsDone, .. OnCamera.Values.SelectMany(t => t), .. GolfenNights, .. BalderNights, .. NightsTogether];
}
