using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Shop;

public class ReputationTests
{
    [Fact]
    public void NewReputation_StartsAtStartingValue()
    {
        var reputation = new Reputation();

        Assert.Equal(Reputation.StartingValue, reputation.Value);
        Assert.Equal(1.5, reputation.Stars);
    }

    [Fact]
    public void HappyCustomer_IncreasesReputation()
    {
        var reputation = new Reputation(40);

        reputation.RecordHappyCustomer();

        Assert.Equal(40 + Reputation.HappyCustomerBonus, reputation.Value);
    }

    [Theory]
    [InlineData(Reputation.KnownFrom, 2)]
    [InlineData(Reputation.FamousFrom, 1)]
    public void HappyCustomer_CountsForLess_WhenTheShopIsWellKnown(int start, int expected)
    {
        var reputation = new Reputation(start);

        reputation.RecordHappyCustomer();

        Assert.Equal(start + expected, reputation.Value);
    }

    [Fact]
    public void CustomersGivingUp_DecreaseReputationPerCustomer()
    {
        var reputation = new Reputation(50);

        reputation.RecordCustomersGaveUp(2);

        Assert.Equal(50 - 2 * Reputation.GaveUpPenalty, reputation.Value);
    }

    [Fact]
    public void Reputation_NeverGoesAboveMax()
    {
        var reputation = new Reputation(99);

        reputation.RecordHappyCustomer();

        Assert.Equal(Reputation.Max, reputation.Value);
    }

    [Fact]
    public void Reputation_NeverGoesBelowMin()
    {
        var reputation = new Reputation(2);

        reputation.RecordCustomersGaveUp(1);

        Assert.Equal(Reputation.Min, reputation.Value);
    }

    [Fact]
    public void ZeroCustomers_DoesNotChangeReputation()
    {
        var reputation = new Reputation(50);

        reputation.RecordCustomersGaveUp(0);
        reputation.RecordCustomersSentHome(0);

        Assert.Equal(50, reputation.Value);
    }

    [Fact]
    public void NegativeCount_Throws()
    {
        var reputation = new Reputation();

        Assert.Throws<ArgumentOutOfRangeException>(() => reputation.RecordCustomersGaveUp(-1));
    }

    [Fact]
    public void HigherReputation_GivesBetterPricesAndMoreCustomers()
    {
        var low = new Reputation(20);
        var high = new Reputation(80);

        Assert.True(high.PriceMultiplier > low.PriceMultiplier);
        Assert.True(high.ArrivalGapMultiplier < low.ArrivalGapMultiplier);
    }

    [Fact]
    public void AngryCustomer_CostsMoreThanMissedPickup()
    {
        var missed = new Reputation(50);
        var angry = new Reputation(50);

        missed.RecordMissedPickup();
        angry.RecordAngryCustomer();

        Assert.True(missed.Value < 50);
        Assert.True(angry.Value < missed.Value);
    }

    [Theory]
    [InlineData(Reputation.Min, 0.9, 1.5)]
    [InlineData(Reputation.Max, 1.2, 1.0)]
    public void Multipliers_StayWithinWhatTheBalanceIsBuiltFor(int value, double price, double gap)
    {
        var reputation = new Reputation(value);

        Assert.Equal(price, reputation.PriceMultiplier, 3);
        Assert.Equal(gap, reputation.ArrivalGapMultiplier, 3);
    }
}
