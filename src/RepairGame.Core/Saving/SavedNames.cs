namespace RepairGame.Core.Saving;

/// <summary>People who have got another name since the game was saved.</summary>
internal static class SavedNames
{
    private static readonly IReadOnlyDictionary<string, string> NewNames = new Dictionary<string, string> { ["Axel"] = "Elliot" };

    /// <summary>Only the people in town. The player keeps the name they chose, whatever it is.</summary>
    public static SaveGame Renew(SaveGame save) => save with
    {
        RepairShelf = save.RepairShelf.Select(j => j with { CustomerName = Renew(j.CustomerName) }).ToList(),
        Bookings = save.Bookings?.Select(b => b with { CustomerName = Renew(b.CustomerName) }).ToList(),
        TownJobs = save.TownJobs?.Select(j => j with { Person = Renew(j.Person) }).ToList(),
        Relationships = save.Relationships?.Select(r => r with { Person = Renew(r.Person) }).ToList(),
        Customers = save.Customers?.Select(c => c with { Name = Renew(c.Name) }).ToList()
    };

    private static string Renew(string name) => NewNames.GetValueOrDefault(name, name);
}
