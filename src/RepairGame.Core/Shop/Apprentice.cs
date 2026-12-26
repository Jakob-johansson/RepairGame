using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Shop;

/// <summary>
/// Linnea works at the second bench before school. She only does what is easy: one fault, a battery or a port,
/// on a phone nobody has opened yet, and only if the part is in the drawer.
/// </summary>
public static class Apprentice
{
    public const string Name = "Linnea";
    public const int JobsPerMorning = 2;
    public const int PayPerJob = 120;

    private static readonly ComponentType[] CanSwap = [ComponentType.Battery, ComponentType.ChargingPort];

    public static bool WorksOn(int dayNumber) => Days.Calendar.WeekdayOf(dayNumber) is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    /// <summary>What she could do on her own.</summary>
    public static bool CanDo(RepairJob job, Workshop workshop) =>
        !job.IsDone && job.AppHelp is null && job.StoryId is null
        && job.Device.Model.Category == DeviceCategory.Phone && job.Device.Assembly.IsClosed
        && job.Device.Components.Where(c => c.HasFault).ToList() is [{ IsBroken: true } fault]
        && CanSwap.Contains(fault.Type) && workshop.Inventory.Has(PartKey.For(job.Device.Model, fault.Type));

    /// <summary>The ones that are picked up first go first.</summary>
    /// <returns>What she finished before the shop opened.</returns>
    internal static IReadOnlyList<RepairJob> Work(Workshop workshop, int dayNumber)
    {
        if (!workshop.Upgrades.Has(UpgradeType.SecondBench) || !WorksOn(dayNumber))
            return [];

        var done = new List<RepairJob>();
        foreach (var job in workshop.RepairShelf.OrderBy(d => (d.PickupDay, d.PickupMinute)).Select(d => d.Job))
        {
            if (done.Count == JobsPerMorning || !workshop.Wallet.CanAfford(PayPerJob))
                break;
            if (!CanDo(job, workshop))
                continue;

            var type = job.Device.Components.Single(c => c.HasFault).Type;
            workshop.Inventory.Take(PartKey.For(job.Device.Model, type));
            job.Device.ReplaceComponent(type);
            workshop.Wallet.Spend(PayPerJob);
            done.Add(job);
        }

        return done;
    }
}
