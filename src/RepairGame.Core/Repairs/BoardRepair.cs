using System.Globalization;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Repairs;

/// <summary>
/// The soldering station. A broken motherboard has one bad chip, and a new chip costs much less than a new board.
/// Find the chip, melt its legs loose, lift it off, and solder a new one in its place.
/// Boards are fragile: a leg that is held too long, a spot that gets too hot and a chip that is torn off all do damage, and after <see cref="Board.MostDamage"/> of those the board is scrap.
/// </summary>
public class BoardRepair
{
    /// <summary>How long the iron has to touch a leg before the solder melts, in seconds.</summary>
    public const float MeltSeconds = 0.55f;

    /// <summary>This leg goes to the big copper plate inside the board, that drinks the heat.</summary>
    public const int ThickLeg = 4;
    private const float ThickLegFactor = 1.7f;

    /// <summary>From when it melts until it burns. A steady hand gets a little longer.</summary>
    private const float ShortestWindow = 0.8f;
    private const float WindowPerRepair = 0.03f;
    private const int MostRepairsThatHelp = 10;

    /// <summary>How much warmer the board gets for every second with the iron, and how fast it cools. At 1 it blisters.</summary>
    public const float HeatPerSecond = 0.2f;
    private const float CoolingPerSecond = 0.2f;
    private const float HeatAfterBlister = 0.6f;

    /// <summary>From here on it's time to let the board rest.</summary>
    public const float HotBoard = 0.7f;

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

    public static float SecondsToMelt(int leg) => leg == ThickLeg ? MeltSeconds * ThickLegFactor : MeltSeconds;

    public float SecondsToSmoke(int leg) => SecondsToMelt(leg) + ShortestWindow
        + WindowPerRepair * Math.Min(_workshop.GetExperience(ComponentType.Motherboard), MostRepairsThatHelp);

    public static bool IsMelted(int leg, float seconds) => seconds >= SecondsToMelt(leg);
    public bool IsSmoking(int leg, float seconds) => seconds >= SecondsToSmoke(leg);

    /// <summary>How hot the board is around the chip, when the iron has been there for a while and hasn't been lifted yet.</summary>
    public float GetHeat(BoardChip chip, float seconds = 0) => Board.Get(chip).Heat + seconds * HeatPerSecond;

    /// <summary>The iron is away from the board for a moment.</summary>
    public void Cool(float seconds)
    {
        foreach (var chip in Enum.GetValues<BoardChip>())
            Board.Get(chip).Heat = Math.Max(0, Board.Get(chip).Heat - seconds * CoolingPerSecond);
    }

    /// <summary>Why the iron does nothing here, or null when there is something to melt.</summary>
    public string? WhyNotSolder(BoardChip chip, int leg)
    {
        var spot = Board.Get(chip);
        return IsInDrawer ? "This one is done. It lies in the drawer."
            : Board.IsRuined ? DeadBoard
            : spot.IsEmpty ? $"There's no chip here. Drag a new {chip} chip from the drawer."
            : spot is { IsNew: true, IsTurned: true } ? "Wait! The dot isn't by the white mark. Click the chip to turn it."
            : spot.IsNew && spot.IsSoldered(leg) ? "That leg already sits. It shines."

            // A chip that works can be soldered back, but the bad one only has to come off.
            : Board.Faulty == chip && !spot.IsSoldered(leg) ? "That leg is loose already."
            : null;
    }

    /// <summary>
    /// The iron has touched a leg for a while and is lifted. The legs of the old chip come loose, and those of a new one get stuck.
    /// Too short only costs time, but too long burns the board.
    /// </summary>
    public RepairResult Solder(BoardChip chip, int leg, float seconds)
    {
        var spot = Board.Get(chip);
        if (WhyNotSolder(chip, leg) is { } reason)
            return NotPossible(reason);

        spot.Heat += seconds * HeatPerSecond;
        if (IsSmoking(leg, seconds))
        {
            spot.Burn(leg);
            return Damage("It smokes! The copper below that leg is burnt.");
        }

        if (spot.Heat >= 1)
        {
            spot.Heat = HeatAfterBlister;
            return Damage("The board blisters! Let it rest between the legs.");
        }

        if (!IsMelted(leg, seconds))
            return NotPossible(leg == ThickLeg
                ? "Too short. That's the thick leg, it needs longer than the others."
                : "Too short. Hold the iron still until the solder gets shiny.");

        spot.SetSoldered(leg, !spot.IsSoldered(leg));
        CheckBoard();

        if (IsInDrawer)
            return Done("The last leg sits, and the board gets power. Now it's a spare part!");
        if (spot.IsSoldered(leg))
            return Done(Board.IsWorking ? "The last leg sits, and the board gets power. It's alive!"
                : spot.IsFastened ? $"The {chip} chip sits."
                : "That leg sits.");

        return Done(spot.IsLoose && !spot.IsNew ? $"The {chip} chip is loose. Drag it off the board." : "That leg is loose.");
    }

    /// <summary>One more mark on the board. It can take a few.</summary>
    private RepairResult Damage(string message)
    {
        Board.Damage++;
        if (!Board.IsRuined)
        {
            var left = Board.MostDamage - Board.Damage;
            return new RepairResult(RepairOutcome.Damaged, $"{message} {(left == 1 ? "One more like that, and it's dead." : "It can take two more.")}");
        }

        CheckBoard();
        if (_job is not null)
            _job.Accidents++;
        else
            _workshop.Scrap(_oldBoard!);
        return new RepairResult(RepairOutcome.Damaged, $"{message} The board is dead.");
    }

    private RepairResult Ruined() => NotPossible(DeadBoard);

    private string DeadBoard => _job is null ? "This board is dead. It's in the box with old parts." : "This board is dead. Only a new one can help now.";

    /// <summary>Tears the chip off, whether its legs are loose or not.</summary>
    public RepairResult Pull(BoardChip chip)
    {
        var spot = Board.Get(chip);
        if (Board.IsRuined || spot.IsEmpty || spot.IsLoose || IsInDrawer)
            return LiftOff(chip);

        for (var leg = 0; leg < Board.LegsPerChip; leg++)
            if (spot.IsSoldered(leg))
                spot.Burn(leg);
        spot.LiftOff();
        CheckBoard();
        return Damage($"Rrrip! The {chip} chip took some copper with it.");
    }

    /// <summary>A new chip that isn't soldered yet can still be turned, and one that sits the wrong way always can.</summary>
    public RepairResult Turn(BoardChip chip)
    {
        var spot = Board.Get(chip);
        if (Board.IsRuined)
            return Ruined();
        if (!spot.CanTurn)
            return NotPossible("It's soldered. It can't be turned like that.");

        spot.Turn();
        return Done("You turn the chip around. The dot on it belongs by the mark on the board.");
    }

    public RepairResult LiftOff(BoardChip chip)
    {
        var spot = Board.Get(chip);
        if (Board.IsRuined)
            return Ruined();
        if (spot.IsEmpty)
            return NotPossible("There's no chip here.");
        if (spot.IsNew)
            return NotPossible($"That's the new one. Solder its {Board.LegsPerChip} legs.");
        if (!spot.IsLoose)
            return NotPossible("It's stuck. Melt all its legs loose first ({tool_1}), or you'll tear up the board.");

        spot.LiftOff();
        return Done($"The old {chip} chip is off. Now a new one from the drawer.");
    }

    /// <param name="isTurned">True when the dot on the chip is in the wrong corner. Then it has to be turned before it's soldered.</param>
    public RepairResult Place(BoardChip chip, BoardChip place, bool isTurned = false)
    {
        if (Board.IsRuined)
            return Ruined();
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

        Board.PutNewChip(chip, isTurned);
        return Done($"The new {chip} chip lies there. Is its dot by the mark? Click to turn it.");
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
