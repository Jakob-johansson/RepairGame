using RepairGame.Core.Devices;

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
    Heat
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

        return SymptomOf(customer.Job.Device);
    }

    public static CustomerWish SymptomOf(Device device)
    {
        var fault = device.Components.FirstOrDefault(c => c.IsBroken || c.IsDirty)?.Type;
        return fault switch
        {
            ComponentType.Screen => CustomerWish.Screen,
            ComponentType.ChargingPort => CustomerWish.Charging,
            ComponentType.Camera => CustomerWish.Camera,
            ComponentType.Keyboard => CustomerWish.Keyboard,
            ComponentType.Fan => CustomerWish.Heat,
            _ => CustomerWish.NoPower
        };
    }
}
