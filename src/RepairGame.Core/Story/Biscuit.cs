using RepairGame.Core.Days;
using RepairGame.Core.Town;

namespace RepairGame.Core.Story;

/// <summary>The cat by the lake. He decides for himself when he has met somebody enough times to move in.</summary>
public class Biscuit
{
    public const int FirstSeenOnDay = 4;
    public const int VisitsBeforeMovingIn = 3;

    /// <summary>The last day the player petted him, or 0.</summary>
    public int LastPettedDay { get; internal set; }

    /// <summary>How many days the player has petted him.</summary>
    public int Visits { get; internal set; }

    public bool HasMovedIn => Visits >= VisitsBeforeMovingIn;

    public bool IsInPark(WorkDay day) => Park.IsOpen(day) && day.DayNumber >= FirstSeenOnDay && !HasMovedIn;

    public bool CanPet(int dayNumber) => dayNumber != LastPettedDay;

    /// <summary>Once a day. More than that is his decision, not yours.</summary>
    public void Pet(int dayNumber)
    {
        if (!CanPet(dayNumber))
            throw new InvalidOperationException("Biscuit has had enough for today.");

        LastPettedDay = dayNumber;
        Visits++;
    }
}
