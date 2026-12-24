using RepairGame.Core.Days;

namespace RepairGame.Core.Town;

/// <summary>A note on the notice board in town.</summary>
public record Notice(string Title, string Text);

public static class NoticeBoard
{
    private static readonly Notice[] Everyday =
    [
        new("The cafe", "Opening soon! The oven has arrived. The person who knows how to install it has not."),
        new("Lost", "One grey cat, answers to Biscuit. Or doesn't. He's a cat."),
        new("Music quiz", "Every Friday at the cafe, as soon as there is a cafe."),
        new("The park", "Closed while we fix the fountain. Please stop throwing phones in it."),
        new("Wanted", "A cheap phone for my son. It only has to survive until he's twelve. - Lisa")
    ];

    /// <summary>What's on the board today: Sune's ad, and two notes that change from day to day.</summary>
    public static IReadOnlyList<Notice> ForDay(int dayNumber) =>
    [
        new("Sune's Umbrellas", $"Open {SuneShop.DescribeOpenDays()}, evenings only. No refunds. No questions."),
        Everyday[dayNumber % Everyday.Length],
        Everyday[(dayNumber + 1) % Everyday.Length]
    ];
}

/// <summary>Sune's little shop in the alley. The umbrellas are only a front.</summary>
public static class SuneShop
{
    public const string OwnerName = "Sune";

    // Dad used to come here on Thursdays.
    private static readonly DayOfWeek[] OpenDays = [DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday];

    public static bool IsOpen(WorkDay day) =>
        TownHours.IsEvening(day) && OpenDays.Contains(Calendar.WeekdayOf(day.DayNumber));

    public static string DescribeOpenDays() =>
        $"{string.Join(", ", OpenDays[..^1])} and {OpenDays[^1]}";
}
