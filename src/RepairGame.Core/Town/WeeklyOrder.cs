using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Town;

/// <summary>A bigger job for somebody in town: several devices at once, and a week to do it.</summary>
/// <param name="Id">Stable id, stored in saves.</param>
/// <param name="Sender">Short, because it stands on the ticket at the bench.</param>
/// <param name="Keepsake">What the player gets on top of the money, see <see cref="Keepsakes"/>.</param>
public record WeeklyOrder(
    string Id, string Sender, string Title, string Text, string Thanks, string ModelId, int Count, string Keepsake,
    UpgradeType? Needs = null, Season? Season = null)
{
    public DeviceModel Model => DeviceCatalog.Get(ModelId);
}

/// <summary>An order the player has said yes to. The devices are on the bench until they are handed over.</summary>
public class ActiveOrder(WeeklyOrder order, int dueDay, IReadOnlyList<RepairJob> jobs)
{
    public WeeklyOrder Order { get; } = order;

    /// <summary>The last day they can be handed over.</summary>
    public int DueDay { get; } = dueDay;
    public IReadOnlyList<RepairJob> Jobs { get; } = jobs;
    public int Pay => Jobs.Sum(j => j.Price);
    public int DoneCount => Jobs.Count(j => j.IsDone);
    public bool IsDone => DoneCount == Jobs.Count;
}

/// <summary>
/// The big orders on the notice board, one a week from the second week on. Saying no costs nothing,
/// and whoever runs out of time is paid for what is done.
/// </summary>
public static class WeeklyOrders
{
    public const int FromDay = 8;
    public const int DaysToFinish = 6;
    public const int ReputationBonus = 4;

    /// <summary>A little more than the same repairs would give at the counter.</summary>
    public const double Bonus = 1.15;

    public static IReadOnlyList<WeeklyOrder> All { get; } =
    [
        new("seniors", "Seniors", "Five phones for the seniors",
            "The Tuesday club wants to learn to send pictures. First the phones have to start.",
            "Every one of them sends you a picture. Of a thumb.", "qelvo-3", 5, "thumb_photo"),
        new("football", "Football", "The girls' football team",
            "Four phones in one wet bag, after one wet match. We won, by the way.",
            "They sign a ball for you. One of them signs it \"goalkeeper\".", "pomelo-x", 4, "football"),
        new("quiz_night", "Ralf", "Before quiz night",
            "Three old phones are going to be buzzers. Loud ones. Don't tell the neighbours. - Ralf",
            "The first buzzer goes off while you are still holding it.", "qelvo-3", 3, "buzzer"),
        new("cafe_till", "Emelie", "A till for the cafe",
            "Two tablets, one for the till and one for the recipes. They have met the soup. - Emelie",
            "There is a new cake in the cafe. It's named after your shop.", "pomelo-slate", 2, "cake_sign", UpgradeType.TabletKit),
        new("beach_guards", "Lifeguards", "The lifeguards by the lake",
            "Four phones full of sand. We can save people, but not these.",
            "You get a whistle. You are not allowed to use it.", "pomelo-x", 4, "whistle", Season: Season.Summer),
        new("library", "Library", "Laptops for the library",
            "Five laptops, before term starts. Please be quiet when you work on them.",
            "You get a library card with no limit. The librarian whispers \"thank you\".",
            "lumo-book", 5, "library_card", UpgradeType.LaptopBench, Season.Autumn),
        new("choir", "Choir", "The choir's phones",
            "Five phones with all our notes in them. The concert is on Sunday. We are very calm.",
            "They sing your opening hours, in four voices.", "qelvo-3", 5, "songbook", Season: Season.Winter),
        new("school", "School", "Tablets for class 3B",
            "Four tablets. We don't know what happened. Everybody was somewhere else at the time.",
            "Class 3B has drawn you. You have six fingers, and a cape.", "pomelo-slate", 4, "drawing", UpgradeType.TabletKit),
        new("newspaper", "Newspaper", "The local newspaper",
            "Three laptops and one deadline. Both are overheating.",
            "You are on page four, next to a very large pumpkin.", "lumo-book", 3, "front_page", UpgradeType.LaptopBench)
    ];

    public static WeeklyOrder? Find(string? id) => All.FirstOrDefault(o => o.Id == id);

    private static int WeekOf(int day) => (day - 1) / 7;

    /// <summary>What hangs on the board, or null. After an order there is nothing new until Monday.</summary>
    public static WeeklyOrder? Offered(Workshop workshop, int day)
    {
        if (day < FromDay || workshop.ActiveOrder is not null || workshop.LastOrderDay > 0 && WeekOf(workshop.LastOrderDay) == WeekOf(day))
            return null;

        var season = Seasons.Of(day);
        var fitting = All
            .Where(o => (o.Needs is not { } upgrade || workshop.Upgrades.Has(upgrade)) && (o.Season is null || o.Season == season))
            .ToList();
        var isNew = fitting.Where(o => !workshop.CompletedOrders.Contains(o.Id)).ToList();

        // Things that belong to the season can't wait. When everything has been done once, they start over.
        return isNew.FirstOrDefault(o => o.Season is not null) ?? isNew.FirstOrDefault() ?? fitting[WeekOf(day) % fitting.Count];
    }

    /// <summary>What the player would be paid.</summary>
    public static int PayFor(WeeklyOrder order, PriceList prices, double priceMultiplier) => PayPerDevice(order, prices, priceMultiplier) * order.Count;

    // The faults differ, but the price is agreed on before anybody has looked.
    private static int PayPerDevice(WeeklyOrder order, PriceList prices, double priceMultiplier)
    {
        var average = FaultsFor(order.Model).Average(type => prices.GetRepairPrice(order.Model, type));
        return (int)Math.Round(average * priceMultiplier * Bonus / 10) * 10;
    }

    private static IReadOnlyList<ComponentType> FaultsFor(DeviceModel model) => model.IsScrewed
        ? [ComponentType.Battery, ComponentType.Keyboard, ComponentType.Fan]
        : [ComponentType.Battery, ComponentType.ChargingPort, ComponentType.Screen];

    internal static ActiveOrder Create(WeeklyOrder order, int day, PriceList prices, double priceMultiplier, Random random)
    {
        var price = PayPerDevice(order, prices, priceMultiplier);
        var faults = FaultsFor(order.Model);
        var dusty = HandsOnRepair.DustyPartOf(order.Model);

        // One of them only needs a brush, so there is something to find out about every device.
        var jobs = Enumerable.Range(0, order.Count).Select(i => CreateJob(order, i, price, i == 0
            ? Device.CreateWithFault(order.Model, dusty, order.Season == Season.Summer ? FaultType.Dirty : FaultType.Corroded)
            : Device.CreateWithFault(order.Model, faults[random.Next(faults.Count)])));

        return new ActiveOrder(order, day + DaysToFinish, jobs.ToList());
    }

    internal static RepairJob CreateJob(WeeklyOrder order, int index, int price, Device device) =>
        new(order.Sender, $"Number {index + 1} of {order.Count}. Find out what's wrong.", device, price);
}
