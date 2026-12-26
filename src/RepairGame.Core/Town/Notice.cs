using RepairGame.Core.Days;

namespace RepairGame.Core.Town;

/// <summary>A note on the notice board in town.</summary>
public record Notice(string Title, string Text);

public static class NoticeBoard
{
    private static readonly Notice Cats =
        new("The cats by the lake", "They're called Golfen and Balder. They belong to nobody, and think everybody belongs to them.");

    private static readonly Notice CatsAtHome =
        new("The cats by the lake", "Has anybody seen Golfen and Balder? The ducks say that they have moved. The ducks are relieved.");

    private static readonly Notice[] Everyday =
    [
        new("The cafe", "Open mornings and evenings. Ask Emelie for a thermos. A queue with coffee is a happy queue."),
        Cats,
        new("Quiz night", "Every Friday evening at the bar. Three right wins 300 kr. No phones on the table."),
        new("The park", "The path along the lake is open. Please stop throwing phones in the fountain."),
        new("Flea market", "Every Saturday on the market square, at the end of the road. Bring cash and low expectations."),
        new("Lost", "Eleven very small screws. Sentimental value.")
    ];

    /// <summary>What's on the board today: Sune's ad, and two notes that change from day to day. FixItFast covers one of them when they have something to shout.</summary>
    /// <param name="areCatsHome">Both cats live with the player now, so nobody sees them by the lake.</param>
    public static IReadOnlyList<Notice> ForDay(int dayNumber, bool areCatsHome = false) =>
        NotesOn(dayNumber).Select(n => areCatsHome && n == Cats ? CatsAtHome : n).ToList();

    private static IEnumerable<Notice> NotesOn(int dayNumber) =>
    [
        new("Sune's Umbrellas", $"Open {SuneShop.DescribeOpenDays()}, evenings only. No refunds. No questions."),
        FixItFast.IsBuilding(dayNumber)
            ? new("FIXITFAST", $"Opening on {Calendar.WeekdayOf(FixItFast.OpensOnDay)}! Any repair in nine minutes. Free balloons.")
            : FixItFast.HasSale(dayNumber) ? new("FIXITFAST", "FAST THURSDAY! Even lower prices, today only. And every Thursday.")
            : Everyday[dayNumber % Everyday.Length],
        ChristmasMarket.IsSeason(dayNumber)
            ? new("Christmas market", "On the square, mornings and evenings. Small presents for people who already have a phone.")
            : dayNumber % 2 == 0 ? InSeason(Seasons.Of(dayNumber))[dayNumber / 2 % 3]
            : Everyday[(dayNumber + 1) % Everyday.Length]
    ];

    // Small things that happen in town, so the board is worth reading all year.
    private static Notice[] InSeason(Season season) => season switch
    {
        Season.Spring =>
        [
            new("Spring cleaning", "The whole street is throwing things out. Please don't throw out Bengt again."),
            new("Found", "One mitten, by the lake. Looking for the other one, and for the owner. In that order."),
            new("The ducks are back", "They remember who fed them. Walk calmly.")
        ],
        Season.Summer =>
        [
            new("Music in the park", "Kevin and a guitar, as soon as he has learned the second chord."),
            new("Lost", "A phone, on the beach. Call it, and dig where it buzzes."),
            new("New at the cafe", "Iced coffee. It's coffee that has been forgotten, but on purpose.")
        ],
        Season.Autumn =>
        [
            new("The pumpkin contest", "Closed. Everybody lost to Nils, again. He won't say what he waters them with."),
            new("Umbrellas", "Found: nine. Sune says they aren't his. He counted them twice."),
            new("Leaves", "Free. Take as many as you want. Please.")
        ],
        _ =>
        [
            new("Ice on the lake", "Not yet. We'll tell you. No, Kevin, not yet."),
            new("Sand for the pavement", "Take a bucket by the bus stop. Your screen will thank you."),
            new("Choir practice", "Every evening, whether you like it or not.")
        ]
    };
}

/// <summary>Sune's little shop in the alley. The umbrellas are only a front.</summary>
public static class SuneShop
{
    public const string OwnerName = "Sune";

    /// <summary>After this he trusts the player enough to sell phones.</summary>
    public const string MeetingDialogue = "sune_first_meeting";

    // Dad used to come here on Thursdays.
    private static readonly DayOfWeek[] OpenDays = [DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday];

    public static bool IsOpen(WorkDay day) =>
        TownHours.IsEvening(day) && OpenDays.Contains(Calendar.WeekdayOf(day.DayNumber));

    public static string DescribeOpenDays() =>
        $"{string.Join(", ", OpenDays[..^1])} and {OpenDays[^1]}";
}
