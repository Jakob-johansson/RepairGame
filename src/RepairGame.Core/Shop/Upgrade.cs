namespace RepairGame.Core.Shop;

/// <param name="Requires">An upgrade that has to come first.</param>
/// <param name="FirstDay">The builders don't offer it before this day, so there is always something new to look forward to.</param>
public record Upgrade(
    UpgradeType Type,
    string Name,
    string Description,
    int Cost,
    int RequiredReputation,
    UpgradeType? Requires = null,
    int FirstDay = 1);
