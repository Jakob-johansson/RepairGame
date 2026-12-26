using RepairGame.Core.Bookings;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Tests.Bookings;

public class BookingTests
{
    private const int HalfPastTen = 10 * 60 + 30;

    private static Workshop CreateWorkshop(bool hasPage = true)
    {
        var workshop = new Workshop(new Wallet(10_000), PriceList.Default(), new Reputation(50));
        if (hasPage)
            workshop.BuyUpgrade(UpgradeType.BookingPage);
        return workshop;
    }

    private static WorkDay CreateDay(Workshop workshop, int dayNumber = 1, int seed = 1, double quickFixChance = 0)
    {
        var random = new Random(seed);
        return new WorkDay(dayNumber, workshop, new RepairJobGenerator(random, PriceList.Default(), quickFixChance), random);
    }

    private static Booking AddBooking(Workshop workshop, int day, int minute = HalfPastTen, bool isAccepted = false)
    {
        var device = Device.CreateWithFault(DeviceCatalog.PomeloX, ComponentType.Battery);
        var booking = new Booking(new RepairJob("Agneta", "It dies after an hour.", device, 500), day, minute, isAccepted);
        workshop.Bookings.Add(booking);
        return booking;
    }

    [Fact]
    public void WithoutTheUpgrade_NobodyBooks()
    {
        var workshop = CreateWorkshop(hasPage: false);

        CreateDay(workshop);

        Assert.Empty(workshop.Bookings.Requests);
    }

    [Fact]
    public void Requests_AreForTheDaysAhead_AndNeverQuickFixes()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var workshop = CreateWorkshop();
            CreateDay(workshop, dayNumber: 4, seed, quickFixChance: 0.3);

            var requests = workshop.Bookings.Requests.ToList();
            Assert.InRange(requests.Count, 1, 2);
            Assert.All(requests, b =>
            {
                Assert.InRange(b.Day, 5, 9);
                Assert.InRange(b.Minute, 10 * 60, 15 * 60);
                Assert.False(b.Job.IsQuickFix);
            });
            Assert.Equal(requests.Count, requests.Select(b => (b.Day, b.Minute)).Distinct().Count());
        }
    }

    [Fact]
    public void AcceptedCustomer_ComesInAtTheRightTime()
    {
        var workshop = CreateWorkshop();
        var booking = AddBooking(workshop, day: 2);
        workshop.Bookings.Accept(booking);
        var day = CreateDay(workshop, dayNumber: 2);
        day.OpenShop();

        day.Advance(HalfPastTen - WorkDay.OpeningTime - 1);
        Assert.DoesNotContain(day.Queue, c => c.HasBooked);

        day.Advance(1);
        var customer = Assert.Single(day.Queue, c => c.HasBooked);
        Assert.Equal(booking.Job, customer.Job);
        Assert.True(customer.HasNewJob);
        Assert.Empty(workshop.Bookings.Accepted);
    }

    [Fact]
    public void UnansweredRequest_DisappearsWithoutHurting()
    {
        var workshop = CreateWorkshop();
        var booking = AddBooking(workshop, day: 2);

        CreateDay(workshop, dayNumber: 2);

        Assert.DoesNotContain(booking, workshop.Bookings.Requests);
        Assert.Equal(50, workshop.Reputation.Value);
    }

    [Fact]
    public void ForgottenBooking_CostsReputation()
    {
        var workshop = CreateWorkshop();
        AddBooking(workshop, day: 2, isAccepted: true);

        CreateDay(workshop, dayNumber: 3);

        Assert.Empty(workshop.Bookings.Accepted);
        Assert.Equal(50 - Reputation.SentHomePenalty, workshop.Reputation.Value);
    }

    [Fact]
    public void Decline_RemovesTheRequest()
    {
        var workshop = CreateWorkshop();
        var booking = AddBooking(workshop, day: 2);

        workshop.Bookings.Decline(booking);

        Assert.Empty(workshop.Bookings.Requests);
        Assert.Throws<InvalidOperationException>(() => workshop.Bookings.Accept(booking));
        Assert.Equal(50, workshop.Reputation.Value);
    }

    [Fact]
    public void ADay_CanBeFull()
    {
        var workshop = CreateWorkshop();
        for (var i = 0; i < BookingCalendar.MaxPerDay; i++)
            AddBooking(workshop, day: 2, HalfPastTen + 30 * i, isAccepted: true);

        Assert.False(workshop.Bookings.CanAccept(AddBooking(workshop, day: 2, minute: 14 * 60)));
        Assert.True(workshop.Bookings.CanAccept(AddBooking(workshop, day: 3)));
    }

    [Fact]
    public void AFullDay_CanBecomeAnotherDay()
    {
        var workshop = CreateWorkshop();
        for (var i = 0; i < BookingCalendar.MaxPerDay; i++)
        {
            AddBooking(workshop, day: 2, HalfPastTen + 30 * i, isAccepted: true);
            AddBooking(workshop, day: 4, HalfPastTen + 30 * i, isAccepted: true);
        }
        workshop.DaysOff.Add(3);
        var booking = AddBooking(workshop, day: 2, minute: 14 * 60);

        var otherDay = workshop.Bookings.FindOtherDay(booking, workshop.DaysOff);
        workshop.Bookings.AcceptOn(booking, otherDay);

        Assert.Equal(5, booking.Day); // day 3 is a day off, and day 4 is full too
        Assert.True(booking.IsAccepted);
    }

    [Fact]
    public void Requests_AreNeverForAFullDay()
    {
        for (var seed = 0; seed < 30; seed++)
        {
            var workshop = CreateWorkshop();
            for (var i = 0; i < BookingCalendar.MaxPerDay; i++)
                AddBooking(workshop, day: 2, HalfPastTen + 30 * i, isAccepted: true);

            CreateDay(workshop, dayNumber: 1, seed);

            Assert.DoesNotContain(workshop.Bookings.Requests, b => b.Day == 2);
        }
    }

    [Fact]
    public void Requests_DoNotPileUp()
    {
        var workshop = CreateWorkshop();

        for (var seed = 0; seed < 10; seed++)
            CreateDay(workshop, dayNumber: 1, seed);

        Assert.Equal(BookingCalendar.MaxRequests, workshop.Bookings.Requests.Count());
    }

    [Fact]
    public void Bookings_AreSaved()
    {
        var workshop = CreateWorkshop();
        AddBooking(workshop, day: 2, isAccepted: true);
        AddBooking(workshop, day: 3);

        var json = SaveGameSerializer.ToJson(SaveGameMapper.Capture(workshop, 1, 0));
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(json), PriceList.Default()).Bookings;

        var accepted = Assert.Single(loaded.Accepted);
        Assert.Equal((2, HalfPastTen, "Agneta", 500), (accepted.Day, accepted.Minute, accepted.Job.CustomerName, accepted.Job.Price));
        Assert.True(accepted.Job.Device.GetComponent(ComponentType.Battery).IsBroken);
        Assert.Equal(3, Assert.Single(loaded.Requests).Day);
    }
}
