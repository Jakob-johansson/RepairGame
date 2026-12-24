using RepairGame.Core.Days;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <param name="Title">The headline of the page.</param>
public record YearPage(string Title, string Text);

/// <summary>
/// The last evening of the first year, and the end of the story. The game goes on afterwards.
/// Dad's secret is not told here, because it hasn't been decided.
/// </summary>
public static class YearEnd
{
    public const string SeenId = "year_end";

    /// <summary>The evening when everybody is out in the street, every year.</summary>
    public static bool IsLastEvening(WorkDay day) =>
        Seasons.DayOfYear(day.DayNumber) == Seasons.DaysPerYear && TownHours.IsEvening(day);

    /// <summary>The story is only summed up once.</summary>
    public static bool IsTime(WorkDay day, IReadOnlySet<string> seen) => IsLastEvening(day) && !seen.Contains(SeenId);

    public static IReadOnlyList<YearPage> Pages(Workshop workshop, IReadOnlySet<string> seen)
    {
        var repairs = Enum.GetValues<Devices.ComponentType>().Sum(workshop.GetExperience);
        var customers = workshop.Customers.Cards.Count(c => c.HappyVisits > 0);
        var regulars = workshop.Customers.Cards.Where(c => c.IsRegular).Select(c => c.Name).Take(5).ToList();
        var friends = workshop.Relationships.People
            .Where(p => workshop.Relationships.GetFriendship(p) >= Relationships.FriendAt)
            .OrderByDescending(workshop.Relationships.GetFriendship)
            .ToList();

        var pages = new List<YearPage>
        {
            new("One year", "Snow on the sign. A year ago it said CLOSED, and you couldn't find the light switch.\n\n"
                + $"Since then you have swapped {repairs} parts, and {customers} people have walked out with something that works.\n\n"
                + (regulars.Count > 0 ? $"{Diary.JoinNames(regulars)} don't go anywhere else any more." : "People have started to nod at you in the street.")),
            new("The shop", DescribeShop(workshop)),
            new("The people", (friends.Count > 0
                    ? $"You came here without knowing anybody. Now there is {Diary.JoinNames(friends.Take(6).ToList())}."
                    : "You came here without knowing anybody. There is still time for that. They aren't going anywhere.")
                + (LongTable.IsDone(seen) ? "\n\nOnce there was a long table in the shop. People still talk about it, mostly about the chairs." : "")
                + (seen.Contains(ForgottenBox.EmptyDialogue) ? "\n\nThere is an empty box in the storage room. You like that it's empty." : "")
                + (FixItFast.HasTruce(workshop) ? "\n\nAt the end of the street the white lights are on. Viggo waves. You wave back." : ""))
        };

        if (YouthWorkshop.IsOpen(workshop))
            pages.Add(new YearPage("Wednesdays", "The light is on in the room behind the shop, even though it isn't Wednesday. "
                + "Somebody has a key. Somebody else has fixed the radiator.\n\n"
                + (workshop.YouthEvenings > 0 ? $"{workshop.YouthEvenings} evening(s) so far. " : "")
                + "When you were new, somebody showed you which screw to start with. Now it's you."));

        pages.Add(new YearPage("Tomorrow", "The snow is falling on everybody the same.\n\n"
            + "There are phones on the shelf, and a queue tomorrow, and somebody will say \"it just stopped\".\n\n"
            + "This is the end of the story of your first year. The shop opens at nine."));
        return pages;
    }

    private static string DescribeShop(Workshop workshop) => workshop.Upgrades.ShopStage switch
    {
        3 => "It was one tired room with a crooked sign. Now people take the bus here, and the door bell never rests.",
        2 => "There is a hole in the wall where the shop next door used to begin. It was the best hole you ever paid for.",
        1 => "New walls, new floor. The third floorboard still creaks. You asked the builders to leave it.",
        _ => "It looks almost like it did when you came. The paint is as tired as ever. The phones that leave it are not."
    } + (workshop.Keepsakes.Count > 0 ? $"\n\nUpstairs there is a shelf with {workshop.Keepsakes.Count} thing(s) that can't be bought." : "");

    /// <summary>The player has read it all. The photograph goes up on the shelf.</summary>
    public static void Finish(Workshop workshop, ISet<string> seen)
    {
        if (!seen.Add(SeenId))
            return;

        workshop.AddKeepsake("year_photo");
        workshop.Diary.Remember("One year. We took a photograph.");
    }
}
