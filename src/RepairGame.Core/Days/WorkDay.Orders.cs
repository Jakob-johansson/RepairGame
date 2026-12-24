using RepairGame.Core.Town;

namespace RepairGame.Core.Days;

/// <summary>The big orders from the notice board, see <see cref="WeeklyOrders"/>.</summary>
public partial class WorkDay
{
    /// <summary>What happened to an order that ran out of time last night, or null.</summary>
    public string? LateOrder { get; private set; }

    public WeeklyOrder? OfferedOrder => WeeklyOrders.Offered(_workshop, DayNumber);

    public int PayForOrder(WeeklyOrder order) => _workshop.PayForOrder(order);

    /// <summary>Carries the devices home. They are on the bench from now on.</summary>
    public ActiveOrder TakeOrder(WeeklyOrder order)
    {
        if (OfferedOrder != order)
            throw new InvalidOperationException("That order is not on the board.");

        return _workshop.StartOrder(order, DayNumber, _random);
    }

    public bool CanDeliverOrder => _workshop.ActiveOrder is { IsDone: true };

    /// <returns>What the player was paid.</returns>
    public int DeliverOrder()
    {
        if (!CanDeliverOrder)
            throw new InvalidOperationException("There is no finished order to deliver.");

        var order = _workshop.ActiveOrder!.Order;
        var pay = _workshop.FinishOrder(DayNumber);
        Report.RecordOrder(pay);
        _workshop.Reputation.RecordGoodDeed(WeeklyOrders.ReputationBonus);
        _workshop.AddKeepsake(order.Keepsake);
        _workshop.Diary.Remember($"Finished the big order: {order.Title}.");
        return pay;
    }

    // Everything that works is paid for. Nobody is angry about the rest, they just need their things back.
    private void CollectLateOrder()
    {
        if (_workshop.ActiveOrder is not { } active || DayNumber <= active.DueDay)
            return;

        if (active.IsDone)
        {
            LateOrder = $"{active.Order.Sender} came by for the finished order: +{DeliverOrder()} kr.";
            return;
        }

        var pay = _workshop.FinishOrder(DayNumber, isComplete: false);
        Report.RecordOrder(pay);
        LateOrder = $"The week is over, so {active.Order.Sender} picked up the order. They paid {pay} kr for what was done.";
    }
}
