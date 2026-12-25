using RepairGame.Core.Accessories;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Days;

public class TomorrowListTests
{
    private readonly Workshop _workshop = new(new Wallet(20000), PriceList.Default());

    private WorkDay CreateDay(int number, Workshop? workshop = null)
    {
        var random = new Random(1);
        return new WorkDay(number, workshop ?? _workshop, new RepairJobGenerator(random, PriceList.Default()), random);
    }

    private RepairJob DropOff(ComponentType fault, int pickupDay)
    {
        var job = new RepairJob("Hugo", "It won't turn on.", Device.CreateWithFault(DeviceCatalog.PomeloX, fault), 500);
        _workshop.DropOff(job, pickupDay, 600);
        return job;
    }

    [Fact]
    public void AQuietEvening_HasNothingOnTheList() =>
        Assert.Empty(TomorrowList.For(CreateDay(4), _workshop));

    [Fact]
    public void AMissingPart_IsOnlyMentionedWhenTheMeterHasFoundIt()
    {
        var day = CreateDay(4);
        var job = DropOff(ComponentType.Screen, 5);
        var item = Assert.Single(TomorrowList.For(day, _workshop));
        Assert.True(item.IsUrgent);
        Assert.Contains("isn't done", item.Text);

        job.Device.GetComponent(ComponentType.Screen).Test();
        Assert.Contains("screen", TomorrowList.For(day, _workshop)[0].Text);

        _workshop.OrderParts(PartKey.For(DeviceCatalog.PomeloX, ComponentType.Screen), 1);
        Assert.Contains("isn't done", TomorrowList.For(day, _workshop)[0].Text);
    }

    [Fact]
    public void WhatIsPickedUpLater_IsNotOnTheList()
    {
        DropOff(ComponentType.Battery, 7);
        Assert.Empty(TomorrowList.For(CreateDay(4), _workshop));
    }

    [Fact]
    public void Rent_IsUrgentWhenThereIsNotEnoughMoney()
    {
        var poor = new Workshop(new Wallet(10), PriceList.Default());
        Assert.True(TomorrowList.For(CreateDay(7, poor), poor)[0].IsUrgent);
        Assert.False(TomorrowList.For(CreateDay(7), _workshop)[0].IsUrgent);
        Assert.Contains("tomorrow night", TomorrowList.For(CreateDay(6), _workshop)[^1].Text);
    }

    [Fact]
    public void DeliveriesAndNewRepairs_AreOnTheList()
    {
        var day = CreateDay(RepairServices.ScreenUnlockDay - 1);
        _workshop.OrderAccessories(Accessory.Cable, 3);

        var texts = TomorrowList.For(day, _workshop).Select(i => i.Text).ToList();

        Assert.Contains(texts, t => t.Contains("3 thing(s)"));
        Assert.Contains(texts, t => t.Contains("screen"));
    }
}
