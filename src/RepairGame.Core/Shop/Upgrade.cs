namespace RepairGame.Core.Shop;

public record Upgrade(
    UpgradeType Type,
    string Name,
    string Description,
    int Cost,
    int RequiredReputation);
