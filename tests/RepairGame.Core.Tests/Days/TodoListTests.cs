using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Tests.Days;

public class TodoListTests
{
    private readonly Workshop _workshop = new(new Wallet(5000), PriceList.Default());

    private WorkDay CreateDay(int number) =>
        new(number, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1));

    [Fact]
    public void AnOrdinaryMonday_HasNothingOnTheList() => Assert.Empty(TodoList.For(CreateDay(8), _workshop));

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(7, true)]
    public void Rent_ShowsUpBeforeTheWeekend(int dayNumber, bool isShown) =>
        Assert.Equal(isShown, TodoList.For(CreateDay(dayNumber), _workshop).Any(i => i.Text.StartsWith("Rent")));

    [Fact]
    public void WhatIsUrgent_ComesFirst()
    {
        _workshop.Notes.AddPart(PartKey.For(DeviceCatalog.Qelvo3, ComponentType.Battery), 2);
        _workshop.RentDebt = 600;

        var items = TodoList.For(CreateDay(8), _workshop);

        Assert.Equal(2, items.Count);
        Assert.Contains("600 kr", items[0].Text);
        Assert.Contains("2 part(s)", items[1].Text);
    }

    [Fact]
    public void ABigOrder_ShowsHowFarItHasCome()
    {
        var day = CreateDay(8);
        var order = day.TakeOrder(day.OfferedOrder!);
        Assert.Contains("0 done", Assert.Single(TodoList.For(day, _workshop)).Detail);

        foreach (var job in order.Jobs)
        foreach (var part in job.Device.Components.Where(c => c.IsFaulty || c.IsDirty).ToList())
            job.Device.ReplaceComponent(part.Type);

        Assert.Contains("notice board", Assert.Single(TodoList.For(day, _workshop)).Detail);
    }

    [Fact]
    public void ABoughtPhone_GoesFromFixToSell()
    {
        var phone = _workshop.BuyPhone(new PhoneOffer(
            Device.CreateWithFault(DeviceCatalog.Qelvo3, ComponentType.Battery, FaultType.Broken), "", ""));
        Assert.StartsWith("Fix your own", Assert.Single(TodoList.For(CreateDay(8), _workshop)).Text);

        phone.Device.ReplaceComponent(ComponentType.Battery);
        Assert.Contains("up for sale", Assert.Single(TodoList.For(CreateDay(8), _workshop)).Text);
    }
}

public class MessageLogTests
{
    private readonly MessageLog _log = new();

    [Fact]
    public void TheNewest_ComesFirst_AndOldOnesAreForgotten()
    {
        for (var i = 0; i < MessageLog.MaxMessages + 5; i++)
            _log.Add($"Message {i:00}", "Monday 09:00");

        Assert.Equal(MessageLog.MaxMessages, _log.Messages.Count);
        Assert.Equal("Message 34", _log.Messages[0].Text);
    }

    [Fact]
    public void AMessageThatRepeatsOrGrows_IsOnlyThereOnce()
    {
        _log.Add("Good morning!", "Monday 09:00");
        _log.Add("Good morning!", "Monday 09:01");
        _log.Add("Good morning! The rent is paid.", "Monday 09:01");

        Assert.Equal("Good morning! The rent is paid.", Assert.Single(_log.Messages).Text);
        Assert.Equal(1, _log.UnreadCount);

        _log.MarkAsRead();
        Assert.Equal(0, _log.UnreadCount);
    }

    [Fact]
    public void Hints_AreQuietForAFewDays()
    {
        var hints = new HintMemory();

        Assert.False(hints.TryShow("", 1));
        Assert.True(hints.TryShow("Take the stairs.", 1));
        Assert.False(hints.TryShow("Take the stairs.", 2));
        Assert.True(hints.TryShow("Take the stairs.", 1 + HintMemory.QuietDays));
    }
}
