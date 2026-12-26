using RepairGame.Core.Devices;

namespace RepairGame.Core.Accessories;

/// <summary>Small things on the hooks behind the counter.</summary>
public enum Accessory
{
    Case,
    ScreenGuard,
    Cable,
    PowerBank,
    Sleeve,
    Mouse,
    Controller
}

public record AccessoryInfo(Accessory Type, string Name, int Cost, int Price);

public static class AccessoryCatalog
{
    public static IReadOnlyList<AccessoryInfo> All { get; } =
    [
        new(Accessory.Case, "Case", 45, 129),
        new(Accessory.ScreenGuard, "Screen guard", 25, 79),
        new(Accessory.Cable, "Cable", 35, 99),
        new(Accessory.PowerBank, "Power bank", 110, 249),
        new(Accessory.Sleeve, "Laptop sleeve", 75, 199),
        new(Accessory.Mouse, "Mouse", 60, 149),
        new(Accessory.Controller, "Controller", 95, 229)
    ];

    /// <summary>Nobody puts a phone case on a laptop.</summary>
    public static bool Fits(Accessory type, DeviceModel model) => type switch
    {
        Accessory.Case or Accessory.ScreenGuard => !IsLaptop(model) && !NeedsTv(model),
        Accessory.Sleeve => IsLaptop(model),
        Accessory.Mouse => IsLaptop(model) || NeedsTv(model),
        Accessory.Controller => NeedsTv(model),
        _ => true
    };

    internal static bool IsLaptop(DeviceModel model) => model.Category == DeviceCategory.Laptop;

    internal static bool NeedsTv(DeviceModel model) => model.Category == DeviceCategory.Console && !model.IsHandheld;

    public static AccessoryInfo Get(Accessory type) => All.Single(a => a.Type == type);
}
