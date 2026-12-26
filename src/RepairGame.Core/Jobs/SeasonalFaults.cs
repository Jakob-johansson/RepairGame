using RepairGame.Core.Devices;
using RepairGame.Core.Town;

namespace RepairGame.Core.Jobs;

/// <summary>Something that only happens at this time of the year.</summary>
internal sealed record SeasonalFault(ComponentType Part, FaultType Fault, string[] Complaints);

internal static class SeasonalFaults
{
    private static readonly string[] WetComplaints =
    [
        "It was in my pocket. So was the rain.",
        "I dropped it in a puddle. Twice.",
        "It got wet on the way home. So did I."
    ];

    private static readonly SeasonalFault[] Spring =
    [
        new(ComponentType.Battery, FaultType.Broken, ["It spent the winter in a drawer. It won't wake up.", "I found it when I cleaned the attic. Does it live?"]),
        new(ComponentType.ChargingPort, FaultType.Dirty, ["I found it behind the sofa. So did the dust."]),
        new(ComponentType.Fan, FaultType.Dirty, ["Spring cleaning! This one is last."])
    ];

    private static readonly SeasonalFault[] Summer =
    [
        new(ComponentType.ChargingPort, FaultType.Dirty, ["There is half a beach in it.", "We built a sandcastle. It was the tower."]),
        new(ComponentType.Battery, FaultType.Broken, ["It lay in the sun. Now it's round, like a pillow.", "It gave up on the beach, before me."]),
        new(ComponentType.Camera, FaultType.Broken, ["Every holiday photo is foggy. It was sunny!"]),
        new(ComponentType.Fan, FaultType.Broken, ["It's hotter than the balcony. And it rattles."]),
        new(ComponentType.Sensor, FaultType.Leaking, ["I forgot it was on my wrist, and jumped into the lake."])
    ];

    private static readonly SeasonalFault[] Autumn =
    [
        new(ComponentType.Battery, FaultType.Corroded, WetComplaints),
        new(ComponentType.ChargingPort, FaultType.Corroded, WetComplaints),
        new(ComponentType.Camera, FaultType.Corroded, WetComplaints),
        new(ComponentType.Motherboard, FaultType.Corroded, WetComplaints),
        new(ComponentType.Keyboard, FaultType.Broken, ["School has started. The keyboard has not."])
    ];

    private static readonly SeasonalFault[] Winter =
    [
        new(ComponentType.Battery, FaultType.Broken, ["It dies as soon as I step outside.", "It only works next to the radiator."]),
        new(ComponentType.Screen, FaultType.Broken, ["I slipped on the ice. It landed first.", "It fell out of my mitten. On the ice."])
    ];

    // These have been lying around, so it can't be a phone that has worked every day since the last repair.
    private static readonly HashSet<string> FoundAgain =
        ["It spent the winter in a drawer. It won't wake up.", "I found it when I cleaned the attic. Does it live?", "I found it behind the sofa. So did the dust."];

    public static bool HasBeenPutAway(string complaint) => FoundAgain.Contains(complaint);

    public static IReadOnlyList<SeasonalFault> In(Season season) => season switch
    {
        Season.Spring => Spring,
        Season.Summer => Summer,
        Season.Autumn => Autumn,
        _ => Winter
    };
}
