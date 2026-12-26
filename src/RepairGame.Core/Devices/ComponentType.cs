namespace RepairGame.Core.Devices;

public enum ComponentType
{
    Battery,
    Screen, 
    ChargingPort,
    Motherboard,
    Camera,
    Keyboard,
    Fan,

    // Only in game consoles.
    Stick,
    CartridgeSlot,
    DiscDrive,
    PowerSupply
}

public static class ComponentNames
{
    /// <summary>For the middle of a sentence, like "charging port".</summary>
    public static string Name(this ComponentType type) => type switch
    {
        ComponentType.ChargingPort => "charging port",
        ComponentType.CartridgeSlot => "game slot",
        ComponentType.DiscDrive => "disc drive",
        ComponentType.PowerSupply => "power supply",
        _ => type.ToString().ToLowerInvariant()
    };
}
