using System.Globalization;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Repairs;

/// <summary>
/// The soldering station. A broken motherboard has one bad chip, and a new chip costs much less than a new board.
/// Find the chip, melt its legs loose, lift it off, and solder a new one in its place.
/// </summary>
public class BoardRepair
{
    /// <summary>How long the iron has to touch a leg before the solder melts, in seconds.</summary>
    public const float MeltSeconds = 0.5f;

    /// <summary>After this long it starts to smoke, and that leg has to be done again.</summary>
    public const float SmokeSeconds = 1.4f;

    private static readonly Dictionary<BoardChip, double> Volts = new()
    {
        [BoardChip.Power] = 1.8,
        [BoardChip.Charging] = 5.0,
        [BoardChip.Memory] = 1.2,
        [BoardChip.Sound] = 3.3
    };

    // Either the board belongs to a device on the bench, or it's an old one that has been swapped out.
    private readonly RepairJob? _job;
    private readonly OldBoard? _oldBoard;
    private readonly Workshop _workshop;

    private Component? Part => _job?.Device.GetComponent(ComponentType.Motherboard);

    public Board Board { get; }

    /// <summary>An old board that works again lies in the drawer with the other spare parts, so there's nothing more to do here.</summary>
    public bool IsInDrawer { get; private set; }

    private BoardRepair(Workshop workshop, Board board)
    {
        if (!workshop.Upgrades.Has(UpgradeType.MicroSolderingStation))
            throw new InvalidOperationException("The shop has no soldering station.");

        _workshop = workshop;
        Board = board;
    }

    internal BoardRepair(OldBoard oldBoard, Workshop workshop) : this(workshop, oldBoard.Board) => _oldBoard = oldBoard;

    internal BoardRepair(RepairJob job, Workshop workshop) : this(workshop, GetBoard(job))
    {
        if (job.Device.Assembly.IsInstalled(ComponentType.Motherboard))
            throw new InvalidOperationException("The motherboard has to be out of the device.");

        _job = job;
        job.Device.Board = Board;
    }

    internal static Board GetBoard(RepairJob job) => job.Device.Board ?? CreateBoard(job);

    // The same device always has the same broken chip. Whatever the player broke by accident leaves marks.
    private static Board CreateBoard(RepairJob job)
    {
        if (!job.Device.GetComponent(ComponentType.Motherboard).IsBroken)
            return new Board(faulty: null);

        var seed = job.CustomerName.Sum(letter => letter) + job.Price * 3 + job.Accidents * 7;
        var chips = Enum.GetValues<BoardChip>();
        return new Board(chips[seed % chips.Length], looksBurnt: job.Accidents > 0 || seed % 3 == 0);
    }

    /// <summary>What is printed on the board next to the chip, and what the meter shows when it works.</summary>
    public static string PrintedVolts(BoardChip chip) => Format(Volts[chip]);

    /// <summary>What the meter shows. A chip that isn't soldered gets no power.</summary>
    public string Read(BoardChip chip) => Format(
        !Board.Get(chip).IsFastened ? 0
        : Board.Faulty == chip ? Volts[chip] * 0.3
        : Volts[chip]);

    public RepairResult Measure(BoardChip chip)
    {
        var reading = Read(chip);
        if (!Board.Get(chip).IsFastened)
            return Done($"{reading}. Of course, it isn't soldered to the board.");
        if (!Diagnosis.CanRead(_workshop, ComponentType.Motherboard))
            return Done($"The {chip} chip shows {reading}. The board says {PrintedVolts(chip)}.");

        return Done(Board.Faulty == chip
            ? $"{reading}. Far too low. The {chip} chip is the bad one!"
            : $"{reading}. The {chip} chip is fine.");
    }

    public static bool IsMelted(float seconds) => seconds >= MeltSeconds;
    public static bool IsSmoking(float seconds) => seconds >= SmokeSeconds;

    /// <summary>
    /// The iron has touched a leg for a while and is lifted. The legs of the old chip come loose, and those of a new one get stuck.
    /// Too long only costs time: that leg has to be done again.
    /// </summary>
    public RepairResult Solder(BoardChip chip, int leg, float seconds)
    {
        var spot = Board.Get(chip);
        if (IsInDrawer)
            return NotPossible("This one is done. It lies in the drawer.");
        if (spot.IsEmpty)
            return NotPossible($"There's no chip here. Drag a new {chip} chip from the drawer.");
        if (spot is { IsNew: true } && spot.IsSoldered(leg))
            return NotPossible("That leg already sits. It shines.");
        if (IsSmoking(seconds))
            return NotPossible("It smokes! Too long. Let go when the solder gets shiny, and try that leg again.");
        if (!IsMelted(seconds))
            return NotPossible("Too short. Hold the iron still until the solder gets shiny.");

        spot.SetSoldered(leg, !spot.IsSoldered(leg));
        CheckBoard();

        if (IsInDrawer)
            return Done("The last leg sits, and the board gets power. Now it's a spare part!");
        if (spot.IsSoldered(leg))
            return Done(Board.IsWorking ? "The last leg sits, and the board gets power. It's alive!"
                : spot.IsFastened ? $"The {chip} chip sits."
                : "That leg sits.");

        return Done(spot.IsLoose ? $"The {chip} chip is loose. Drag it off the board." : "That leg is loose.");
    }

    public RepairResult LiftOff(BoardChip chip)
    {
        var spot = Board.Get(chip);
        if (spot.IsEmpty)
            return NotPossible("There's no chip here.");
        if (spot.IsNew)
            return NotPossible($"That's the new one. Solder its {Board.LegsPerChip} legs.");
        if (!spot.IsLoose)
            return NotPossible("It's stuck. Melt all its legs loose with the iron first (1).");

        spot.LiftOff();
        return Done($"The old {chip} chip is off. Now a new one from the drawer.");
    }

    public RepairResult Place(BoardChip chip, BoardChip place)
    {
        if (chip != place)
            return NotPossible($"That's a {chip} chip. This place says {place.ToString().ToUpperInvariant()}.");
        if (!Board.Get(place).IsEmpty)
            return NotPossible($"The old {place} chip is in the way.");
        if (!_workshop.Chips.Has(chip))
            return NotPossible($"No {chip} chip in the drawer. Order one at a computer, under Chips.");

        _workshop.Chips.Take(chip);
        if (Board.Faulty == chip)
            _workshop.LearnFrom(ComponentType.Motherboard);
        else if (_job is not null)
            _job.WastedParts++;

        Board.PutNewChip(chip);
        return Done($"The new {chip} chip lies in its place. Solder all its legs.");
    }

    /// <summary>A board only works when every chip does, also one that was fine before the player started on it.</summary>
    private void CheckBoard()
    {
        if (_oldBoard is not null)
        {
            if (Board.IsWorking)
            {
                _workshop.MoveToDrawer(_oldBoard);
                IsInDrawer = true;
            }
        }
        else if (Board.IsWorking && Part!.IsBroken)
            Part.Mend();
        else if (!Board.IsWorking && !Part!.IsBroken)
            Part.TakeApart();
    }

    private static string Format(double volts) => volts.ToString("F1", CultureInfo.InvariantCulture) + "V";

    private static RepairResult Done(string message) => new(RepairOutcome.Done, message);

    private static RepairResult NotPossible(string message) => new(RepairOutcome.NotPossible, message);
}
