using RepairGame.Core.Days;

namespace RepairGame.Core.Town;

/// <summary>A note on the notice board in town.</summary>
public record Notice(string Title, string Text);

public static class NoticeBoard
{
    private static readonly Notice[] Everyday =
    [
        new("The cafe", "Open mornings and evenings. Ask Emelie for a thermos. A queue with coffee is a happy queue."),
        new("The cat by the lake", "He's called Biscuit. He belongs to nobody, and thinks everybody belongs to him."),
        new("Quiz night", "Every Friday evening at the bar. Three right wins 300 kr. No phones on the table."),
        new("The park", "The path along the lake is open. Please stop throwing phones in the fountain."),
        new("Flea market", "Every Saturday on the market square, at the end of the road. Bring cash and low expectations."),
        new("Lost", "Eleven very small screws. Sentimental value.")
    ];

    /// <summary>What's on the board today: Sune's ad, and two notes that change from day to day. FixItFast covers one of them when they have something to shout.</summary>
    public static IReadOnlyList<Notice> ForDay(int dayNumber) =>
    [
        new("Sune's Umbrellas", $"Open {SuneShop.DescribeOpenDays()}, evenings only. No refunds. No questions."),
        FixItFast.IsBuilding(dayNumber)
            ? new("FIXITFAST", $"Opening on {Calendar.WeekdayOf(FixItFast.OpensOnDay)}! Any repair in nine minutes. Free balloons.")
            : FixItFast.HasSale(dayNumber) ? new("FIXITFAST", "FAST THURSDAY! Even lower prices, today only. And every Thursday.")
            : Everyday[dayNumber % Everyday.Length],
        Everyday[(dayNumber + 1) % Everyday.Length]
    ];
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
