using RepairGame.Core.Devices;

namespace RepairGame.Core.Repairs;

/// <param name="Tool">The tool to use, or null when no tool helps.</param>
/// <param name="Target">The part to use it on, or null for the case.</param>
/// <param name="Fetch">A new part to fetch from the shelf before anything else, or null.</param>
public record RepairStep(string Text, Tool? Tool = null, ComponentType? Target = null, ComponentType? Fetch = null);

/// <summary>Finds the next safe step of a repair by looking at the device as it is right now.</summary>
public static class RepairGuide
{
    /// <param name="hasPart">Whether there is a new part on the shelf.</param>
    /// <param name="hasFetched">Whether there is one on the tray at the bench.</param>
    public static RepairStep NextStep(Device device, Func<ComponentType, bool> hasPart, Func<ComponentType, bool> hasFetched)
    {
        if (device.IsWorking)
            return new RepairStep("Done! It's ready for pickup.");

        if (device.Components.FirstOrDefault(c => c.IsDirty) is { } dirty)
            return new RepairStep(dirty.Type == ComponentType.Fan ? "Brush the dust out of the fan." : $"Brush the lint out of the {Name(dirty.Type)}.", Tool.Brush, dirty.Type);

        var assembly = device.Assembly;
        var broken = device.Components.Where(c => c.IsFaulty).ToList();

        if (broken.Count == 0)
            return Reassemble(device);

        if (assembly.IsClosed && device.Model.IsScrewed)
            return new RepairStep("Unscrew the cover. No heat needed.", Tool.Screwdriver);

        if (assembly.IsClosed)
            return assembly.IsHeated
                ? new RepairStep("The glue is soft. Pry the case open.", Tool.PryTool)
                : new RepairStep("Heat the edges to soften the glue.", Tool.HeatGun);

        if (assembly.IsShieldOn)
            return new RepairStep("Unscrew the shield to reach the parts.", Tool.Screwdriver);

        if (broken.FirstOrDefault(c => !c.IsTested) is { } untested)
            return new RepairStep($"Test the {Name(untested.Type)} with the multimeter.", Tool.Multimeter, untested.Type);

        if (broken.FirstOrDefault(c => c.IsCorroded) is { } corroded)
            return new RepairStep($"Brush the green contacts on the {Name(corroded.Type)}.", Tool.Brush, corroded.Type);

        var part = broken[0].Type;

        if (!hasPart(part) && !hasFetched(part))
            return new RepairStep($"No spare {Name(part)}. Order one at the computer in the shop.");

        if (part != ComponentType.Battery && assembly.IsConnected(ComponentType.Battery))
            return new RepairStep("Always unplug the battery first.", Tool.Spudger, ComponentType.Battery);

        if (assembly.IsConnected(part))
            return new RepairStep($"Unplug the {Name(part)}.", Tool.Spudger, part);

        if (assembly.IsInstalled(part))
            return new RepairStep($"Lift out the broken {Name(part)}.", Tool.Tweezers, part);

        return !hasFetched(part)
            ? new RepairStep($"Press A to go to the shelf, and click a new {Name(part)} to bring it.", Fetch: part)
            : new RepairStep($"Put in the new {Name(part)}. Click the empty spot.", Tool.Tweezers, part);
    }

    private static RepairStep Reassemble(Device device)
    {
        var assembly = device.Assembly;

        if (!assembly.IsFullyAssembled)
        {
            if (assembly.IsShieldOn)
                return new RepairStep("Something is loose. Take the shield off again.", Tool.Screwdriver);

            // The battery goes last, just like it came out first.
            var parts = device.Components.Select(c => c.Type).OrderBy(t => t == ComponentType.Battery).ToList();

            foreach (var type in parts.Where(t => !assembly.IsInstalled(t)))
                return new RepairStep($"Put the {Name(type)} back.", Tool.Tweezers, type);

            foreach (var type in parts.Where(t => !assembly.IsConnected(t)))
                return new RepairStep($"Plug in the {Name(type)}.", Tool.Spudger, type);
        }

        if (device.Model.IsScrewed)
            return new RepairStep("Screw the cover back on.", Tool.Screwdriver);

        return assembly.IsShieldOn
            ? new RepairStep("Seal it with glue.", Tool.Adhesive)
            : new RepairStep("Screw the shield back on.", Tool.Screwdriver);
    }

    private static string Name(ComponentType type) => type switch
    {
        ComponentType.ChargingPort => "charging port",
        _ => type.ToString().ToLowerInvariant()
    };
}
