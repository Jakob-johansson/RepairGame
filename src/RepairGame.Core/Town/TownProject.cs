using RepairGame.Core.Shop;
using RepairGame.Core.Story;

namespace RepairGame.Core.Town;

/// <summary>Something the town wants, and that nobody can pay for alone. What it is stays in the street for good.</summary>
/// <param name="Id">Stable id, stored in saves.</param>
/// <param name="Text">What it says on the notice board while the money is being collected.</param>
/// <param name="News">The morning it's finished.</param>
/// <param name="FromDay">Nobody has thought of it before this.</param>
public record TownProject(string Id, string Name, string Text, string News, int Cost, int FromDay)
{
    /// <summary>What somebody says the first time the player goes there. The mast has none, because then the radio takes over.</summary>
    public string Dialogue => $"project_{Id}";
}

/// <summary>
/// The jar on the notice board. One project at a time, and the neighbours put in a little every day,
/// so it gets there in the end even without the player. The big part is up to whoever has the money.
/// </summary>
public static class TownProjects
{
    public const string Lights = "lights";
    public const string Fountain = "fountain";
    public const string Mast = "mast";
    public const string Boat = "boat";
    public const string Clock = "clock";

    /// <summary>What everybody else puts in every night, of the whole cost.</summary>
    public const double NeighboursShare = 0.01;

    public const int ReputationBonus = 6;
    public const string Keepsake = "town_plaque";

    public static IReadOnlyList<int> Gifts { get; } = [500, 5000];

    public static IReadOnlyList<TownProject> All { get; } =
    [
        new(Lights, "Lights across the street", "The street is dark after nine, and so are we. Lights, from your house to ours. Put something in the jar!",
            "They worked all night. There are lights across Main Street, and tonight they go on.", 15_000, 20),
        new(Fountain, "The fountain on the square", "It has been a flower pot since the pipes froze. We miss the sound. Kevin promises not to bathe in it.",
            "Water! There is water in the fountain on the market square, for the first time in years.", 35_000, 30),
        new(Mast, "A mast on the roof of the bar", "Eleven metres of steel, one long cable, and somebody who isn't afraid of heights. Ask Ralf what it's for.",
            "There is a mast on the roof of the bar. Ralf wants everybody there tonight.", 45_000, 1),
        new(Boat, "A boat on the lake", "One jetty, one boat, two oars. For everybody, and for nobody in a hurry.",
            "There is a small red boat on the lake this morning. It belongs to the whole street.", 75_000, 44),
        new(Clock, "The town clock", "It fell down before we were born. A new one, and this time somebody who can repair it lives next door.",
            "The town clock is up. It's three minutes slow, and everybody has already forgiven it.", 180_000, 58)
    ];

    public static TownProject Get(string id) => All.Single(p => p.Id == id);

    /// <summary>What the jar is for right now, or null. The mast goes first when somebody has asked for it, and what is in the other jar stays there.</summary>
    public static TownProject? Current(Workshop workshop, int dayNumber, IReadOnlySet<string> seen)
    {
        var open = All.Where(p => !IsBuilt(workshop, p.Id) && p.FromDay <= dayNumber).ToList();

        return (RadioStory.NeedsMast(seen) ? open.FirstOrDefault(p => p.Id == Mast) : null) ?? open.FirstOrDefault(p => p.Id != Mast);
    }

    public static bool IsBuilt(Workshop workshop, string id) => workshop.BuiltProjects.Contains(id);

    public static int Missing(Workshop workshop, TownProject project) => Math.Max(0, project.Cost - workshop.GetCollected(project.Id));

    public static bool CanGive(Workshop workshop, TownProject project, int amount) =>
        amount > 0 && Missing(workshop, project) > 0 && workshop.Wallet.CanAfford(Math.Min(amount, Missing(workshop, project)));

    /// <summary>Never takes more than what is missing.</summary>
    /// <returns>What went into the jar.</returns>
    public static int Give(Workshop workshop, TownProject project, int amount)
    {
        if (!CanGive(workshop, project, amount))
            throw new InvalidOperationException($"Cannot give {amount} kr to {project.Name}.");

        var gift = Math.Min(amount, Missing(workshop, project));
        workshop.Wallet.Spend(gift);
        workshop.Collect(project.Id, gift);
        workshop.Diary.Remember($"Put money in the jar for {char.ToLowerInvariant(project.Name[0])}{project.Name[1..]}.");
        return gift;
    }

    /// <summary>During the night a full jar turns into the real thing, and the neighbours put a little in the next one.</summary>
    /// <returns>What was finished tonight, or null.</returns>
    public static TownProject? PassNight(Workshop workshop, int dayNumber, IReadOnlySet<string> seen)
    {
        workshop.BuiltLastNight = null;
        if (Current(workshop, dayNumber, seen) is not { } project)
            return null;

        if (Missing(workshop, project) == 0)
        {
            workshop.FinishProject(project.Id);
            workshop.BuiltLastNight = project.Id;
            workshop.Reputation.RecordGoodDeed(ReputationBonus);
            workshop.Diary.Remember($"{project.Name}: it's really there.");
            if (All.All(p => IsBuilt(workshop, p.Id)))
                workshop.AddKeepsake(Keepsake);
            return project;
        }

        workshop.Collect(project.Id, Math.Min((int)(project.Cost * NeighboursShare), Missing(workshop, project)));
        return null;
    }
}
