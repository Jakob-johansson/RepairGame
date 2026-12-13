using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Tests.Jobs;

public class RepairJobGeneratorTests
{
    private static RepairJobGenerator CreateGenerator(int seed) =>
        new(new Random(seed), PriceList.Default());

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(1337)]
    public void Generate_CreatesDeviceWithExactlyOneBrokenComponent(int seed)
    {
        var job = CreateGenerator(seed).Generate();

        Assert.Single(job.Device.Components, c => c.IsBroken);
    }

    [Fact]
    public void Generate_WithSameSeed_GivesSameJob()
    {
        var first = CreateGenerator(7).Generate();
        var second = CreateGenerator(7).Generate();

        Assert.Equal(first.CustomerName, second.CustomerName);
        Assert.Equal(first.Complaint, second.Complaint);
        Assert.Equal(first.Price, second.Price);
    }

    [Fact]
    public void Generate_GivesCustomerAComplaint()
    {
        var job = CreateGenerator(3).Generate();

        Assert.False(string.IsNullOrWhiteSpace(job.Complaint));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(1337)]
    public void Generate_PriceMatchesBrokenComponent(int seed)
    {
        var prices = PriceList.Default();
        var job = new RepairJobGenerator(new Random(seed), prices).Generate();

        var brokenType = job.Device.Components.Single(c => c.IsBroken).Type;

        Assert.Equal(prices.GetRepairPrice(brokenType), job.Price);
    }
}