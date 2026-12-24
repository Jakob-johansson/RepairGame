using RepairGame.Core.Accessories;
using RepairGame.Core.Devices;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Saving;

/// <summary>
/// Everything that must survive between two days. The game saves while the player sleeps,
/// so the queue, the clock and quick fixes at the counter never need to be stored.
/// </summary>
/// <param name="CompletedDays">The last finished day. The player wakes up on the day after.</param>
/// <param name="SeenDialogues">Optional, so saves from before there were dialogues still load.</param>
/// <param name="Relationships">Optional for the same reason.</param>
/// <param name="OwnPhones">Optional for the same reason, like everything after it.</param>
public record SaveGame(
    int Version,
    int CompletedDays,
    int NotebookPagesRead,
    int Balance,
    int Reputation,
    IReadOnlyList<UpgradeType> Upgrades,
    IReadOnlyList<SavedPart> Stock,
    IReadOnlyList<SavedOrder> PendingOrders,
    IReadOnlyList<SavedOrder> Storage,
    IReadOnlyList<SavedJob> RepairShelf,
    IReadOnlyList<string>? SeenDialogues = null,
    IReadOnlyList<SavedRelationship>? Relationships = null,
    IReadOnlyList<SavedOwnPhone>? OwnPhones = null,
    int RentDebt = 0,
    string? ActiveErrand = null,
    IReadOnlyList<string>? CompletedErrands = null,
    bool HasCoffee = false,
    int CatVisits = 0,
    IReadOnlyList<SavedAccessory>? Accessories = null,
    IReadOnlyList<SavedBooking>? Bookings = null)
{
    /// <summary>Raise this when the format changes in a way old saves can't be read.</summary>
    public const int CurrentVersion = 1;
}

public record SavedRelationship(string Person, int Friendship, int LastPickupDay);

public record SavedOwnPhone(string Clue, int BoughtFor, bool IsInWindow, SavedDevice Device, AskingPrice Asking = AskingPrice.Fair);

public record SavedAccessory(Accessory Type, int InStock, int Ordered);

public record SavedBooking(
    string CustomerName,
    string Complaint,
    int Price,
    int Day,
    int Minute,
    bool IsAccepted,
    SavedDevice Device);

public record SavedPart(string ModelId, ComponentType Component, int Quantity);

public record SavedOrder(string ModelId, ComponentType Component, int Quantity, int Cost);

public record SavedJob(
    string CustomerName,
    string Complaint,
    int Price,
    int PickupDay,
    int PickupMinute,
    int MissedPickups,
    SavedDevice Device,
    bool IsRescue = false);

public record SavedDevice(
    string ModelId,
    IReadOnlyList<SavedComponent> Components,
    bool IsHeated,
    bool IsOpen,
    bool IsShieldOn,
    IReadOnlyList<ComponentType> Disconnected,
    IReadOnlyList<ComponentType> Removed);

public record SavedComponent(
    ComponentType Type,
    bool IsBroken,
    bool IsDirty,
    bool IsTested,
    bool IsReplaced);
