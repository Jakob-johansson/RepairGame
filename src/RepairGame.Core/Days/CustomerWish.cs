using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;

namespace RepairGame.Core.Days;

/// <summary>What a customer is here for, shown as a symbol above their head.</summary>
public enum CustomerWish
{
    Pickup,
    Buying,
    Promise,
    NoPower,
    Screen,
    Charging,
    Camera,
    Keyboard,
    Heat,
    Apps,
    Game,
    Pulse,
    Water
}

public static class CustomerWishes
{
    /// <summary>
    /// The symptom and never the fault, so there is still something to diagnose:
    /// a dead phone can be the battery or the motherboard, and one that won't charge may only have lint in the port.
    /// </summary>
    public static CustomerWish Of(WaitingCustomer customer)
    {
        if (customer.IsPickup)
            return CustomerWish.Pickup;

        if (customer.IsBuying)
            return customer.Errand is null ? CustomerWish.Buying : CustomerWish.Promise;

        return Of(customer.Job);
    }

    public static CustomerWish Of(RepairJob job) =>
        job.AppHelp is not null ? CustomerWish.Apps : Diagnosis.VagueWish(job) ?? SymptomOf(job.Device);

    public static CustomerWish SymptomOf(Device device)
    {
        var part = device.Components.FirstOrDefault(c => c.HasFault);
        return Of(part?.Type, part?.Need ?? FaultType.Broken);
    }

    public static CustomerWish Of(ComponentType? part, FaultType fault = FaultType.Broken) => part switch
    {
        _ when fault == FaultType.Leaking => CustomerWish.Water,
        ComponentType.Screen => CustomerWish.Screen,
        ComponentType.ChargingPort => CustomerWish.Charging,
        ComponentType.Camera => CustomerWish.Camera,
        ComponentType.Keyboard => CustomerWish.Keyboard,
        ComponentType.Fan => CustomerWish.Heat,
        ComponentType.Stick or ComponentType.CartridgeSlot or ComponentType.DiscDrive => CustomerWish.Game,
        ComponentType.Crown or ComponentType.Sensor => CustomerWish.Pulse,
        _ => CustomerWish.NoPower
    };
}
