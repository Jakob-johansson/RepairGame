using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Tests.Jobs;

public class RepairJobGeneratorTests
{
    private static RepairJobGenerator CreateGenerator(int seed, double quickFixChance = 0) =>
        new(new Random(seed), PriceList.Default(), quickFixChance);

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
        var first = CreateGenerator(7, quickFixChance: 0.5).Generate();
        var second = CreateGenerator(7, quickFixChance: 0.5).Generate();

        Assert.Equal(first.Device.Model, second.Device.Model);
        Assert.Equal(first.CustomerName, second.CustomerName);
        Assert.Equal(first.Complaint, second.Complaint);
        Assert.Equal(first.Price, second.Price);
        Assert.Equal(first.IsQuickFix, second.IsQuickFix);
    }

    [Fact]
    public void EveryDevice_CanComeInWithABrokenScreen_WithAndWithoutCracks()
    {
        foreach (var model in DeviceCatalog.All.Where(m => m.Components.Contains(ComponentType.Screen)))
        {
            var generator = CreateGenerator(5);
            var screens = Enumerable.Range(0, 200)
                .Select(_ => generator.Generate(offeredModels: [model]).Device.GetComponent(ComponentType.Screen))
                .Where(screen => screen.IsBroken)
                .ToList();

            Assert.Contains(screens, screen => screen.IsCracked);
            Assert.Contains(screens, screen => !screen.IsCracked);
        }
    }

    [Fact]
    public void ANewScreen_HasNoCracks()
    {
        var screen = new Component(ComponentType.Screen);
        screen.Break();
        Assert.True(screen.IsCracked);

        screen.Replace();
        Assert.False(screen.IsCracked);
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
        var job = new RepairJobGenerator(new Random(seed), prices, quickFixChance: 0).Generate();

        var brokenType = job.Device.Components.Single(c => c.IsBroken).Type;

        Assert.Equal(prices.GetRepairPrice(job.Device.Model, brokenType), job.Price);
    }

    [Fact]
    public void Generate_AppliesPriceMultiplier()
    {
        var prices = PriceList.Default();
        var job = new RepairJobGenerator(new Random(5), prices, quickFixChance: 0).Generate(priceMultiplier: 1.2);

        var brokenType = job.Device.Components.Single(c => c.IsBroken).Type;
        var expected = (int)Math.Round(prices.GetRepairPrice(job.Device.Model, brokenType) * 1.2);

        Assert.Equal(expected, job.Price);
    }

    [Fact]
    public void Generate_WithNonPositiveMultiplier_Throws()
    {
        var generator = CreateGenerator(5);

        Assert.Throws<ArgumentOutOfRangeException>(() => generator.Generate(0));
    }

    [Fact]
    public void QuickFixJob_HasDirtyChargingPortAndQuickFixPrice()
    {
        var prices = PriceList.Default();
        var job = new RepairJobGenerator(new Random(5), prices, quickFixChance: 1).Generate();

        Assert.True(job.IsQuickFix);
        Assert.True(job.Device.GetComponent(ComponentType.ChargingPort).IsDirty);
        Assert.DoesNotContain(job.Device.Components, c => c.IsBroken);
        Assert.Equal(prices.QuickFixPrice, job.Price);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(1337)]
    public void Generate_OnlyBreaksOfferedComponents(int seed)
    {
        var job = CreateGenerator(seed).Generate(offeredRepairs: new[] { ComponentType.Battery });

        Assert.Equal(ComponentType.Battery, job.Device.Components.Single(c => c.IsBroken).Type);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(1337)]
    public void Generate_CanBreakTwoPartsForASharedPrice(int seed)
    {
        var prices = PriceList.Default();
        var job = CreateGenerator(seed).Generate(twoFaultsChance: 1);
        var broken = job.Device.Components.Where(c => c.IsBroken).Select(c => c.Type).ToList();

        Assert.Equal(2, broken.Count);
        Assert.True(job.HasSecondComplaint);
        Assert.StartsWith(job.ShortComplaint, job.Complaint);
        Assert.DoesNotContain(RepairJob.OneMoreThing, job.ShortComplaint);

        var separately = broken.Sum(type => prices.GetRepairPrice(job.Device.Model, type));
        Assert.Equal((int)Math.Round(separately * RepairJobGenerator.TwoFaultsDiscount), job.Price);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    public void Customers_DoNotComeBackRightAway(int seed)
    {
        var generator = CreateGenerator(seed, quickFixChance: 0.3);
        var names = Enumerable.Range(0, 200).Select(_ => generator.Generate(twoFaultsChance: 0.2).CustomerName).ToList();

        for (var i = 0; i < names.Count; i++)
            Assert.DoesNotContain(names[i], names.Skip(i + 1).Take(RepairJobGenerator.VisitsBetween));
        Assert.Equal(RepairJobGenerator.CustomerNames.Count, names.Distinct().Count());
    }

    [Fact]
    public void BusyCustomers_AreNotPicked()
    {
        var generator = CreateGenerator(3);
        var busy = RepairJobGenerator.CustomerNames.Take(6).ToList();

        for (var i = 0; i < 100; i++)
            Assert.DoesNotContain(generator.PickCustomerName(busy), busy);
    }

    [Fact]
    public void WhenEverybodyIsBusy_SomebodyStillComes()
    {
        Assert.Contains(CreateGenerator(3).PickCustomerName(RepairJobGenerator.CustomerNames), RepairJobGenerator.CustomerNames);
    }
}
