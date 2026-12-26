using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Story;

/// <summary>One visit in somebody's life. The same id with "_pickup" is what they say when they get the device back.</summary>
/// <param name="FromDay">Not before this day.</param>
/// <param name="Keepsake">What they give the player when they come to get it.</param>
public record StoryVisit(
    string Id, string Person, int FromDay, string ModelId, ComponentType Part, string Complaint, FaultType Fault = FaultType.Broken,
    string? Keepsake = null)
{
    public string PickupId => PickupIdOf(Id);

    public static string PickupIdOf(string id) => $"{id}_pickup";
}

/// <summary>
/// Everyday customers whose lives go on, three visits each during the year. They come first in the morning, like Inga,
/// and what they say only belongs to these visits. On all other days they are just customers.
/// </summary>
public static class CustomerStories
{
    /// <summary>The player should have time to miss them.</summary>
    public const int DaysBetween = 3;

    public static IReadOnlyList<StoryVisit> All { get; } =
    [
        new("fatima_1", "Fatima", 13, "pomelo-x", ComponentType.Battery, "It died in the middle of chapter four."),
        new("amina_1", "Amina", 16, "qelvo-3", ComponentType.ChargingPort, "I soldered something onto it. It didn't like that."),
        new("nils_1", "Nils", 19, "qelvo-3", ComponentType.ChargingPort, "It fell into the watering can. The secret one.", FaultType.Corroded),
        new("maja_1", "Maja", 22, "pomelo-x", ComponentType.Screen, "I have an interview tomorrow, and I can't see the address."),
        new("goran_1", "Goran", 25, "qelvo-3", ComponentType.Battery, "It dies when my daughter calls. She calls from far away."),
        new("ellen_1", "Ellen", 27, "pomelo-x", ComponentType.Battery, "It died in the middle of my move."),
        new("fatima_2", "Fatima", 30, "pomelo-x", ComponentType.Screen, "I threw it at the ending."),
        new("nils_2", "Nils", 33, "qelvo-3", ComponentType.Battery, "It has to film a pumpkin all night. It gives up at three."),
        new("amina_2", "Amina", 36, "qelvo-3", ComponentType.Battery, "It's his heart. Don't laugh."),
        new("maja_2", "Maja", 38, "pomelo-x", ComponentType.ChargingPort, "They pulled the cable out of it. In nine minutes."),
        new("nils_3", "Nils", 41, "qelvo-3", ComponentType.Screen, "Somebody big sat on it. She weighs ninety kilos.", Keepsake: "pumpkin_seeds"),
        new("goran_2", "Goran", 43, "qelvo-3", ComponentType.ChargingPort, "I practise with it all day. Now it won't charge."),
        new("ellen_2", "Otto", 45, "qelvo-3", ComponentType.Screen, "I have to see the board. Don't ask which board."),
        new("fatima_3", "Fatima", 48, "pomelo-x", ComponentType.ChargingPort, "It's full of flour. I've been celebrating.", Keepsake: "novel"),
        new("amina_3", "Amina", 50, "qelvo-3", ComponentType.Battery, "He walks now. He needs more heart.", Keepsake: "small_robot"),
        new("goran_3", "Goran", 52, "qelvo-3", ComponentType.Battery, "It has to last for twenty-two hours. In the air.", Keepsake: "far_postcard"),
        new("maja_3", "Maja", 58, "pomelo-x", ComponentType.Screen, "One of my new customers bit it. He's a good boy."),
        new("ellen_3", "Ellen", 61, "pomelo-x", ComponentType.ChargingPort, "It hasn't been charged for a week. I haven't needed it.", Keepsake: "chess_piece"),
        new("oskar_1", "Oskar", 65, "pomelo-x", ComponentType.Battery, "It can't die now. Not this month. It just can't."),
        new("ines_1", "Ines", 69, "qelvo-3", ComponentType.Screen, "It fell off the bike. With me and all the letters."),
        new("oskar_2", "Oskar", 74, "pomelo-x", ComponentType.ChargingPort, "I tried to charge it with a spoon. I haven't slept."),
        new("ines_2", "Ines", 80, "qelvo-3", ComponentType.Battery, "It's too cold for it. It's too cold for me."),
        new("oskar_3", "Oskar", 87, "pomelo-x", ComponentType.Screen, "She can throw now! Isn't that great?", Keepsake: "first_shoe"),
        new("ines_3", "Ines", 93, "qelvo-3", ComponentType.ChargingPort, "I found the last one. I need the phone to call you all.", Keepsake: "lost_letter")
    ];

    public static StoryVisit? Find(string? id) => All.FirstOrDefault(v => v.Id == id);

    /// <summary>
    /// Whose turn it is this morning, or null. They come back every morning until the device is fixed,
    /// so a story can't be lost by turning somebody away.
    /// </summary>
    public static StoryVisit? Next(Workshop workshop, int dayNumber, IReadOnlySet<string> seen)
    {
        var left = All.Where(v => !workshop.FinishedVisits.Contains(v.Id)).ToList();
        if (workshop.RepairShelf.Any(d => d.Job.StoryId is not null))
            return null;

        // Somebody who has already told the beginning goes first.
        var visit = left.FirstOrDefault(v => seen.Contains(v.Id));
        if (visit is null && dayNumber < workshop.LastStoryDay + DaysBetween)
            return null;

        visit ??= left.FirstOrDefault();
        return visit is not null && visit.FromDay <= dayNumber
            && workshop.RepairShelf.All(d => d.Job.CustomerName != visit.Person)
            && workshop.Bookings.All.All(b => b.Job.CustomerName != visit.Person)
            && RepairServices.IsOffered(visit.Part, dayNumber, workshop) ? visit : null;
    }

    /// <summary>
    /// Who comes with a story soon, or null. They stay away as everyday customers until then,
    /// otherwise a full shelf would hold up their story for weeks.
    /// </summary>
    public static string? ComingSoon(Workshop workshop, int dayNumber) =>
        All.FirstOrDefault(v => !workshop.FinishedVisits.Contains(v.Id)) is { } next && next.FromDay <= dayNumber + DaysBetween ? next.Person : null;

    public static RepairJob CreateJob(StoryVisit visit, PriceList prices, double priceMultiplier)
    {
        var model = DeviceCatalog.Get(visit.ModelId);
        return new RepairJob(visit.Person, visit.Complaint, Device.CreateWithFault(model, visit.Part, visit.Fault),
            (int)Math.Round(prices.GetRepairPrice(model, visit.Part) * priceMultiplier)) { StoryId = visit.Id };
    }
}
