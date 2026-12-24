namespace RepairGame.Core.Story;

/// <summary>How well the player knows people in town. One value per person, from 0 to 10.</summary>
public class Relationships
{
    public const int MaxFriendship = 10;
    public const int FriendAt = 3;
    public const int CloseFriendAt = 7;

    private readonly Dictionary<string, int> _friendship = new();
    private readonly Dictionary<string, int> _lastPickupDay = new();

    /// <summary>Everyone the player has a history with.</summary>
    public IReadOnlyCollection<string> People => _friendship.Keys.Union(_lastPickupDay.Keys).ToList();

    public int GetFriendship(string person) => _friendship.GetValueOrDefault(person);

    public void ChangeFriendship(string person, int change) =>
        _friendship[person] = Math.Clamp(GetFriendship(person) + change, 0, MaxFriendship);

    /// <summary>The last day this person picked up a repaired device, or 0.</summary>
    public int GetLastPickupDay(string person) => _lastPickupDay.GetValueOrDefault(person);

    internal void RecordPickup(string person, int day) => _lastPickupDay[person] = day;

    public string Describe(string person) => GetFriendship(person) switch
    {
        >= CloseFriendAt => "Close friend",
        >= FriendAt => "Friend",
        _ => "Acquaintance"
    };
}
