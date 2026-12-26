using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

namespace RepairGame.Core.Tests.Repairs;

internal static class TestRepairs
{
    /// <summary>Everything up to the parts, for both kinds of devices. The steps that don't belong to it only say no.</summary>
    public static HandsOnRepair TakeApart(HandsOnRepair repair)
    {
        repair.RemoveCover();
        repair.Heat();
        repair.Open();
        repair.RemoveShield();
        return repair;
    }

    public static RepairResult PutTogether(HandsOnRepair repair)
    {
        repair.AttachShield();
        repair.Glue();
        repair.PutCoverOn();
        return repair.Close();
    }

    public static void RepairFully(HandsOnRepair repair)
    {
        var device = repair.Job.Device;

        foreach (var dirty in device.Components.Where(c => c.IsDirty).ToList())
            repair.Clean(dirty.Type);

        var broken = device.Components.Where(c => c.IsBroken).Select(c => c.Type).ToList();
        if (broken.Count == 0)
            return;

        TakeApart(repair);
        repair.TakeOut(ComponentType.Battery);
        foreach (var type in broken)
        {
            repair.TakeOut(type);
            repair.Fit(type);
        }

        if (!broken.Contains(ComponentType.Battery))
            repair.PutBack(ComponentType.Battery);
        PutTogether(repair);
    }
}
