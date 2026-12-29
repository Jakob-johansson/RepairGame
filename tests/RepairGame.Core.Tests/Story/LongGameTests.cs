using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Story;

/// <summary>What keeps the game going after the first weeks: town days, the jar, the radio, the customers' own stories and Linnea.</summary>
public class LongGameTests
{
    private readonly DialogueLibrary _library = DialogueLibrary.FromJson(File.ReadAllText("dialogue.json"));
    private readonly HashSet<string> _seen = [];

    private static Workshop CreateWorkshop(int money = 200_000, int reputation = 100) =>
        new(new Wallet(money), PriceList.Default(), new Reputation(reputation));

    private static WorkDay CreateDay(int number, Workshop workshop, int seed = 1)
    {
        var random = new Random(seed);
        return new WorkDay(number, workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private static Workshop SaveAndLoad(Workshop workshop, int day = 6) => SaveGameMapper.RestoreWorkshop(
        SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, day, 0))), PriceList.Default());

    private static void Repair(RepairJob job)
    {
        foreach (var component in job.Device.Components.Where(c => c.HasFault).ToList())
            job.Device.ReplaceComponent(component.Type);
    }

    // --- Upgrades that come later ---

    [Fact]
    public void Upgrade_IsNotForSaleBeforeItsDay()
    {
        var workshop = CreateWorkshop();
        var laptops = UpgradeCatalog.Get(UpgradeType.LaptopBench);

        CreateDay(laptops.FirstDay - 1, workshop);
        Assert.False(workshop.CanBuy(laptops.Type));

        var day = CreateDay(laptops.FirstDay, workshop);
        Assert.True(workshop.CanBuy(laptops.Type));
        Assert.Contains(MorningNews.List(day, workshop, _seen), n => n.Kind == NewsKind.Upgrade && n.Text.Contains("laptop bench"));
    }

    [Fact]
    public void Upgrade_IsNeverOutBeforeTheOneItNeeds() => Assert.All(UpgradeCatalog.All.Where(u => u.Requires is not null),
        u => Assert.True(u.FirstDay > UpgradeCatalog.Get(u.Requires!.Value).FirstDay, u.Name));

    // --- Town days ---

    [Fact]
    public void TownDays_ComeRegularly_AndNeverTwiceInAYear()
    {
        var workshop = CreateWorkshop();
        foreach (var type in new[] { UpgradeType.TabletKit, UpgradeType.LaptopBench, UpgradeType.ConsoleCorner })
            workshop.Upgrades.Add(type);

        Assert.All(Enumerable.Range(1, TownDays.FromDay - 1), d => Assert.Null(TownDays.On(d, workshop)));

        for (var year = 0; year < 3; year++)
        {
            var events = Enumerable.Range(year * Seasons.DaysPerYear + 1, Seasons.DaysPerYear)
                .Select(d => (Day: d, Town: TownDays.On(d, workshop))).Where(e => e.Town is not null).ToList();

            Assert.InRange(events.Count, 9, 16);
            Assert.Equal(events.Count, events.Select(e => e.Town!.Id).Distinct().Count());
            Assert.All(events, e =>
            {
                Assert.True(e.Town!.Season is null || e.Town.Season == Seasons.Of(e.Day));
                Assert.False(e.Town.IsOutdoors && Weather.IsRainy(e.Day));
                Assert.NotEqual(DayOfWeek.Sunday, Calendar.WeekdayOf(e.Day));
            });
        }
    }

    [Fact]
    public void TownDays_NeverLeaveAWholeWeekEmpty_InTheFirstMonth()
    {
        var workshop = CreateWorkshop();
        foreach (var type in new[] { UpgradeType.TabletKit, UpgradeType.LaptopBench, UpgradeType.ConsoleCorner })
            workshop.Upgrades.Add(type);

        var days = Enumerable.Range(TownDays.FromDay, 28).Where(d => TownDays.On(d, workshop) is not null).ToList();
        Assert.All(days.Zip(days.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 1, 6));
    }

    [Fact]
    public void ThereIsAlwaysSomethingNewToSaveFor_UntilTheEndOfTheYear()
    {
        // From the renovation on. It was slow when nothing new came for eleven days.
        var days = UpgradeCatalog.All.Select(u => u.FirstDay).Concat(TownProjects.All.Select(p => p.FromDay))
            .Where(d => d >= UpgradeCatalog.Get(UpgradeType.Renovation).FirstDay).Distinct().Order().ToList();

        Assert.All(days.Zip(days.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 1, 8));
    }

    [Fact]
    public void TownDay_WithoutTheToolsForIt_IsAnOrdinaryDay()
    {
        var workshop = CreateWorkshop();
        Assert.All(Enumerable.Range(1, 200), d => Assert.True(TownDays.On(d, workshop)?.Category is null));
    }

    [Fact]
    public void TownDay_DecidesWhatMostPeopleHaveBroken()
    {
        var workshop = CreateWorkshop();
        var number = Enumerable.Range(1, 500).First(d => TownDays.On(d, workshop)?.Part == ComponentType.Screen);
        var jobs = Enumerable.Range(0, 60).Select(seed =>
        {
            var day = CreateDay(number, workshop, seed);
            day.OpenShop();
            return day.NextCustomer!.Job;
        }).ToList();

        Assert.InRange(jobs.Count(j => j.Device.GetComponent(ComponentType.Screen).IsBroken), 20, 55);
        Assert.Contains(MorningNews.List(CreateDay(number, workshop), workshop, _seen), n => n.Kind == NewsKind.Town);
    }

    [Fact]
    public void TownDay_IsRememberedInTheDiary_ButNotOnADayOff()
    {
        var workshop = CreateWorkshop();
        var number = Enumerable.Range(1, 500).First(d => TownDays.On(d, workshop) is not null);
        var memory = TownDays.On(number, workshop)!.Memory;

        workshop.Diary.Write(CreateDay(number, workshop), []);
        Assert.Contains(memory, workshop.Diary.Entries[^1].Text);

        var dayOff = CreateDay(number, workshop);
        dayOff.TakeOff(number);
        workshop.Diary.Write(dayOff, []);
        Assert.DoesNotContain(memory, workshop.Diary.Entries[^1].Text);
    }

    // --- The jar ---

    [Fact]
    public void Jar_TurnsIntoTheRealThing_AndStaysAfterLoading()
    {
        var workshop = CreateWorkshop();
        var lights = TownProjects.Get(TownProjects.Lights);
        Assert.Null(TownProjects.Current(workshop, lights.FromDay - 1, _seen));
        Assert.Equal(lights, TownProjects.Current(workshop, lights.FromDay, _seen));

        Assert.Equal(5000, TownProjects.Give(workshop, lights, 5000));
        Assert.Null(TownProjects.PassNight(workshop, lights.FromDay, _seen));
        Assert.Equal(5000 + (int)(lights.Cost * TownProjects.NeighboursShare), workshop.GetCollected(lights.Id));

        workshop = SaveAndLoad(workshop);
        var missing = TownProjects.Missing(workshop, lights);
        Assert.Equal(missing, TownProjects.Give(workshop, lights, 1_000_000 > workshop.Wallet.Balance ? workshop.Wallet.Balance : missing));
        Assert.False(TownProjects.CanGive(workshop, lights, 500));
        Assert.Equal(lights, TownProjects.PassNight(workshop, lights.FromDay + 1, _seen));

        workshop = SaveAndLoad(workshop);
        Assert.True(TownProjects.IsBuilt(workshop, lights.Id));
        Assert.Contains(MorningNews.List(CreateDay(lights.FromDay + 2, workshop), workshop, _seen), n => n.Text == lights.News);

        TownProjects.PassNight(workshop, lights.FromDay + 2, _seen);
        Assert.DoesNotContain(MorningNews.List(CreateDay(lights.FromDay + 3, workshop), workshop, _seen), n => n.Text == lights.News);
    }

    [Fact]
    public void Jar_GetsThereWithoutThePlayer()
    {
        var workshop = CreateWorkshop(money: 0);
        for (var day = 1; day < 700; day++)
            TownProjects.PassNight(workshop, day, _seen);

        // Everything except the mast, that nobody has asked for.
        Assert.Equal(TownProjects.All.Count - 1, workshop.BuiltProjects.Count);
        Assert.Equal(0, workshop.Wallet.Balance);
    }

    [Fact]
    public void Jar_WaitsWhileTheMastIsBuilt()
    {
        var workshop = CreateWorkshop();
        var lights = TownProjects.Get(TownProjects.Lights);
        TownProjects.Give(workshop, lights, 500);

        _seen.Add(RadioStory.PlanDialogue);
        _seen.UnionWith(RadioStory.Helpers.Take(RadioStory.EnoughHelpers).Select(RadioStory.HelpDialogue));
        Assert.Equal(TownProjects.Mast, TownProjects.Current(workshop, lights.FromDay, _seen)!.Id);
        Assert.Equal(500, workshop.GetCollected(lights.Id));
    }

    [Fact]
    public void AllProjects_GiveOneLastThingForTheShelf()
    {
        var workshop = CreateWorkshop(money: 1_000_000);
        _seen.Add(RadioStory.PlanDialogue);
        _seen.UnionWith(RadioStory.Helpers.Select(RadioStory.HelpDialogue));
        while (TownProjects.Current(workshop, 100, _seen) is { } project)
        {
            Assert.DoesNotContain(TownProjects.Keepsake, workshop.Keepsakes);
            TownProjects.Give(workshop, project, project.Cost);
            TownProjects.PassNight(workshop, 100, _seen);
        }

        Assert.Contains(TownProjects.Keepsake, workshop.Keepsakes);
    }

    // --- The radio ---

    [Fact]
    public void Radio_GoesFromTheSameSongToTheFirstProgram()
    {
        var workshop = CreateWorkshop();
        Assert.False(RadioStory.CanListen(RadioStory.FromDay, _seen));
        _seen.Add("ralf_radio");
        Assert.False(RadioStory.CanListen(RadioStory.FromDay - 1, _seen));
        Assert.True(RadioStory.CanListen(RadioStory.FromDay, _seen));

        _seen.UnionWith(["ralf_first", RadioStory.FirstDialogue]);
        Assert.Equal(RadioStory.PlanDialogue, _library.FindSpecial("Ralf", _seen)!.Id);
        _seen.Add(RadioStory.PlanDialogue);
        Assert.False(RadioStory.NeedsMast(_seen));

        foreach (var person in RadioStory.Helpers.Take(RadioStory.EnoughHelpers))
        {
            _seen.Add(_library.All.FirstOrDefault(d => d is { When: DialogueMoment.Town, Repeat: false, Requires: null } && d.Customer == person)?.Id ?? "");
            Assert.Equal(RadioStory.HelpDialogue(person), _library.FindSpecial(person, _seen)!.Id);
            _seen.Add(RadioStory.HelpDialogue(person));
        }

        Assert.True(RadioStory.NeedsMast(_seen));
        Assert.False(RadioStory.IsReady(workshop, _seen));
        TownProjects.Give(workshop, TownProjects.Get(TownProjects.Mast), 50_000);
        TownProjects.PassNight(workshop, 30, _seen);
        Assert.True(RadioStory.IsReady(workshop, _seen));
        Assert.Null(RadioStory.Program(31, workshop, _seen));

        _seen.Add(RadioStory.OnAirDialogue);
        RadioStory.GoOnAir(workshop);
        Assert.False(RadioStory.IsReady(workshop, _seen));
        Assert.All(Enumerable.Range(31, 60), d => Assert.All(RadioStory.Program(d, workshop, _seen)!, c => Assert.True(char.IsAscii(c))));
    }

    [Fact]
    public void Radio_KnowsWhatHappensTomorrow()
    {
        var workshop = CreateWorkshop();
        _seen.Add(RadioStory.OnAirDialogue);
        var programs = Enumerable.Range(1, 1000).Where(d => TownDays.On(d + 1, workshop) is not null)
            .Select(d => (TownDays.On(d + 1, workshop)!.Id, Text: RadioStory.Program(d, workshop, _seen))).Distinct().ToList();

        // One text of its own for every kind of day.
        Assert.Equal(programs.Select(p => p.Id).Distinct().Count(), programs.Select(p => p.Text).Distinct().Count());
    }

    // --- The customers' own stories ---

    [Fact]
    public void Stories_AreToldInOrder_WithDaysBetween_AndSurviveLoading()
    {
        var workshop = CreateWorkshop();
        var told = new List<(string Id, int Day)>();
        for (var number = 1; number <= 140; number++)
        {
            var day = CreateDay(number, workshop, number);
            if (CustomerStories.Next(workshop, number, _seen) is { } visit)
            {
                day.OpenShop(CustomerStories.CreateJob(visit, PriceList.Default(), 1));
                Assert.False(day.NextCustomer!.Job.IsQuickFix);
                _seen.Add(visit.Id);
                var job = day.AcceptDropOff(PickupPromise.InTwoHours).Job;
                Repair(job);

                // It's saved with the job, in case it is picked up on another day.
                Assert.Equal(visit.Id, SaveAndLoad(workshop).RepairShelf[^1].Job.StoryId);
                while (day.NextCustomer?.Job != job)
                {
                    if (day.CanTurnAwayNextCustomer)
                        day.TurnAwayNextCustomer();
                    day.Advance(1);
                }

                day.HandBackPickup();
                told.Add((visit.Id, number));
            }

            workshop = SaveAndLoad(workshop, number);
        }

        Assert.Equal(CustomerStories.All.Select(v => v.Id), told.Select(t => t.Id));
        Assert.All(told, t => Assert.True(t.Day >= CustomerStories.Find(t.Id)!.FromDay));
        Assert.All(told.Zip(told.Skip(1)), pair => Assert.True(pair.Second.Day - pair.First.Day >= CustomerStories.DaysBetween));
        Assert.All(CustomerStories.All.Where(v => v.Keepsake is not null), v => Assert.Contains(v.Keepsake!, workshop.Keepsakes));
    }

    [Fact]
    public void Story_ComesBackTheNextMorning_WhenThePlayerSaysNo()
    {
        var workshop = CreateWorkshop();
        var first = CustomerStories.All[0];
        var visit = CustomerStories.Next(workshop, first.FromDay, _seen);
        Assert.Equal(first, visit);

        _seen.Add(first.Id);
        Assert.Equal(first, CustomerStories.Next(workshop, first.FromDay + 1, _seen));
    }

    [Fact]
    public void EverythingTheCodeAsksFor_IsInTheFiles()
    {
        var ids = _library.All.ToDictionary(d => d.Id);
        Assert.All(CustomerStories.All, v =>
        {
            Assert.Equal((v.Person, DialogueMoment.Story), (ids[v.Id].Customer, ids[v.Id].When));
            Assert.Equal((v.Person, DialogueMoment.Story), (ids[StoryVisit.PickupIdOf(v.Id)].Customer, ids[StoryVisit.PickupIdOf(v.Id)].When));
            Assert.Contains(v.Part, DeviceCatalog.Get(v.ModelId).Components);
            Assert.Contains(v.Person, RepairJobGenerator.CustomerNames);
        });
        Assert.All(CustomerStories.All.Select(v => v.Keepsake).OfType<string>().Append(TownProjects.Keepsake), id => Keepsakes.Get(id));
        Assert.All(TownProjects.All.Where(p => p.Id != TownProjects.Mast), p => Assert.True(ids.ContainsKey(p.Dialogue)));
        Assert.True(ids.ContainsKey(RadioStory.FirstDialogue) && ids.ContainsKey(RadioStory.OnAirDialogue));
    }

    // --- At the door ---

    [Fact]
    public void Somebody_IsAtTheDoorForAWhile_AndOnlyOnce()
    {
        var workshop = CreateWorkshop();
        var number = ShopMoments.FromDay;
        var minute = ShopMoments.ArrivalOn(number)!.Value;
        Assert.Null(ShopMoments.ArrivalOn(number + 1));

        var day = CreateDay(number, workshop);
        Assert.Null(ShopMoments.Find(_library, day, _seen));
        day.OpenShop();
        day.Advance(minute - day.CurrentTime);
        var moment = ShopMoments.Find(_library, day, _seen)!;

        _seen.Add(moment.Id);
        day.HasHadVisitor = true;
        Assert.Null(ShopMoments.Find(_library, day, _seen));

        day.HasHadVisitor = false;
        Assert.NotEqual(moment.Id, ShopMoments.Find(_library, day, _seen)!.Id);
        day.Advance(ShopMoments.StaysFor);
        Assert.Null(ShopMoments.Find(_library, day, new HashSet<string>()));
    }

    // --- Linnea ---

    [Fact]
    public void Apprentice_DoesTheEasyOnes_IfThePartsAreThere()
    {
        var workshop = CreateWorkshop();
        workshop.Upgrades.Add(UpgradeType.SecondBench);
        var model = DeviceCatalog.Phones[0];
        for (var i = 0; i < 3; i++)
            workshop.DropOff(new RepairJob("Lisa", "", Device.CreateWithFault(model, ComponentType.Battery), 300), 51, WorkDay.TomorrowPickupTime);
        workshop.DropOff(new RepairJob("Nils", "", Device.CreateWithFault(model, ComponentType.Screen), 300), 51, WorkDay.TomorrowPickupTime);
        workshop.Inventory.Add(PartKey.For(model, ComponentType.Battery), 5);
        var (money, parts) = (workshop.Wallet.Balance, workshop.Inventory.GetCount(PartKey.For(model, ComponentType.Battery)));

        var tuesday = CreateDay(51, workshop);

        Assert.Equal(Apprentice.JobsPerMorning, tuesday.DoneByApprentice.Count);
        Assert.Equal(money - 2 * Apprentice.PayPerJob, workshop.Wallet.Balance);
        Assert.Equal(parts - 2, workshop.Inventory.GetCount(PartKey.For(model, ComponentType.Battery)));
        Assert.All(tuesday.DoneByApprentice, j => Assert.True(j.IsDone && j.IsCleanJob));
        Assert.Contains(MorningNews.List(tuesday, workshop, _seen), n => n.Text.Contains(Apprentice.Name));
    }

    [Fact]
    public void Apprentice_SleepsLongOnWeekends_AndNeedsABench()
    {
        foreach (var (day, hasBench) in new[] { (55, true), (51, false) })
        {
            var workshop = CreateWorkshop();
            if (hasBench)
                workshop.Upgrades.Add(UpgradeType.SecondBench);
            workshop.DropOff(new RepairJob("Lisa", "", Device.CreateWithFault(DeviceCatalog.Phones[0], ComponentType.Battery), 300), day, WorkDay.TomorrowPickupTime);
            Assert.Empty(CreateDay(day, workshop).DoneByApprentice);
        }
    }
}
