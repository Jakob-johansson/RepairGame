using RepairGame.Core.Devices;

namespace RepairGame.Core.Saving;

/// <summary>A day that is still going on: the clock, the queue and everything else the workshop doesn't know about.</summary>
/// <param name="LastTalkedTo">Place in the queue of the last customer who said something, or null.</param>
/// <param name="TalkedToToday">People in town who have already had today's conversation.</param>
public record SavedDay(
    int CurrentTime,
    bool HasOpened,
    bool ServesCoffee,
    int NextArrivalAt,
    SavedCounterJob? QuickFix,
    IReadOnlyList<SavedCustomer> Queue,
    IReadOnlyList<SavedBuyer> ExpectedBuyers,
    IReadOnlyList<SavedOffer>? SuneOffers,
    IReadOnlyList<SavedOffer>? FleaOffers,
    SavedQuiz? Quiz,
    SavedReport Report,
    IReadOnlyList<SavedOrder> Delivered,
    int? LastTalkedTo = null,
    IReadOnlyList<string>? TalkedToToday = null);

/// <param name="Device">Null when the device is already saved on the repair shelf or among the player's own phones.</param>
/// <param name="WasAsked">The player has already suggested an accessory.</param>
public record SavedCounterJob(
    string CustomerName,
    string Complaint,
    int Price,
    bool IsQuickFix,
    bool IsRescue,
    ComponentType? FirstFault,
    bool WasAsked,
    SavedDevice? Device);

/// <param name="Pickup">Place on the repair shelf, for a customer who is picking something up.</param>
/// <param name="Purchase">Place among the player's own phones, for a customer who is buying one.</param>
public record SavedCustomer(
    SavedCounterJob Job,
    int ArrivedAt,
    int Patience,
    int? Pickup,
    int? Purchase,
    bool IsErrand,
    bool HasBooked,
    int? RivalPrice);

public record SavedBuyer(int Phone, int Minute);

public record SavedOffer(SavedDevice Device, string Clue, string FriendClue, int Price);

public record SavedQuiz(int Asked, int RightAnswers);

public record SavedReport(
    int StartingReputation,
    int Earned,
    int PartsCost,
    int PhonesCost,
    int PhonesSold,
    int AccessoriesCost,
    int AccessoriesSold,
    int CompletedJobs,
    int LostCustomers,
    int TurnedAway,
    int LostToRival,
    int DroppedOff,
    int MissedPickups);
