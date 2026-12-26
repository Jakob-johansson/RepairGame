using RepairGame.Core.Days;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <summary>
/// The third chapter: the station that never went quiet. Everything follows from the dialogues the player has had,
/// and from whether the mast is up (see <see cref="TownProjects"/>). Spoilers are in docs/story-spoilers.md.
/// </summary>
public static class RadioStory
{
    public const int FromDay = 25;

    public const string FirstDialogue = "radio_same";
    public const string PlanDialogue = "radio_ralf";
    public const string OnAirDialogue = "radio_first";

    /// <summary>Everybody who has something that the station needs.</summary>
    public static IReadOnlyList<string> Helpers { get; } = ["Nilla", "Sune", "Mehmet", "Emelie", "Kevin", "Agneta"];
    public const int EnoughHelpers = 4;
    public const int ReputationBonus = 8;

    public static string HelpDialogue(string person) => $"radio_{person.ToLowerInvariant()}";

    /// <summary>The player has to have heard about both radios before it means anything that they play the same thing.</summary>
    public static bool CanListen(int dayNumber, IReadOnlySet<string> seen) =>
        dayNumber >= FromDay && seen.Contains("ralf_radio") && !seen.Contains(FirstDialogue);

    public static IReadOnlyList<string> Found(IReadOnlySet<string> seen) => Helpers.Where(p => seen.Contains(HelpDialogue(p))).ToList();

    public static bool IsCollecting(IReadOnlySet<string> seen) => seen.Contains(PlanDialogue) && Found(seen).Count < EnoughHelpers;

    public static bool NeedsMast(IReadOnlySet<string> seen) => seen.Contains(PlanDialogue) && Found(seen).Count >= EnoughHelpers;

    /// <summary>Everything is there, and all that is missing is somebody who dares to press the button. Waits until the player comes.</summary>
    public static bool IsReady(Workshop workshop, IReadOnlySet<string> seen) =>
        TownProjects.IsBuilt(workshop, TownProjects.Mast) && !IsOnAir(seen);

    public static bool IsOnAir(IReadOnlySet<string> seen) => seen.Contains(OnAirDialogue);

    /// <summary>The evening when the tape could finally stop.</summary>
    public static void GoOnAir(Workshop workshop)
    {
        workshop.AddKeepsake("old_tape");
        workshop.Reputation.RecordGoodDeed(ReputationBonus);
        workshop.Diary.Remember("Radio Main Street is on the air.");
    }

    /// <summary>What they say this morning. Something about tomorrow if something is going to happen, otherwise whatever they have.</summary>
    public static string? Program(int dayNumber, Workshop workshop, IReadOnlySet<string> seen)
    {
        if (!IsOnAir(seen))
            return null;

        var text = TownDays.On(dayNumber + 1, workshop) is { } tomorrow && Hints.TryGetValue(tomorrow.Id, out var hint) ? hint
            : Weather.IsRainy(dayNumber + 1) ? "Tomorrow it rains. Sune asks us to say that he has umbrellas. We asked him twice."
            : Chatter[dayNumber % Chatter.Length];
        return $"Radio Main Street: \"{text}\"";
    }

    private static readonly Dictionary<string, string> Hints = new()
    {
        ["photo_day"] = "Tomorrow is photo day at the school. Comb your hair, and hold on to your phone.",
        ["bus_tour"] = "A tour bus comes tomorrow. Smile, and hide the good chairs.",
        ["update_day"] = "There is an update tonight. Say goodbye to where your buttons are.",
        ["thunder"] = "Thunder tonight. Pull out the plugs. You won't, but we have said it now.",
        ["pay_day"] = "Pay day tomorrow! Be kind to somebody with a bill.",
        ["power_cut"] = "They're digging by the bus stop tomorrow. If it goes dark, it was them.",
        ["class_trip"] = "Class 3B is out walking tomorrow. If you own a window, wash it.",
        ["football"] = "The big match is tomorrow night. Charge everything. Charge your neighbour.",
        ["dog_show"] = "The dog show is tomorrow. Golfen and Balder have asked us not to talk about it.",
        ["old_treasures"] = "Read page four tomorrow. Something about old phones. We've seen the headline.",
        ["fancy_party"] = "A wedding tomorrow, up on the hill. We're not invited either.",
        ["exam_week"] = "Exams tomorrow. To all of you who are writing: save. Save now.",
        ["game_weekend"] = "Frog Racer comes out tomorrow. We have asked our boss for the day off. We don't have a boss.",
        ["cooking_show"] = "They cook from a tablet on TV tonight. Wash your hands first. Please.",
        ["beach_day"] = "Thirty degrees tomorrow. The lake is open. It always is.",
        ["concert"] = "The concert is tomorrow night. If you live by the lake, you're going too.",
        ["fog"] = "Fog tomorrow. Walk slowly, and say hello to the lamp posts.",
        ["ice_rink"] = "The ice rink opens tomorrow. Borrow a pillow."
    };

    private static readonly string[] Chatter =
    [
        "It's seven o'clock. Or close to it. Here is a song.",
        "Lost: one glove. Found: one glove. They are not the same colour.",
        "Emelie says the bread is ready. Emelie says it was ready before we said it.",
        "A listener asks if we take requests. We do. We have eleven records.",
        "The ducks have crossed the road. All of them. That was the news.",
        "Mehmet has chosen the next song. He has not told us why he's crying.",
        "Agneta has called in to say that she isn't calling in.",
        "Somebody on Main Street hums while they work. Keep going. It's nice.",
        "Kevin has learned the second chord. We'll let you know about the third.",
        "Today's word is patience. Ralf chose it. He has been waiting since 1994.",
        "Lisa's son is six today, and he would like you all to know that. Happy birthday!",
        "The weather: look out of the window. That was the weather.",
        "It's quiet in town today. We'll be quiet with you for a moment. ... There."
    ];
}
