using RepairGame.Core.Accessories;
using RepairGame.Core.Apps;
using RepairGame.Core.Devices;
using RepairGame.Core.Home;
using RepairGame.Core.Jobs;
using RepairGame.Core.Player;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;

namespace RepairGame.Core.Saving;

/// <summary>
/// Everything that must survive when the game is closed. It's only written while the player sleeps.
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
    int CatVisits = 0, // Golfen, who has the place of the only cat there was before
    IReadOnlyList<SavedAccessory>? Accessories = null,
    IReadOnlyList<SavedBooking>? Bookings = null,
    int CatPettedOnDay = 0,
    int LongTableDay = 0,
    IReadOnlyList<int>? DaysOff = null,
    IReadOnlyList<SavedPart>? NotedParts = null,
    IReadOnlyList<string>? Notes = null,
    int ScrapParts = 0,
    IReadOnlyList<SavedExperience>? Experience = null,
    IReadOnlyList<SavedAppExperience>? AppExperience = null,
    IReadOnlyList<Furniture>? Furniture = null,
    SavedForgottenPhone? ForgottenPhone = null,
    IReadOnlyList<CustomerCard>? Customers = null,
    IReadOnlyList<DiaryEntry>? Diary = null,
    IReadOnlyList<string>? Keepsakes = null,
    IReadOnlyList<string>? FoundMemories = null,
    IReadOnlyList<string>? PresentsGiven = null,
    int LastYouthDay = 0,
    int YouthEvenings = 0,
    SavedActiveOrder? ActiveOrder = null,
    int LastOrderDay = 0,
    IReadOnlyList<string>? CompletedOrders = null,
    IReadOnlyList<ComponentType>? CleanedParts = null,
    PlayerProfile? Player = null,
    IReadOnlyList<SavedChips>? Chips = null,
    int? BalderVisits = null,
    int? BalderPettedOnDay = null,
    IReadOnlyList<SavedOldBoard>? OldBoards = null,
    IReadOnlyList<SavedAd>? BoughtAds = null,
    IReadOnlyList<string>? KnownModels = null,
    IReadOnlyList<OwnApp>? Apps = null,
    IReadOnlyList<DeviceCategory>? NotScanned = null,
    IReadOnlyDictionary<string, int>? Collected = null,
    IReadOnlyList<string>? BuiltProjects = null,
    string? BuiltLastNight = null,
    IReadOnlyList<string>? FinishedVisits = null,
    int LastStoryDay = 0,
    SavedLook? Look = null,
    IReadOnlyList<SavedPart>? UsedParts = null,
    IReadOnlyList<SavedTownJob>? TownJobs = null,
    IReadOnlyList<string>? CompletedRequests = null,
    int LastNoteDay = 0,
    IReadOnlyList<string>? ReadNotes = null)
{
    /// <summary>Raise this when the format changes in a way old saves can't be read.</summary>
    public const int CurrentVersion = 1;
}

/// <param name="Used">What is where: a <see cref="DecorSpot"/> and the id of a <see cref="DecorItem"/>.</param>
public record SavedLook(string Name, IReadOnlyList<string> Owned, IReadOnlyDictionary<DecorSpot, string> Used);

public record SavedChips(BoardChip Chip, int InStock, int Ordered);

public record SavedActiveOrder(string Id, int DueDay, int PricePerDevice, IReadOnlyList<SavedDevice> Devices);

public record SavedTownJob(
    string Id, string Person, int DueDay, int Pay, bool IsPickedUp, SavedDevice Device, int WastedParts = 0, int Accidents = 0);

public record SavedForgottenPhone(string Owner, SavedDevice Device);

public record SavedExperience(ComponentType Type, int Repairs);

public record SavedAppExperience(AppProblem Problem, int Times);

public record SavedRelationship(string Person, int Friendship, int LastPickupDay);

public record SavedOwnPhone(string Clue, int BoughtFor, bool IsInWindow, SavedDevice Device, AskingPrice Asking = AskingPrice.Fair,
    string? MemoryId = null);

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
    bool IsRescue = false,
    ComponentType? FirstFault = null,
    int WastedParts = 0,
    int Accidents = 0,
    bool IsTricky = false,
    string? StoryId = null,
    bool IsLieFound = false);

public record SavedDevice(
    string ModelId,
    IReadOnlyList<SavedComponent> Components,
    bool IsHeated,
    bool IsOpen,
    bool IsShieldOn,
    IReadOnlyList<ComponentType> Disconnected,
    IReadOnlyList<ComponentType> Removed,
    SavedBoard? Board = null);

public record SavedAd(
    string ModelId, AdKind Kind, string Title, string Text, string Seller, string SellerInfo, int Price, string Sign, SavedDevice? Device);

public record SavedOldBoard(string ModelId, SavedBoard Board);

public record SavedBoard(BoardChip? Faulty, bool LooksBurnt, IReadOnlyList<SavedChipSpot> Spots, int Damage = 0);

public record SavedChipSpot(BoardChip Chip, bool IsEmpty, bool IsNew, IReadOnlyList<bool> SolderedLegs,
    bool IsTurned = false, IReadOnlyList<bool>? BurntLegs = null);

public record SavedComponent(
    ComponentType Type,
    bool IsBroken,
    bool IsDirty,
    bool IsTested,
    bool IsReplaced,
    bool IsMeasured = false,
    bool IsCorroded = false,
    bool IsCracked = false,
    bool IsMended = false,
    FaultType? Need = null,
    bool IsUsed = false);
