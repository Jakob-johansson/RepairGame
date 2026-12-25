using RepairGame.Core.Devices;

namespace RepairGame.Core.Repairs;

/// <summary>
/// A broken motherboard that was swapped for a new one. It waits at the soldering station, and when it works again
/// it's a spare part like any other.
/// </summary>
public class OldBoard
{
    public DeviceModel Model { get; }
    public Board Board { get; }

    internal OldBoard(DeviceModel model, Board board)
    {
        Model = model;
        Board = board;
    }
}
