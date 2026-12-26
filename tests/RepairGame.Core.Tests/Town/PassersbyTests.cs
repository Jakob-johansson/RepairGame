using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class PassersbyTests
{
    [Fact]
    public void NobodyIsInTwoPlacesAtOnce()
    {
        for (var day = 1; day <= Seasons.DaysPerYear; day++)
        {
            var everybody = Passersby.InCafe(day, true).Concat(Passersby.InBar(day)).Concat(Passersby.Outside(day, true)).ToList();
            if (Passersby.WithDog(day, true) is { } owner)
                everybody.Add(owner);

            Assert.Equal(everybody.Count, everybody.Distinct().Count());
            Assert.Empty(everybody.Intersect(Townspeople.Names));
        }
    }

    [Fact]
    public void TheSameTimeOfDay_GivesTheSamePeople()
    {
        Assert.Equal(Passersby.Outside(3, false), Passersby.Outside(3, false));
        Assert.NotEqual(Passersby.Outside(3, false), Passersby.Outside(3, true));
    }

    [Fact]
    public void Outside_InTheRain_IsNearlyEmpty()
    {
        var days = Enumerable.Range(1, Seasons.DaysPerYear).ToLookup(Weather.IsRainy);

        Assert.All(days[true], d => Assert.Equal(2, Passersby.Outside(d, false).Count));
        Assert.All(days[false], d => Assert.True(Passersby.Outside(d, false).Count >= 7));
    }

    [Fact]
    public void TheDog_StaysAtHomeInTheRain()
    {
        for (var day = 1; day <= Seasons.DaysPerYear; day++)
            Assert.Equal(Weather.IsRainy(day), Passersby.WithDog(day, false) is null);
    }
}
