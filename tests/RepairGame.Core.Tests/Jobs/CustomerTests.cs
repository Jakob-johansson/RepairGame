using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Jobs;

public class CustomerTests
{
    private static readonly DeviceModel Qelvo = DeviceCatalog.Phones[0];
    private static readonly DeviceModel Pomelo = DeviceCatalog.Phones[1];

    private static RepairJob Job(string name, DeviceModel? model = null, ComponentType part = ComponentType.Battery) =>
        new(name, "?", Device.CreateWithFault(model ?? Qelvo, part), 500);

    [Fact]
    public void Customers_RememberTheLastVisit()
    {
        var book = new CustomerBook();
        book.Record(Job("Oskar"), VisitEnd.Repaired, 3);

        Assert.Contains("battery", book.Greet(Job("Oskar", part: ComponentType.Screen), 12));
        Assert.Contains(Qelvo.Name, book.Greet(Job("Oskar", Pomelo), 12));

        book.Record(Job("Oskar"), VisitEnd.NotReady, 12);
        Assert.Contains("chance", book.Greet(Job("Oskar"), 20));
    }

    [Fact]
    public void WhatTheySayAboutLastTime_FitsWithWhatIsWrongToday()
    {
        var generator = Generator();
        generator.SeasonalChance = generator.MoistureChance = generator.VagueChance = generator.GuessChance = 0.4;
        var jobs = Enumerable.Range(0, 3000)
            .Select(i => generator.Generate(offeredModels: DeviceCatalog.All, twoFaultsChance: 0.2, dayNumber: i % Seasons.DaysPerYear + 1))
            .Where(j => !j.IsQuickFix || j.Device.Components.Any(c => c.IsDirty)).ToList();
        Assert.Contains(jobs, j => j.Complaint.Contains("attic"));

        foreach (var job in jobs)
            foreach (var type in job.Device.Model.Components)
                foreach (var end in new[] { VisitEnd.Repaired, VisitEnd.CleanJob })
                {
                    var book = new CustomerBook();
                    book.Record(Job(job.CustomerName, job.Device.Model, type), end, 1);
                    var greeting = book.Greet(job, 9)!;
                    var part = type == ComponentType.ChargingPort ? "charging port" : type.ToString().ToLowerInvariant();
                    if (!greeting.Contains(part))
                        continue;

                    var today = job.Device.GetComponent(type);
                    Assert.False(today.IsFaulty || today.IsDirty, $"{greeting} {job.Complaint}");
                    Assert.DoesNotContain(part, job.Complaint, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("found it", job.Complaint);
                    Assert.DoesNotContain("in a drawer", job.Complaint);
                }
    }

    [Fact]
    public void SomebodyWhoTriedFixItFast_DoesNotSayTheyOnlyComeHere()
    {
        var book = new CustomerBook();
        for (var i = 0; i < CustomerBook.VisitsToBeRegular; i++)
            book.Record(Job("Oskar"), VisitEnd.Repaired, i + 1);

        var rescue = new RepairJob("Oskar", "?", Device.CreateWithFault(Qelvo, ComponentType.Screen), 500, isRescue: true);
        Assert.Contains("come to you first", book.Greet(rescue, 12));
    }

    [Fact]
    public void HappyCustomers_SendTheirFriends()
    {
        var book = new CustomerBook();
        Assert.All(RepairJobGenerator.CustomerNames, n => Assert.Null(book.Greet(Job(n), 5)));

        book.Record(Job("Oskar"), VisitEnd.CleanJob, 4);
        var greetings = RepairJobGenerator.CustomerNames.Where(n => n != "Oskar").Select(n => book.Greet(Job(n), 5)).ToList();
        Assert.Contains(greetings, g => g?.StartsWith("Oskar sent me") == true);
        Assert.Contains(null, greetings);
    }

    [Fact]
    public void ThreeHappyVisits_MakeARegular()
    {
        var book = new CustomerBook();
        for (var i = 0; i < CustomerBook.VisitsToBeRegular; i++)
        {
            Assert.False(book.IsRegular("Oskar"));
            book.Record(Job("Oskar"), VisitEnd.Repaired, i + 1);
        }

        Assert.True(book.IsRegular("Oskar"));
        Assert.StartsWith("Me again", book.Greet(Job("Oskar"), 9));
    }

    [Fact]
    public void PeopleWithAStory_AreNotInTheBook()
    {
        var book = new CustomerBook();
        book.Record(Job("Grandma Inga"), VisitEnd.Repaired, 1);
        Assert.Empty(book.Cards);
        Assert.Null(book.Greet(Job("Grandma Inga"), 2));
    }

    [Fact]
    public void EveryGreeting_FitsAtTheCounter()
    {
        foreach (var end in Enum.GetValues<VisitEnd>())
            foreach (var type in new[] { ComponentType.ChargingPort, ComponentType.Motherboard })
                foreach (var model in new[] { DeviceCatalog.All.MaxBy(m => m.Name.Length)!, Qelvo })
                {
                    var book = new CustomerBook();
                    book.Record(Job("Linnea", model, model.Components.Contains(type) ? type : ComponentType.Battery), end, 1);
                    Assert.InRange(book.Greet(Job("Linnea", Pomelo), 5)!.Length, 1, 90);
                }
    }

    // --- What they come in with ---

    private static RepairJobGenerator Generator(int seed = 3) => new(new Random(seed), PriceList.Default(), quickFixChance: 0);

    [Fact]
    public void EverySeason_HasFaultsOfItsOwn()
    {
        foreach (var season in Enum.GetValues<Season>())
        {
            var generator = Generator();
            generator.SeasonalChance = 1;
            var day = (int)season * Seasons.DaysPerSeason + 7;
            var jobs = Enumerable.Range(0, 200).Select(_ => generator.Generate(offeredModels: DeviceCatalog.All, dayNumber: day)).ToList();
            var ordinary = Generator();
            var usual = Enumerable.Range(0, 400).Select(_ => ordinary.Generate(offeredModels: DeviceCatalog.All).Complaint).ToHashSet();

            Assert.Contains(jobs, j => !usual.Contains(j.Complaint));
            Assert.Equal(season == Season.Autumn, jobs.Any(j => j.Device.Components.Any(c => c.IsCorroded)));
        }
    }

    [Fact]
    public void SeasonalRepairs_AreOnlyTheOnesTheShopOffers()
    {
        var generator = Generator();
        generator.SeasonalChance = generator.MoistureChance = 1;
        for (var i = 0; i < 300; i++)
        {
            var job = generator.Generate(offeredRepairs: [ComponentType.Battery, ComponentType.ChargingPort], dayNumber: i % 56 + 1);
            Assert.All(job.Device.Components.Where(c => c.IsFaulty || c.IsDirty),
                c => Assert.Contains(c.Type, new[] { ComponentType.Battery, ComponentType.ChargingPort }));
        }
    }

    [Fact]
    public void NothingIsWet_BeforeThePlayerKnowsTheJob()
    {
        var generator = Generator();
        generator.MoistureChance = 1;
        Assert.DoesNotContain(generator.Generate(dayNumber: 1).Device.Components, c => c.IsCorroded);
        Assert.Contains(generator.Generate(dayNumber: RepairJobGenerator.MoistureFromDay).Device.Components, c => c.IsCorroded);
    }

    [Fact]
    public void CustomersWithATheory_AreBothRightAndWrong_AndTheTicketLeavesItOut()
    {
        var generator = Generator();
        generator.VagueChance = generator.GuessChance = 1;
        var jobs = Enumerable.Range(0, 200).Select(_ => generator.Generate(offeredModels: DeviceCatalog.Phones)).ToList();

        Assert.All(jobs, j => Assert.Contains(RepairJob.Guess, j.Complaint));
        Assert.All(jobs, j => Assert.DoesNotContain(RepairJob.Guess, j.ShortComplaint));
        Assert.All(jobs, j => Assert.True(j.IsTricky));
        var right = jobs.Count(j => j.Complaint.EndsWith($"the {(j.FirstFault == ComponentType.ChargingPort ? "charging port" : j.FirstFault!.Value.ToString().ToLowerInvariant())}."));
        Assert.InRange(right, 40, 160);
    }

    [Fact]
    public void ADayWithEverythingTurnedOn_IsRecordedInTheBook()
    {
        var workshop = new Workshop(new Wallet(1000), PriceList.Default());
        var random = new Random(5);
        var day = new WorkDay(20, workshop, new RepairJobGenerator(random, PriceList.Default()) { SeasonalChance = 0.3, MoistureChance = 0.1 }, random);
        day.OpenShop();
        var name = day.NextCustomer!.Job.CustomerName;
        day.TurnAwayNextCustomer();
        Assert.Equal(VisitEnd.TurnedAway, workshop.Customers.Find(name)!.LastEnd);

        while (!day.IsClosed)
            day.Advance(1);
        Assert.Contains(workshop.Customers.Cards, c => c.LastEnd == VisitEnd.GaveUp);
    }
}
