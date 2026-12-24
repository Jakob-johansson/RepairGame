namespace RepairGame.Core.Devices;

public record DeviceModel(
    string Id,
    string Name,
    DeviceCategory Category,
    PriceTier Tier,
    IReadOnlyList<ComponentType> Components)
{
    /// <summary>Laptops have a screwed-on cover. Phones and tablets are glued, with a shield inside.</summary>
    public bool IsScrewed => Category == DeviceCategory.Laptop;
}
