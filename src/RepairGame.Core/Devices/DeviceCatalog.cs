namespace RepairGame.Core.Devices;

public static class DeviceCatalog
{
    private static readonly ComponentType[] BasicPhoneParts =
    {
        ComponentType.Battery,
        ComponentType.Screen,
        ComponentType.ChargingPort,
        ComponentType.Motherboard
    };

    public static DeviceModel Qelvo3 { get; } =
        new("qelvo-3", "Qelvo 3", DeviceCategory.Phone, PriceTier.Budget, BasicPhoneParts);

    public static DeviceModel PomeloX { get; } =
        new("pomelo-x", "Pomelo X", DeviceCategory.Phone, PriceTier.Mid, BasicPhoneParts);

    public static DeviceModel Qelvo4Pro { get; } =
        new("qelvo-4-pro", "Qelvo 4 Pro", DeviceCategory.Phone, PriceTier.Flagship,
            BasicPhoneParts.Append(ComponentType.Camera).ToArray());

    public static DeviceModel PomeloSlate { get; } =
        new("pomelo-slate", "Pomelo Slate", DeviceCategory.Tablet, PriceTier.Mid, BasicPhoneParts);

    public static DeviceModel LumoBook { get; } =
        new("lumo-book", "Lumo Book", DeviceCategory.Laptop, PriceTier.Mid,
            [.. BasicPhoneParts, ComponentType.Keyboard, ComponentType.Fan]);

    // Released while the game goes on, one at a time.

    public static DeviceModel PomeloMini { get; } =
        new("pomelo-mini", "Pomelo Mini", DeviceCategory.Phone, PriceTier.Budget, BasicPhoneParts) { FirstDay = 5 };

    public static DeviceModel LumoKite { get; } =
        new("lumo-kite", "Lumo Kite", DeviceCategory.Phone, PriceTier.Mid, [.. BasicPhoneParts, ComponentType.Camera]) { FirstDay = 9 };

    public static DeviceModel PomeloRoyal { get; } =
        new("pomelo-royal", "Pomelo Royal", DeviceCategory.Phone, PriceTier.Flagship, [.. BasicPhoneParts, ComponentType.Camera]) { FirstDay = 15 };

    public static DeviceModel QelvoTile { get; } =
        new("qelvo-tile", "Qelvo Tile", DeviceCategory.Tablet, PriceTier.Budget, BasicPhoneParts) { FirstDay = 12 };

    public static DeviceModel LumoSketch { get; } =
        new("lumo-sketch", "Lumo Sketch", DeviceCategory.Tablet, PriceTier.Flagship, BasicPhoneParts) { FirstDay = 20 };

    public static DeviceModel QelvoBrick { get; } =
        new("qelvo-brick", "Qelvo Brick", DeviceCategory.Laptop, PriceTier.Budget, LumoBook.Components) { FirstDay = 17 };

    public static DeviceModel PomeloLeaf { get; } =
        new("pomelo-leaf", "Pomelo Leaf", DeviceCategory.Laptop, PriceTier.Flagship, LumoBook.Components) { FirstDay = 24 };

    public static DeviceModel PomeloPetal { get; } =
        new("pomelo-petal", "Pomelo Petal", DeviceCategory.Tablet, PriceTier.Mid, BasicPhoneParts) { FirstDay = 28 };

    public static DeviceModel LumoQuill { get; } =
        new("lumo-quill", "Lumo Quill", DeviceCategory.Laptop, PriceTier.Mid, LumoBook.Components) { FirstDay = 32 };

    // Consoles. The first two come with the Console corner, and the modern ones are released later.

    private static readonly ComponentType[] HandheldParts =
        [ComponentType.Battery, ComponentType.Screen, ComponentType.Motherboard, ComponentType.Stick, ComponentType.CartridgeSlot];

    private static readonly ComponentType[] TvConsoleParts =
        [ComponentType.PowerSupply, ComponentType.Fan, ComponentType.Motherboard, ComponentType.DiscDrive];

    public static DeviceModel QelvoPip { get; } =
        new("qelvo-pip", "Qelvo Pip", DeviceCategory.Console, PriceTier.Budget, HandheldParts);

    public static DeviceModel PomeloHearth { get; } =
        new("pomelo-hearth", "Pomelo Hearth", DeviceCategory.Console, PriceTier.Mid, TvConsoleParts);

    public static DeviceModel QelvoBlock { get; } =
        new("qelvo-block", "Qelvo Block", DeviceCategory.Console, PriceTier.Budget, TvConsoleParts) { FirstDay = 16 };

    public static DeviceModel LumoCrest { get; } =
        new("lumo-crest", "Lumo Crest", DeviceCategory.Console, PriceTier.Flagship, TvConsoleParts) { FirstDay = 30 };

    public static DeviceModel LumoDash { get; } =
        new("lumo-dash", "Lumo Dash", DeviceCategory.Console, PriceTier.Flagship, HandheldParts) { FirstDay = 22 };

    // Watches. The first two come with the Watchmaker's kit.

    private static readonly ComponentType[] WatchParts =
        [ComponentType.Battery, ComponentType.Screen, ComponentType.Crown, ComponentType.Sensor];

    public static DeviceModel QelvoDot { get; } =
        new("qelvo-dot", "Qelvo Dot", DeviceCategory.Watch, PriceTier.Budget, WatchParts);

    public static DeviceModel PomeloWink { get; } =
        new("pomelo-wink", "Pomelo Wink", DeviceCategory.Watch, PriceTier.Mid, WatchParts);

    public static DeviceModel LumoOrbit { get; } =
        new("lumo-orbit", "Lumo Orbit", DeviceCategory.Watch, PriceTier.Flagship, WatchParts) { FirstDay = 26 };

    /// <summary>The phones that were already around when Dad had the shop.</summary>
    public static IReadOnlyList<DeviceModel> Phones { get; } = [Qelvo3, PomeloX, Qelvo4Pro];

    public static IReadOnlyList<DeviceModel> All { get; } =
        [.. Phones, PomeloMini, LumoKite, PomeloRoyal,
            PomeloSlate, QelvoTile, LumoSketch, PomeloPetal,
            LumoBook, QelvoBrick, PomeloLeaf, LumoQuill,
            QelvoPip, PomeloHearth, QelvoBlock, LumoDash, LumoCrest,
            QelvoDot, PomeloWink, LumoOrbit];

    public static DeviceModel Get(string id) => All.Single(m => m.Id == id);
}
