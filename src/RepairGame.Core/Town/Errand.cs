using RepairGame.Core.Devices;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Town;

/// <summary>Somebody in town who needs one special device, and pays well for it.</summary>
/// <param name="Id">Stable id, stored in saves.</param>
/// <param name="Needs">An upgrade the shop must have before the note goes up.</param>
public record Errand(
    string Id, string Person, string Title, string Text, string ModelId, int Reward, UpgradeType? Needs = null)
{
    public DeviceModel Model => DeviceCatalog.Get(ModelId);

    public bool Fits(OwnPhone phone) => phone.Device.Model.Id == ModelId && phone.Device.IsWorking && phone.MemoryId is null;
}

/// <summary>The small jobs on the notice board. They come one at a time, in this order, without a deadline.</summary>
public static class Errands
{
    public static IReadOnlyList<Errand> All { get; } =
    [
        new("lisa_son", "Lisa", "A phone for my son",
            "He's nine and drops everything. A used Qelvo 3 would be perfect. He says it has to be blue. It doesn't.",
            "qelvo-3", 750),
        new("mehmet_ringtone", "Mehmet", "Looking for a Qelvo 3",
            "It has to be that one. My old one broke, and no other phone has the same ringtone.",
            "qelvo-3", 800),
        new("kevin_upgrade", "Kevin", "Need new phone!!",
            "Pomelo X please. Used is fine. The last one fell off a roof. I can explain the roof.",
            "pomelo-x", 1150),
        new("agneta_slate", "Agneta", "A bigger screen",
            "I want to see my sister when we talk, not just her forehead. A Pomelo Slate, if you find one.",
            "pomelo-slate", 1400, UpgradeType.TabletKit)
    ];

    public static Errand? Find(string? id) => All.FirstOrDefault(e => e.Id == id);

    /// <summary>The note on the board right now, or null. Taken or not, it hangs there until it's done.</summary>
    public static Errand? Current(Workshop workshop, int dayNumber) =>
        workshop.ActiveErrand
        ?? (MarketDistrict.IsRoadOpen(dayNumber)
            ? All.FirstOrDefault(e => !workshop.CompletedErrands.Contains(e.Id)
                && (e.Needs is not { } upgrade || workshop.Upgrades.Has(upgrade)))
            : null);
}
