using RepairGame.Core.Devices;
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

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(1337)]
    public void Generate_UsesCatalogModelWithAllItsComponents(int seed)
    {
        var job = CreateGenerator(seed).Generate();
        var model = job.Device.Model;

        Assert.Contains(model, DeviceCatalog.All);
        Assert.Equal(
            model.Components.OrderBy(t => t),
            job.Device.Components.Select(c => c.Type).OrderBy(t => t));
    }

    [Fact]
    public void Generate_WithSameSeed_GivesSameJob()
    {
        var first = CreateGenerator(7).Generate();
        var second = CreateGenerator(7).Generate();

        Assert.Equal(first.Device.Model, second.Device.Model);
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
    public void Generate_PriceMatchesModelAndBrokenComponent(int seed)
    {
        var prices = PriceList.Default();
        var job = new RepairJobGenerator(new Random(seed), prices).Generate();

        var brokenType = job.Device.Components.Single(c => c.IsBroken).Type;

        Assert.Equal(prices.GetRepairPrice(job.Device.Model, brokenType), job.Price);
    }

    [Fact]
    public void Generate_AppliesPriceMultiplier()
    {
        var prices = PriceList.Default();
        var job = new RepairJobGenerator(new Random(5), prices).Generate(priceMultiplier: 1.2);

        var brokenType = job.Device.Components.Single(c => c.IsBroken).Type;
        var expected = (int)Math.Round(prices.GetRepairPrice(job.Device.Model, brokenType) * 1.2);

        Assert.Equal(expected, job.Price);
    }

    [Fact]
    public void Generate_WithNonPositiveMultiplier_Throws()
    {
        var generator = new RepairJobGenerator(new Random(5), PriceList.Default());

        Assert.Throws<ArgumentOutOfRangeException>(() => generator.Generate(0));
    }
}
