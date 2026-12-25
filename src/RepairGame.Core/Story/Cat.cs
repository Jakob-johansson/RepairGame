using RepairGame.Core.Days;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <summary>One of the two cats by the lake, Golfen and Balder. Each cat decides for itself when it has met somebody enough times to move in.</summary>
public class Cat(string name)
{
    public const int FirstSeenOnDay = 4;
    public const int VisitsBeforeMovingIn = 3;

    public string Name { get; } = name;

    /// <summary>The last day the player petted the cat, or 0.</summary>
    public int LastPettedDay { get; internal set; }

    /// <summary>How many days the player has petted the cat.</summary>
    public int Visits { get; internal set; }

    public bool HasMovedIn => Visits >= VisitsBeforeMovingIn;

    public bool IsInPark(WorkDay day) => Park.IsOpen(day) && day.DayNumber >= FirstSeenOnDay && !HasMovedIn;

    public bool CanPet(int dayNumber) => dayNumber != LastPettedDay;

    /// <summary>Once a day. More than that is the cat's decision, not yours.</summary>
    public void Pet(int dayNumber)
    {
        if (!CanPet(dayNumber))
            throw new InvalidOperationException($"{Name} has had enough for today.");

        LastPettedDay = dayNumber;
        Visits++;
    }
}
