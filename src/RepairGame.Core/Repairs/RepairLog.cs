using RepairGame.Core.Devices;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Repairs;

/// <summary>The player's own notes about repairs. Only what they have done themselves is in there.</summary>
public static class RepairLog
{
    public static IReadOnlyList<string> Lines(Workshop workshop) => Enum.GetValues<ComponentType>()
        .Where(type => workshop.GetExperience(type) > 0 || workshop.HasCleaned(type))
        .Select(type => Describe(workshop, type))
        .ToList();

    private static string Describe(Workshop workshop, ComponentType type)
    {
        var repairs = workshop.GetExperience(type);
        var name = type == ComponentType.ChargingPort ? "Port" : type == ComponentType.Motherboard ? "Board" : char.ToUpperInvariant(type.Name()[0]) + type.Name()[1..];

        var verb = type == ComponentType.Motherboard ? "fixed" : "swapped"; // boards can be mended too

        return $"{name}: {(repairs > 0 ? $"{verb} {repairs}" : $"never {verb}")}. Healthy {Diagnosis.HealthyRange(type)}."
            + (workshop.HasCleaned(type) ? $" Green contacts {Diagnosis.CorrodedRange(type)}, only brush." : "");
    }
}
