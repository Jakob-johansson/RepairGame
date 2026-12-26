using RepairGame.Core.Devices;

namespace RepairGame.Core.Apps;

/// <summary>Apps for the player's own phone. The ones customers need help with are in <see cref="PhoneApp"/>.</summary>
public enum OwnApp
{
    Scanner,
    PartsApp,
    TownMap,
    CatCam
}

/// <param name="Name">At most 8 letters, so it fits below the icon.</param>
public record ShopApp(OwnApp Type, string Name, int Price, string Description);

/// <summary>What can be downloaded.</summary>
public static class AppShop
{
    public static IReadOnlyList<ShopApp> All { get; } =
    [
        new(OwnApp.Scanner, "Scanner", 99,
            "Looks for cheap devices on Rummage day and night, and tells you when somebody posts a new one. It only looks at the price. Reading the ad is still your job."),
        new(OwnApp.PartsApp, "Stockr", 49,
            "Every spare part you have run out of, on one list. Order them wherever you are."),
        new(OwnApp.TownMap, "TownMap", 0,
            "Who is where right now, and what is open."),
        new(OwnApp.CatCam, "CatCam", 19,
            "A camera for cats. Yours, or the ones you wish were yours.")
    ];

    public static ShopApp Get(OwnApp type) => All.Single(a => a.Type == type);
}

/// <summary>The apps the player has downloaded, and how they are set.</summary>
public class OwnApps
{
    private readonly List<OwnApp> _installed = new();
    private readonly HashSet<DeviceCategory> _notScanned = new();

    /// <summary>In the order they were downloaded.</summary>
    public IReadOnlyList<OwnApp> Installed => _installed;

    public bool Has(OwnApp app) => _installed.Contains(app);

    internal void Add(OwnApp app)
    {
        if (!Has(app))
            _installed.Add(app);
    }

    /// <summary>What the scanner has been told to ignore.</summary>
    internal IReadOnlySet<DeviceCategory> NotScanned => _notScanned;

    public bool ScansFor(DeviceCategory category) => !_notScanned.Contains(category);

    public void SetScanning(DeviceCategory category, bool isOn)
    {
        if (isOn)
            _notScanned.Remove(category);
        else
            _notScanned.Add(category);
    }
}
