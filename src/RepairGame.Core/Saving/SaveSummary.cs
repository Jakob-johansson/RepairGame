using RepairGame.Core.Player;

namespace RepairGame.Core.Saving;

/// <summary>What is shown about a saved game before it's opened.</summary>
/// <param name="Day">The day the player wakes up to.</param>
public record SaveSummary(PlayerProfile Player, int Day, int Balance)
{
    /// <summary>How many games can be kept at the same time.</summary>
    public const int MaxGames = 4;

    public static SaveSummary Of(SaveGame save) =>
        new(Wardrobe.Renew(save.Player ?? new PlayerProfile()), save.CompletedDays + 1, save.Balance);
}
