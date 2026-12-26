using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Jobs;

public class WhiteLieTests
{
    private readonly Workshop _workshop = new(new Wallet(20000), PriceList.Default(), new Reputation(40));

    private static RepairJob Honest(string name, ComponentType part, FaultType fault = FaultType.Broken) =>
        new(name, "It fell into the sink.", Device.CreateWithFault(DeviceCatalog.Qelvo3, part, fault), 400);

    /// <summary>A day where somebody comes to fetch a repaired phone, and wasn't honest about it.</summary>
    private WorkDay CreatePickup(string name)
    {
        var job = WhiteLies.Hide(Honest(name, ComponentType.Battery, FaultType.Corroded), new Random(1))!;
        var repair = new HandsOnRepair(job, _workshop, new Random(1));
        repair.Heat();
        repair.Open();
        Assert.Contains(job.Lie!.Trace, repair.RemoveShield().Message);
        repair.Clean(ComponentType.Battery);
        repair.AttachShield();
        repair.Glue();
        repair.Close();
        Assert.True(job.IsDone);

        _workshop.DropOff(job, 10, WorkDay.OpeningTime);
        var day = new WorkDay(10, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1));
        day.OpenShop();
        for (var i = 0; i < 60 && day.NextCustomer?.Pickup is null; i++)
        {
            if (day.CanTurnAwayNextCustomer)
                day.TurnAwayNextCustomer();
            else
                day.Advance(1);
        }

        Assert.Equal(job, day.NextCustomer!.Job);
        return day;
    }

    [Fact]
    public void ALie_NeverGivesItselfAway_AndTheTicketHasNoRoomForIt()
    {
        var job = WhiteLies.Hide(Honest("Lisa", ComponentType.Battery, FaultType.Corroded), new Random(1))!;
        Assert.Equal(LieKind.Water, job.Lie!.Kind);
        Assert.DoesNotContain("sink", job.Complaint);
        Assert.EndsWith(job.Lie.Claim, job.Complaint);
        Assert.DoesNotContain(job.Lie.Claim, job.ShortComplaint);
        Assert.True(job.IsTricky);
    }

    [Fact]
    public void OnlyThoseWithSomethingToHide_Lie()
    {
        Assert.Equal(LieKind.Dropped, WhiteLies.Hide(Honest("Lisa", ComponentType.Screen), new Random(1))!.Lie!.Kind);
        Assert.Equal(LieKind.Tinkered, WhiteLies.Hide(Honest("Lisa", ComponentType.Battery), new Random(1))!.Lie!.Kind);
        Assert.Null(WhiteLies.Hide(Honest("Lisa", ComponentType.ChargingPort, FaultType.Dirty), new Random(1)));

        var cracked = Honest("Lisa", ComponentType.Screen);
        cracked.Device.GetComponent(ComponentType.Screen).IsCracked = true; // everybody can see that it was dropped
        Assert.Null(WhiteLies.Hide(cracked, new Random(1)));
    }

    [Theory]
    [InlineData(TruthTalk.SayNothing, 0, 0, false)]
    [InlineData(TruthTalk.TellThem, 0, WhiteLies.RelievedBonus, true)]
    [InlineData(TruthTalk.ChargeExtra, 60, 0, false)]
    public void SomebodyWhoIsAshamed_IsGladToTalkAboutIt(TruthTalk talk, int extra, int bonus, bool isHonest)
    {
        var day = CreatePickup("Lisa");
        var (cash, stars) = (_workshop.Wallet.Balance, _workshop.Reputation.Value);
        var job = day.NextCustomer!.Job;
        Assert.NotNull(day.LieToTalkAbout);

        var answer = day.HandBackPickup(talk)!;
        Assert.True(answer.IsGood);
        Assert.Equal(cash + job.Price + job.Tip + extra, _workshop.Wallet.Balance);
        Assert.Equal(stars + Reputation.HappyCustomerBonus + bonus, _workshop.Reputation.Value);
        Assert.Equal(isHonest, _workshop.Customers.IsHonest("Lisa"));
    }

    [Theory]
    [InlineData(TruthTalk.SayNothing, WhiteLies.DiscreetBonus, true)]
    [InlineData(TruthTalk.TellThem, 0, false)]
    [InlineData(TruthTalk.ChargeExtra, -WhiteLies.OffendedPenalty, false)]
    public void SomebodyWhoIsProud_WouldRatherNot(TruthTalk talk, int bonus, bool isGood)
    {
        var day = CreatePickup("Bengt");
        var (cash, stars) = (_workshop.Wallet.Balance, _workshop.Reputation.Value);
        var job = day.NextCustomer!.Job;

        Assert.Equal(isGood, day.HandBackPickup(talk)!.IsGood);
        Assert.Equal(cash + job.Price + job.Tip, _workshop.Wallet.Balance);
        Assert.Equal(stars + Reputation.HappyCustomerBonus + bonus, _workshop.Reputation.Value);
        Assert.False(_workshop.Customers.IsHonest("Bengt"));
    }

    [Fact]
    public void WhatWasFound_AndWhoIsHonest_IsSaved()
    {
        CreatePickup("Lisa").HandBackPickup(TruthTalk.TellThem);
        var job = WhiteLies.Hide(Honest("Hugo", ComponentType.Battery), new Random(1))!;
        _workshop.DropOff(job, 12, 600);
        job.IsLieFound = true;

        var loaded = SaveGameMapper.RestoreWorkshop(
            SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 1, 0, []))), PriceList.Default());
        Assert.True(loaded.Customers.IsHonest("Lisa"));
        Assert.Equal(job.Lie, loaded.RepairShelf.Single().Job.Lie);
        Assert.True(loaded.RepairShelf.Single().Job.IsLieFound);
    }

    [Fact]
    public void Customers_OnlyLieFromDaySix_AndNeverWhenTheyAreHonest()
    {
        List<RepairJob> Visit(int number)
        {
            var random = new Random(number);
            var generator = new RepairJobGenerator(random, PriceList.Default()) { WhiteLieChance = 1, MoistureChance = 0.3 };
            var day = new WorkDay(number, _workshop, generator, random);
            day.OpenShop();
            var jobs = new List<RepairJob>();
            while (!day.IsClosed)
            {
                while (day.CanTurnAwayNextCustomer)
                {
                    jobs.Add(day.NextCustomer!.Job);
                    day.TurnAwayNextCustomer();
                }
                day.Advance(5);
            }
            return jobs;
        }

        Assert.All(Enumerable.Range(1, 5).SelectMany(Visit), j => Assert.Null(j.Lie));
        var later = Enumerable.Range(6, 10).SelectMany(Visit).ToList();
        Assert.Contains(later, j => j.Lie is not null);

        foreach (var name in later.Select(j => j.CustomerName).Distinct().ToList())
            _workshop.Customers.RecordHonesty(name);
        Assert.All(Enumerable.Range(16, 5).SelectMany(Visit).Where(j => _workshop.Customers.IsHonest(j.CustomerName)), j => Assert.Null(j.Lie));
    }

    [Fact]
    public void EveryPersonality_IsAmongTheCustomers() =>
        Assert.Equal(6, RepairJobGenerator.CustomerNames.Count(WhiteLies.IsProud));
}
