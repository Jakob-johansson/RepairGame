using RepairGame.Core.Economy;

namespace RepairGame.Core.Tests.Economy;

public class WalletTests
{
    [Fact]
    public void Earn_IncreasesBalance()
    {
        var wallet = new Wallet(100);

        wallet.Earn(50);

        Assert.Equal(150, wallet.Balance);
    }

    [Fact]
    public void Spend_DecreasesBalance()
    {
        var wallet = new Wallet(100);

        wallet.Spend(40);

        Assert.Equal(60, wallet.Balance);
    }

    [Fact]
    public void Spend_MoreThanBalance_ThrowsAndKeepsBalance()
    {
        var wallet = new Wallet(100);

        Assert.Throws<InvalidOperationException>(() => wallet.Spend(101));
        Assert.Equal(100, wallet.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void EarnAndSpend_WithNonPositiveAmount_Throw(int amount)
    {
        var wallet = new Wallet(100);

        Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Earn(amount));
        Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Spend(amount));
    }

    [Fact]
    public void Constructor_WithNegativeBalance_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(-1));
    }
}