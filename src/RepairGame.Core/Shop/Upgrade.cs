namespace RepairGame.Core.Shop;

/// <param name="Requires">An upgrade that has to come first.</param>
public record Upgrade(
    UpgradeType Type,
    string Name,
    string Description,
    int Cost,
    int RequiredReputation,
    UpgradeType? Requires = null);
