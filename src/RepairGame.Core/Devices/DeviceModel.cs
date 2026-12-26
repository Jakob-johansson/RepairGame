namespace RepairGame.Core.Devices;

public record DeviceModel(
    string Id,
    string Name,
    DeviceCategory Category,
    PriceTier Tier,
    IReadOnlyList<ComponentType> Components)
{
    /// <summary>The first day anybody in town owns one. Models that Dad already repaired are there from day 1.</summary>
    public int FirstDay { get; init; } = 1;

    /// <summary>Laptops, consoles and watches have a screwed-on cover. Phones and tablets are glued, with a shield inside.</summary>
    public bool IsScrewed => Category is DeviceCategory.Laptop or DeviceCategory.Console or DeviceCategory.Watch;

    /// <summary>The screws are so small that it needs a magnifying glass, and there is a seal below its back.</summary>
    public bool IsWatch => Category == DeviceCategory.Watch;

    /// <summary>Phones and tablets for sale stand in the window. Everything else lies in the display case.</summary>
    public bool StandsInWindow => Category is DeviceCategory.Phone or DeviceCategory.Tablet;

    /// <summary>A console with its own screen, and not one that needs a TV.</summary>
    public bool IsHandheld => Category == DeviceCategory.Console && Components.Contains(ComponentType.Screen);

    /// <summary>The fan sits right on the chip, with paste between them that has to be new every time.</summary>
    public bool HasPaste => Category == DeviceCategory.Console && Components.Contains(ComponentType.Fan);

    /// <summary>Where the power comes from. It goes out first and in last.</summary>
    public ComponentType PowerPart => Components.Contains(ComponentType.PowerSupply) ? ComponentType.PowerSupply : ComponentType.Battery;
}
