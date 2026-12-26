using RepairGame.Core.Jobs;

namespace RepairGame.Core.Town;

/// <summary>
/// People who are only out and about, so the town isn't empty. They have nothing to say.
/// Nobody here has habits in <see cref="Townspeople"/>, so the same person is never in two places at once.
/// </summary>
public static class Passersby
{
    private const int CafeGuests = 2;
    private const int BarGuests = 2;
    private const int WalkersInRain = 2;

    // Yasmin has a story of her own, and Bengt and Sonja have stalls at the Christmas market.
    private static readonly string[] Busy = ["Yasmin", "Bengt", "Sonja"];

    private static readonly string[] Names = RepairJobGenerator.CustomerNames.Except(Townspeople.Names).Except(Busy).ToArray();

    public static IReadOnlyList<string> InCafe(int dayNumber, bool isEvening) =>
        Shuffled(dayNumber, isEvening).Take(CafeGuests).ToList();

    public static IReadOnlyList<string> InBar(int dayNumber) =>
        Shuffled(dayNumber, isEvening: true).Skip(CafeGuests).Take(BarGuests).ToList();

    /// <summary>Everybody else is outside. In the rain only a few of them are.</summary>
    public static IReadOnlyList<string> Outside(int dayNumber, bool isEvening)
    {
        var people = Shuffled(dayNumber, isEvening).Skip(CafeGuests + BarGuests);
        return (Weather.IsRainy(dayNumber) ? people.Take(WalkersInRain) : people.Skip(1)).ToList();
    }

    /// <summary>Somebody walks the dog along the lake, when it isn't raining. They are nowhere else then.</summary>
    public static string? WithDog(int dayNumber, bool isEvening) =>
        Weather.IsRainy(dayNumber) ? null : Shuffled(dayNumber, isEvening)[CafeGuests + BarGuests];

    // The same people all morning, and others in the evening.
    private static string[] Shuffled(int dayNumber, bool isEvening)
    {
        var names = Names.ToArray();
        new Random(dayNumber * 2 + (isEvening ? 1 : 0)).Shuffle(names);
        return names;
    }
}
