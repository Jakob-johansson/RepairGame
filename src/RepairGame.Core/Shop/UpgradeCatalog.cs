namespace RepairGame.Core.Shop;

public static class UpgradeCatalog
{
    public static IReadOnlyList<Upgrade> All { get; } =
    [
        new(UpgradeType.WaitingChairs, "Waiting chairs", "Customers wait 30% longer.", 800, 0),
        new(UpgradeType.UsbAdapter, "USB adapter", "Move customers' photos to USB sticks when their storage is full. 3 sticks are included.", 400, 0),
        new(UpgradeType.ShopSign, "New shop sign", "10% more customers.", 1500, 35),
        new(UpgradeType.BookingPage, "Booking page", "Customers book a time on the computer, tell you what's wrong and pay 10% more.", 1200, 35, FirstDay: 4),
        new(UpgradeType.SmartMeter, "Smart meter", "The meter tells you if a part is good or bad.", 1800, 38),
        new(UpgradeType.AppScanner, "App scanner", "Marks suspicious apps when you help customers with their devices.", 1200, 38, FirstDay: 5),
        new(UpgradeType.BulkSupplier, "Bulk supplier deal", "Parts cost 20% less.", 3000, 45, FirstDay: 7),
        new(UpgradeType.MicroSolderingStation, "Micro-soldering station", "Take on motherboard repairs, and solder new chips instead of buying new boards. 2 of each chip are included.", 6000, 50, FirstDay: 9),
        new(UpgradeType.TabletKit, "Tablet kit", "Take on tablets. A battery and a port are included.", 4500, 50, FirstDay: 6),
        new(UpgradeType.ConsoleCorner, "Console corner", "Take on game consoles: a cable to the TV, thermal paste and the first parts are included.", 6500, 52, FirstDay: 12),
        new(UpgradeType.WatchKit, "Watchmaker's kit", "Take on smartwatches: a magnifying glass, a tiny screwdriver, new seals and the first parts are included.", 5500, 50, FirstDay: 10),
        new(UpgradeType.LaptopBench, "Laptop bench", "Take on laptops. A battery and a port are included.", 9000, 60, FirstDay: 15),
        new(UpgradeType.MarketStall, "Market stall", "3 more phones for sale, and more buyers. Rent +400 kr.", 8000, 60, FirstDay: 13),
        new(UpgradeType.Renovation, "Renovation", "New walls and floor. Customers pay 10% more.", 8000, 60, FirstDay: 17),
        new(UpgradeType.Expansion, "The shop next door", "Room for 2 more devices for sale, and 5% more customers. Rent +1000 kr.",
            20000, 70, UpgradeType.Renovation, FirstDay: 23),
        new(UpgradeType.GrandShop, "Grand reopening", "Customers pay 10% more and wait 20% longer. Rent +2000 kr.",
            40000, 75, UpgradeType.Expansion, FirstDay: 32),

        // The long goal. It gives nothing back in money.
        new(UpgradeType.YouthRoom, "Youth workshop 1: a room", "Clear out the room behind the shop. For young people who want to learn.",
            30000, 60, UpgradeType.Renovation, FirstDay: 29),
        new(UpgradeType.YouthTools, "Youth workshop 2: tools", "Six small benches, good lamps, and tools that aren't yours.",
            50000, 60, UpgradeType.YouthRoom, FirstDay: 36),
        new(UpgradeType.YouthDoors, "Youth workshop 3: open the doors", "Heating, tea and free parts, for years. Every Wednesday after closing.",
            70000, 60, UpgradeType.YouthTools, FirstDay: 43),

        // The youth workshop does give something back in the end.
        new(UpgradeType.SecondBench, "A second bench", "For Linnea, on weekdays before school. She does up to 2 simple phone repairs, for 120 kr each.",
            25000, 60, UpgradeType.YouthDoors, FirstDay: 50)
    ];

    public static Upgrade Get(UpgradeType type) => All.Single(u => u.Type == type);
}
