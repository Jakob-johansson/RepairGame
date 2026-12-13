using RepairGame.Core.Jobs;

namespace RepairGame.Core.Tests.Jobs;

public class RepairJobGeneratorTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(1337)]
    public void Generate_CreatesDeviceWithExactlyOneBrokenComponent(int seed)
    {
        var generator = new RepairJobGenerator(new Random(seed));

        var job = generator.Generate();

        Assert.Single(job.Device.Components, c => c.IsBroken);
    }

    [Fact]
    public void Generate_WithSameSeed_GivesSameJob()
    {
        var first = new RepairJobGenerator(new Random(7)).Generate();
        var second = new RepairJobGenerator(new Random(7)).Generate();

        Assert.Equal(first.CustomerName, second.CustomerName);
        Assert.Equal(first.Complaint, second.Complaint);
        Assert.Equal(
            first.Device.Components.Single(c => c.IsBroken).Type,
            second.Device.Components.Single(c => c.IsBroken).Type);
    }

    [Fact]
    public void Generate_GivesCustomerAComplaint()
    {
        var job = new RepairJobGenerator(new Random(3)).Generate();

        Assert.False(string.IsNullOrWhiteSpace(job.Complaint));
    }
}