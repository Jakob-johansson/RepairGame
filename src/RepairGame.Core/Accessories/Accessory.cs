namespace RepairGame.Core.Accessories;

/// <summary>Small things on the hooks behind the counter.</summary>
public enum Accessory
{
    Case,
    ScreenGuard,
    Cable,
    PowerBank
}

public record AccessoryInfo(Accessory Type, string Name, int Cost, int Price);

public static class AccessoryCatalog
{
    public static IReadOnlyList<AccessoryInfo> All { get; } =
    [
        new(Accessory.Case, "Case", 45, 129),
        new(Accessory.ScreenGuard, "Screen guard", 25, 79),
        new(Accessory.Cable, "Cable", 35, 99),
        new(Accessory.PowerBank, "Power bank", 110, 249)
    ];

    public static AccessoryInfo Get(Accessory type) => All.Single(a => a.Type == type);
}
