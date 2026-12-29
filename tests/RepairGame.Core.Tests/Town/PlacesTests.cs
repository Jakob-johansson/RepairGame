using RepairGame.Core.Devices;
using RepairGame.Core.Days;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Town;

/// <summary>The cafe, the bar with its quiz, the park and the cats who live there.</summary>
public class PlacesTests
{
    private const int Friday = 5;
    private const int Saturday = 6;

    private static Workshop CreateWorkshop(int money = 1000) => new(new Wallet(money), PriceList.Default());

    private static WorkDay CreateDay(int number, Workshop workshop, bool isOver = false, int seed = 1)
    {
        var random = new Random(seed);
        var day = new WorkDay(number, workshop, new RepairJobGenerator(random, PriceList.Default()), random);

        if (isOver)
        {
            day.OpenShop();
            while (!day.IsOver)
                day.Advance(1);
        }

        return day;
    }

    private static Workshop SaveAndLoad(Workshop workshop) => SaveGameMapper.RestoreWorkshop(
        SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 6, 0))), PriceList.Default());

    // --- Opening hours ---

    [Fact]
    public void Places_OpenOneByOne()
    {
        var workshop = CreateWorkshop();

        Assert.False(Park.IsOpen(CreateDay(1, workshop)));
        Assert.True(Park.IsOpen(CreateDay(Park.OpensOnDay, workshop)));
        Assert.False(Cafe.IsOpen(CreateDay(2, workshop)));
        Assert.True(Cafe.IsOpen(CreateDay(Cafe.OpensOnDay, workshop)));
    }

    [Fact]
    public void Bar_IsOnlyOpenInTheEvening()
    {
        var workshop = CreateWorkshop();

        Assert.False(Bar.IsOpen(CreateDay(Friday, workshop)));
        Assert.True(Bar.IsOpen(CreateDay(Friday, workshop, isOver: true)));
        Assert.False(Bar.IsOpen(CreateDay(4, workshop, isOver: true)));
    }

    [Fact]
    public void Nothing_IsOpenWhileTheShopIs()
    {
        var day = CreateDay(Friday, CreateWorkshop());
        day.OpenShop();

        Assert.False(Cafe.IsOpen(day));
        Assert.False(Park.IsOpen(day));
        Assert.False(Bar.IsOpen(day));
    }

    // --- Coffee ---

    [Fact]
    public void Coffee_CostsMoneyAndCanOnlyBeBoughtOnceAtATime()
    {
        var workshop = CreateWorkshop(100);
        workshop.BuyCoffee();

        Assert.Equal(100 - Cafe.CoffeePrice, workshop.Wallet.Balance);
        Assert.False(workshop.CanBuyCoffee);
        Assert.Throws<InvalidOperationException>(workshop.BuyCoffee);
    }

    [Fact]
    public void Coffee_CannotBeBoughtWithoutMoney() =>
        Assert.False(CreateWorkshop(Cafe.CoffeePrice - 1).CanBuyCoffee);

    [Fact]
    public void Coffee_MakesCustomersWaitLongerForOneDay()
    {
        var workshop = CreateWorkshop();
        var usual = CreateDay(3, CreateWorkshop(), seed: 5);
        usual.OpenShop();

        workshop.BuyCoffee();
        var withCoffee = CreateDay(3, workshop, seed: 5);
        withCoffee.OpenShop();

        Assert.True(withCoffee.ServesCoffee);
        Assert.Equal(Math.Round(usual.NextCustomer!.Patience * Cafe.PatienceMultiplier), withCoffee.NextCustomer!.Patience);

        var nextDay = CreateDay(4, workshop);
        nextDay.OpenShop();
        Assert.False(nextDay.ServesCoffee);
    }

    [Fact]
    public void Coffee_BoughtInTheEveningIsSavedForTomorrow()
    {
        var workshop = CreateWorkshop();
        workshop.BuyCoffee();

        Assert.True(SaveAndLoad(workshop).HasCoffee);
    }

    // --- Quiz ---

    [Fact]
    public void Quiz_IsOnFridays()
    {
        Assert.NotNull(CreateDay(Friday, CreateWorkshop(), isOver: true).Quiz);
        Assert.Null(CreateDay(Saturday, CreateWorkshop(), isOver: true).Quiz);
        Assert.Null(CreateDay(Friday, CreateWorkshop()).Quiz);
    }

    [Theory]
    [InlineData(3, PubQuiz.FullPrize)]
    [InlineData(2, PubQuiz.SmallPrize)]
    [InlineData(1, 0)]
    [InlineData(0, 0)]
    public void Quiz_PaysForRightAnswers(int right, int prize)
    {
        var workshop = CreateWorkshop();
        var day = CreateDay(Friday, workshop, isOver: true);
        var before = workshop.Wallet.Balance;

        for (var i = 0; i < PubQuiz.QuestionsPerNight; i++)
        {
            var answer = day.Quiz!.Current.Right;
            Assert.Equal(i < right, day.AnswerQuiz(i < right ? answer : (answer + 1) % 3));
        }

        Assert.True(day.Quiz!.IsOver);
        Assert.Equal(before + prize, workshop.Wallet.Balance);
        Assert.Throws<InvalidOperationException>(() => day.AnswerQuiz(0));
    }

    [Fact]
    public void Quiz_HasNewQuestionsNextWeek() =>
        Assert.Empty(new PubQuiz(0).Questions.Intersect(new PubQuiz(1).Questions));

    [Fact]
    public void QuizQuestions_AreComplete()
    {
        foreach (var question in PubQuiz.AllQuestions)
        {
            Assert.Equal(3, question.Answers.Distinct().Count());
            Assert.InRange(question.Right, 0, 2);
            Assert.All(question.Text + string.Concat(question.Answers), c => Assert.InRange(c, ' ', '~'));
        }
    }

    // --- Golfen and Balder ---

    [Fact]
    public void Cat_MovesInAfterAFewDays()
    {
        var workshop = CreateWorkshop();
        var cat = workshop.Golfen;

        Assert.False(cat.IsInPark(CreateDay(Cat.FirstSeenOnDay - 1, workshop)));

        for (var i = 0; i < Cat.VisitsBeforeMovingIn; i++)
        {
            Assert.True(cat.IsInPark(CreateDay(Cat.FirstSeenOnDay + i, workshop)));
            cat.Pet(Cat.FirstSeenOnDay + i);
        }

        Assert.True(cat.HasMovedIn);
        Assert.False(cat.IsInPark(CreateDay(10, workshop)));
        Assert.True(SaveAndLoad(workshop).Golfen.HasMovedIn);
        Assert.False(SaveAndLoad(workshop).Balder.HasMovedIn); // one cat at a time
    }

    [Fact]
    public void Cat_CanBePettedOncePerDay()
    {
        var cat = new Cat("Golfen");
        cat.Pet(4);

        Assert.False(cat.CanPet(4));
        Assert.Throws<InvalidOperationException>(() => cat.Pet(4));
        Assert.True(cat.CanPet(5));
    }

    [Fact]
    public void OldSaveWithOneCat_GetsBoth()
    {
        var before = CreateWorkshop();
        for (var day = 4; day < 4 + Cat.VisitsBeforeMovingIn; day++)
            before.Golfen.Pet(day);
        var save = SaveGameMapper.Capture(before, 9, 0) with { BalderVisits = null, BalderPettedOnDay = null };

        var workshop = SaveGameMapper.RestoreWorkshop(save, PriceList.Default());
        Assert.True(workshop.Golfen.HasMovedIn);
        Assert.True(workshop.Balder.HasMovedIn);
    }

    [Fact]
    public void OldSave_HasNoCoffeeAndNoCat()
    {
        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(CreateWorkshop(), 6, 0));
        var old = System.Text.RegularExpressions.Regex.Replace(json, @",\s*""HasCoffee"":\s*false,\s*""CatVisits"":\s*0", "");
        Assert.DoesNotContain("CatVisits", old);

        var workshop = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(old), PriceList.Default());
        Assert.False(workshop.HasCoffee);
        Assert.Equal(0, workshop.Golfen.Visits);
    }

    private static Workshop CreateShopWithCats()
    {
        var workshop = CreateWorkshop();
        for (var day = 4; day < 4 + Cat.VisitsBeforeMovingIn; day++)
        {
            workshop.Golfen.Pet(day);
            workshop.Balder.Pet(day);
        }

        return workshop;
    }

    [Fact]
    public void Cats_AreInTheParkUntilTheyMoveIn()
    {
        var workshop = CreateWorkshop();

        Assert.Equal(CatPlace.Park, CatLife.PlaceOf(workshop.Golfen, workshop, CreateDay(6, workshop)));
    }

    [Fact]
    public void Cats_PurrAboutSomethingElseLaterTheSameDay()
    {
        var workshop = CreateShopWithCats();
        var day = CreateDay(8, workshop);
        var first = CatLife.Purr(workshop.Golfen, day);
        day.OpenShop();
        day.Advance(CatLife.MinutesInOnePlace);

        Assert.NotEqual(first, CatLife.Purr(workshop.Golfen, day));
    }

    [Fact]
    public void Cats_AreAtHomeWhileTheShopIsClosed()
    {
        var workshop = CreateShopWithCats();
        var day = CreateDay(9, workshop);

        Assert.Equal(CatPlace.Flat, CatLife.PlaceOf(workshop.Golfen, workshop, day));
        Assert.Equal(CatPlace.Flat, CatLife.PlaceOf(workshop.Balder, workshop, day));

        day.OpenShop();
        Assert.Equal(CatPlace.Shop, CatLife.PlaceOf(workshop.Golfen, workshop, day)); // Golfen opens with you
    }

    [Fact]
    public void Cats_GoEverywhereButNeverShareTheBox()
    {
        var workshop = CreateShopWithCats();
        var seen = new HashSet<(string, CatPlace)>();

        for (var number = 7; number < 40; number++)
        {
            var day = CreateDay(number, workshop);
            day.OpenShop();
            while (!day.IsClosed)
            {
                var golfen = CatLife.PlaceOf(workshop.Golfen, workshop, day);
                var balder = CatLife.PlaceOf(workshop.Balder, workshop, day);
                seen.Add(("Golfen", golfen));
                seen.Add(("Balder", balder));
                Assert.False(golfen == CatPlace.Storage && balder == CatPlace.Storage);
                day.Advance(30);
            }
        }

        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void Nights_AreOnlyAboutCatsWhoLiveHere()
    {
        var workshop = CreateWorkshop();
        Assert.All(Enumerable.Range(2, 60), day => Assert.Null(CatLife.LastNight(workshop, day)));

        for (var day = 4; day < 4 + Cat.VisitsBeforeMovingIn; day++)
            workshop.Balder.Pet(day);
        Assert.All(Enumerable.Range(7, 60).Select(day => CatLife.LastNight(workshop, day)).OfType<string>(), text => Assert.DoesNotContain("Golfen", text));

        // With both of them everything happens sooner or later.
        workshop = CreateShopWithCats();
        Assert.Equal(11, Enumerable.Range(7, 60).Select(day => CatLife.LastNight(workshop, day)).OfType<string>().Distinct().Count());
    }

    // --- Weather ---

    [Fact]
    public void Rain_ComesNowAndThenAndIsTheSameEveryTime()
    {
        var days = Enumerable.Range(1, 100).Where(Weather.IsRainy).ToList();

        Assert.Equal(Weather.FirstRainyDay, days[0]);
        Assert.InRange(days.Count, 12, 40);
        Assert.Equal(days, Enumerable.Range(1, 100).Where(Weather.IsRainy));
    }

    [Fact]
    public void Rain_MakesCustomersStayLonger()
    {
        // The same seed gives the same customers, so only the weather differs.
        var dry = CreateDay(3, CreateWorkshop(), seed: 5);
        var wet = CreateDay(Weather.FirstRainyDay, CreateWorkshop(), seed: 5);
        dry.OpenShop();
        wet.OpenShop();

        Assert.True(wet.NextCustomer!.Patience > dry.NextCustomer!.Patience);
    }

    // --- Symbols above the customers ---

    [Theory]
    [InlineData(ComponentType.Battery, CustomerWish.NoPower)]
    [InlineData(ComponentType.Motherboard, CustomerWish.NoPower)]
    [InlineData(ComponentType.Screen, CustomerWish.Screen)]
    [InlineData(ComponentType.ChargingPort, CustomerWish.Charging)]
    public void CustomerWish_ShowsTheSymptomButNotTheFault(ComponentType fault, CustomerWish expected)
    {
        var job = new RepairJob("Lisa", "Help!", Device.CreateWithFault(DeviceCatalog.PomeloX, fault), 100);

        Assert.Equal(expected, CustomerWishes.Of(new WaitingCustomer(job, 0, 60)));
    }
}
