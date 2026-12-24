using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

namespace RepairGame.Core.Tests.Repairs;

internal static class TestRepairs
{
    public static void RepairFully(RepairBench bench)
    {
        var device = bench.Job.Device;

        foreach (var dirty in device.Components.Where(c => c.IsDirty).ToList())
            bench.Use(Tool.Brush, dirty.Type);

        var broken = device.Components.Where(c => c.IsBroken).Select(c => c.Type).ToList();
        if (broken.Count == 0)
            return;

        bench.Use(Tool.HeatGun);
        bench.Use(Tool.PryTool);
        bench.Use(Tool.Screwdriver);
        bench.Use(Tool.Spudger, ComponentType.Battery);

        foreach (var type in broken)
        {
            if (type != ComponentType.Battery)
                bench.Use(Tool.Spudger, type);

            bench.Use(Tool.Tweezers, type);
            if (bench.GetStock(type) > 0)
                bench.Fetch(type);
            bench.Use(Tool.Tweezers, type);
            bench.Use(Tool.Spudger, type);
        }

        if (!broken.Contains(ComponentType.Battery))
            bench.Use(Tool.Spudger, ComponentType.Battery);

        bench.Use(Tool.Screwdriver);
        bench.Use(Tool.Adhesive);
    }
}
