namespace RepairGame.Core.Devices;

public enum DeviceCategory
{
    Phone,
    Tablet,
    Laptop,

    /// <summary>Both the ones that are held in the hands and the ones that stand below a TV.</summary>
    Console,
    Watch
}

public static class DeviceCategoryNames
{
    /// <summary>"Phones", but "Watches".</summary>
    public static string Plural(this DeviceCategory category) => category == DeviceCategory.Watch ? "Watches" : $"{category}s";
}
