using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Texts;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

public class StreetTalkTests
{
    private const int Day = 22;

    private readonly Workshop _workshop = new(new Wallet(5000), PriceList.Default(), new Reputation(50));

    private WorkDay CreateDay(int number)
    {
        var random = new Random(1);
        return new WorkDay(number, _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private void Remember(string name, VisitEnd end, int day, int visits = 1)
    {
        for (var i = 0; i < visits; i++)
            _workshop.Customers.Record(new RepairJob(name, "?", TestDevice(), 1), end, day);
    }

    private static Device TestDevice() => Device.CreateBroken(DeviceCatalog.Qelvo3, ComponentType.Battery, null);

    [Fact]
    public void EverybodyInTown_HasWordsOfTheirOwn()
    {
        Assert.Equal(Passersby.Names.Concat(["Bengt", "Sonja"]).Order(), StreetTalk.Own.Keys.Order());
        Assert.All(StreetTalk.Own.Values, lines => Assert.Equal(4, lines.Length));
        Assert.Equal(StreetTalk.All.Count(), StreetTalk.All.Distinct().Count());
        Assert.All(StreetTalk.All, t => Assert.All(t, c => Assert.True(char.IsAscii(c))));
    }

    [Fact]
    public void EveryTownDay_IsTalkedAbout() =>
        Assert.Equal(TownDays.All.Select(t => t.Id).Order(), StreetTalk.Events.Keys.Order());

    [Fact]
    public void NobodyInTheSameStreet_SaysTheSameThing()
    {
        for (var number = 1; number <= Seasons.DaysPerYear; number++)
        {
            var day = CreateDay(number);
            var said = Passersby.OnMainStreet(number, false).Concat(Passersby.AtMarket(number, false)).Concat(Passersby.InCafe(number, false))
                .SelectMany(p => StreetTalk.Lines(p, _workshop, day)).ToList();

            Assert.NotEmpty(said);
            Assert.Equal(said.Count, said.Distinct().Count());
        }
    }

    [Fact]
    public void TheyRunOutOfThingsToSay_UntilTheEvening()
    {
        var day = CreateDay(Day);
        var person = Passersby.OnMainStreet(Day, false)[0];

        var first = day.ChatWith(person);
        Assert.NotNull(first);
        Assert.NotEqual(first, day.ChatWith(person));
        while (day.ChatWith(person) is not null) { }

        day.OpenShop();
        while (!day.IsOver)
            day.Advance(60);
        Assert.NotNull(day.ChatWith(person));
    }

    [Theory]
    [InlineData(VisitEnd.Repaired)]
    [InlineData(VisitEnd.CleanJob)]
    public void ARepair_IsTheFirstThingTheyMention(VisitEnd end)
    {
        Remember("Otto", end, Day - 2);
        var line = CreateDay(Day).ChatWith("Otto")!;

        Assert.True(line.Contains("battery") || line.Contains(DeviceCatalog.Qelvo3.Name), line);
    }

    [Fact]
    public void OldVisits_AreForgotten()
    {
        Remember("Otto", VisitEnd.TurnedAway, 2);

        Assert.Contains(CreateDay(Day).ChatWith("Otto"), StreetTalk.Own["Otto"]);
    }

    [Fact]
    public void WhatTheySayAboutTheShop_IsTranslated()
    {
        var swedish = Translator.FromJson(File.ReadAllText("sv_dialogue.json"), File.ReadAllText("sv_ui.json"));
        foreach (var end in Enum.GetValues<VisitEnd>())
            foreach (var name in StreetTalk.Own.Keys)
            {
                Remember(name, end, Day);
                var line = CreateDay(Day).ChatWith(name)!;
                Assert.DoesNotContain(line, StreetTalk.Own[name]);
                Assert.True(swedish.Knows(line), line);
                Assert.NotEqual($"{name}: \"{line}\"", swedish.Translate($"{name}: \"{line}\""));
            }
    }
}
