using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Town;

public enum RequestKind
{
    /// <summary>Somebody who stops the player in the street with a phone in their hand.</summary>
    Street,

    /// <summary>A note on the board. Whoever wrote it waits somewhere in town with the phone.</summary>
    Note,

    /// <summary>A note on the board about something that lies somewhere in town.</summary>
    Lost
}

/// <summary>What somebody in town needs help with. Anybody can ask, so the texts never say who it is.</summary>
/// <param name="Id">Stable id, stored in saves.</param>
/// <param name="Title">Stands on the note. Empty for the ones who ask in the street.</param>
/// <param name="ReturnAt">Where they want it back.</param>
/// <param name="MeetAt">Where the phone is handed over, or where the lost thing lies.</param>
/// <param name="Part">What's wrong with the phone, or null when it's only lost.</param>
public record TownRequest(
    string Id, RequestKind Kind, string Title, string Text, string Thanks, MeetingPlace ReturnAt, MeetingPlace MeetAt,
    ComponentType? Part = null, FaultType Fault = FaultType.Broken)
{
    /// <summary>The day everything it needs is there.</summary>
    public int FirstDay => Math.Max(ReturnAt.OpensOnDay(), MeetAt.OpensOnDay());
}

/// <summary>A request that is waiting for somebody to say yes.</summary>
public record TownOffer(TownRequest Request, string Person, DeviceModel Model, int Pay);

/// <summary>Something the player has promised to do for somebody in town. They never come to the shop: it starts and ends out there.</summary>
public class TownJob
{
    public TownRequest Request { get; }
    public string Person { get; }

    /// <summary>The last day it can be given back.</summary>
    public int DueDay { get; }

    /// <summary>What lies on the bench. For lost things there is nothing to repair, and it never goes there.</summary>
    public RepairJob Job { get; }

    /// <summary>The player has it with them, or on the bench at home.</summary>
    public bool IsPickedUp { get; internal set; }

    internal TownJob(TownRequest request, int dueDay, RepairJob job, bool isPickedUp)
    {
        Request = request;
        Person = job.CustomerName;
        DueDay = dueDay;
        Job = job;
        IsPickedUp = isPickedUp;
    }

    public bool IsLost => Request.Kind == RequestKind.Lost;
    public DeviceModel Model => Job.Device.Model;
    public int Pay => Job.Price + Job.Tip;

    /// <summary>It can be given back.</summary>
    public bool IsReady => IsPickedUp && Job.IsDone;

    /// <summary>It's on the bench together with what the customers have left.</summary>
    public bool IsOnBench => IsPickedUp && !IsLost;

    /// <summary>Where whoever asked for help is on this day.</summary>
    public MeetingPlace WhereIs(int dayNumber) => (IsPickedUp || IsLost ? Request.ReturnAt : Request.MeetAt).InWeather(dayNumber);
}
