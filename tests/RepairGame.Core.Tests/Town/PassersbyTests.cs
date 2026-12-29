using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class PassersbyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NobodyIsInTwoPlacesAtOnce(bool isEvening)
    {
        for (var day = 1; day <= Seasons.DaysPerYear; day++)
        {
            var everybody = Everybody(day, isEvening);

            Assert.Equal(everybody.Count, everybody.Distinct().Count());
            Assert.Empty(everybody.Intersect(Townspeople.Names));
        }
    }

    [Fact]
    public void SomebodyWhoLeaves_LeavesTheOthersWhereTheyAre()
    {
        for (var day = 1; day <= Seasons.DaysPerYear; day++)
            foreach (var person in Everybody(day, true))
            {
                HashSet<string> away = [person];

                Assert.Equal(Passersby.OnMainStreet(day, true).Except(away), Passersby.OnMainStreet(day, true, away));
                Assert.Equal(Passersby.AtMarket(day, true).Except(away), Passersby.AtMarket(day, true, away));
                Assert.Equal(Passersby.InCafe(day, true).Except(away), Passersby.InCafe(day, true, away));
                Assert.Equal(Passersby.InBar(day).Except(away), Passersby.InBar(day, away));
            }
    }

    [Fact]
    public void TheSameTimeOfDay_GivesTheSamePeople()
    {
        Assert.Equal(Passersby.OnMainStreet(3, false), Passersby.OnMainStreet(3, false));
        Assert.NotEqual(Passersby.OnMainStreet(3, false), Passersby.OnMainStreet(3, true));
    }

    [Fact]
    public void TheStreets_AreNeverEmpty_ButNearlySoInTheRain()
    {
        for (var day = 1; day <= Seasons.DaysPerYear; day++)
        {
            var (street, market) = (Passersby.OnMainStreet(day, true).Count, Passersby.AtMarket(day, true).Count);

            if (Weather.IsRainy(day))
                Assert.InRange(street, 2, 3);
            else
                Assert.True(street >= 5, $"Only {street} in the street on day {day}");

            Assert.Equal(!MarketDistrict.IsRoadOpen(day) ? 0 : Weather.IsRainy(day) ? 1 : market, market);
            Assert.True(!MarketDistrict.IsRoadOpen(day) || Weather.IsRainy(day) || market >= 3, $"Only {market} at the market on day {day}");
        }
    }

    [Fact]
    public void ThoseWithAStall_AreNotOutForAWalk()
    {
        for (var day = ChristmasMarket.FirstDayOfYear; day <= Seasons.DaysPerYear; day++)
            Assert.Empty(Everybody(day, true).Intersect(["Bengt", "Sonja"]));
    }

    [Fact]
    public void TheDog_StaysAtHomeInTheRain()
    {
        for (var day = Park.OpensOnDay; day <= Seasons.DaysPerYear; day++)
            Assert.Equal(Weather.IsRainy(day), Passersby.WithDog(day, false) is null);
    }

    private static List<string> Everybody(int day, bool isEvening)
    {
        var everybody = Passersby.InCafe(day, isEvening).Concat(Passersby.OnMainStreet(day, isEvening)).Concat(Passersby.AtMarket(day, isEvening)).ToList();
        if (isEvening)
            everybody.AddRange(Passersby.InBar(day));
        if (Passersby.WithDog(day, isEvening) is { } owner)
            everybody.Add(owner);
        return everybody;
    }
}
