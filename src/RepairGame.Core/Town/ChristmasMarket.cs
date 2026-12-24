using RepairGame.Core.Days;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Town;

/// <summary>The last week of the year, on the market square. The player can buy a small present for the people they know.</summary>
public static class ChristmasMarket
{
    public const int FirstDayOfYear = Seasons.DaysPerYear - 6;
    public const int PresentPrice = 150;
    public const int Friendship = 2;

    private static readonly (string Person, string Present, string Reaction)[] Presents =
    [
        ("Grandma Inga", "A tin of buttons", "\"Buttons!\" says Inga. \"You remember what matters.\""),
        ("Agneta", "A very loud bell", "Agneta rings it once. Everybody in the street turns around. She is delighted."),
        ("Lisa", "An hour of silence, in a jar", "Lisa holds the jar to her ear. \"I'm opening this tonight.\""),
        ("Mehmet", "Strings for something", "\"How did you know?\" says Mehmet. You didn't."),
        ("Kevin", "A phone case made of rubber boots", "\"This is so ugly,\" says Kevin. \"I love it.\""),
        ("Emelie", "A wooden spoon with her name", "Emelie puts it in her hair, next to the pencil."),
        ("Ralf", "A record with a scratch", "\"Nobody else knows where the scratch should be,\" says Ralf."),
        ("Nilla", "A screwdriver, gift wrapped", "Nilla shakes it. \"Flathead,\" she says, before she has opened it."),
        ("Sune", "An umbrella", "Sune looks at it for a long time. \"Nobody has ever given me one.\"")
    ];

    public static bool IsSeason(int dayNumber) => Seasons.DayOfYear(dayNumber) >= FirstDayOfYear;

    public static bool IsOpen(WorkDay day) => IsSeason(day.DayNumber) && TownHours.CanGoOut(day);

    /// <summary>The ones the player knows, and what the stalls have for them.</summary>
    public static IReadOnlyList<(string Person, string Present)> For(Workshop workshop) => Presents
        .Where(p => workshop.Relationships.People.Contains(p.Person))
        .Select(p => (p.Person, p.Present))
        .ToList();

    // Once a year for everybody.
    private static string Id(string person, int dayNumber) => $"{Seasons.YearOf(dayNumber)}:{person}";

    public static bool HasGiven(Workshop workshop, string person, int dayNumber) => workshop.PresentsGiven.Contains(Id(person, dayNumber));

    public static bool CanGive(Workshop workshop, WorkDay day, string person) =>
        IsOpen(day) && For(workshop).Any(p => p.Person == person) && !HasGiven(workshop, person, day.DayNumber)
        && workshop.Wallet.CanAfford(PresentPrice);

    /// <returns>What they say when they open it.</returns>
    public static string Give(Workshop workshop, WorkDay day, string person)
    {
        if (!CanGive(workshop, day, person))
            throw new InvalidOperationException($"There is no present to give to {person}.");

        workshop.Wallet.Spend(PresentPrice);
        workshop.AddPresent(Id(person, day.DayNumber));
        workshop.Relationships.ChangeFriendship(person, Friendship);
        workshop.Diary.Remember($"Gave {person} a present.");
        return Presents.Single(p => p.Person == person).Reaction;
    }
}
