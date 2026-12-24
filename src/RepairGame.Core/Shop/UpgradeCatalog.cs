namespace RepairGame.Core.Shop;

public static class UpgradeCatalog
{
    public static IReadOnlyList<Upgrade> All { get; } =
    [
        new(UpgradeType.WaitingChairs, "Waiting chairs", "Customers wait 30% longer.", 800, 0),
        new(UpgradeType.ShopSign, "New shop sign", "20% more customers.", 1200, 35),
        new(UpgradeType.BookingPage, "Booking page", "Customers book a time on the computer, tell you what's wrong and pay 10% more.", 900, 35),
        new(UpgradeType.BulkSupplier, "Bulk supplier deal", "Parts cost 20% less.", 1500, 40),
        new(UpgradeType.MicroSolderingStation, "Micro-soldering station", "Take on motherboard repairs.", 3000, 40),
        new(UpgradeType.TabletKit, "Tablet kit", "Take on tablets. A battery and a port are included.", 2000, 45),
        new(UpgradeType.LaptopBench, "Laptop bench", "Take on laptops. A battery and a port are included.", 4000, 55),
        new(UpgradeType.MarketStall, "Market stall", "3 more phones for sale, and more buyers. Rent +200 kr.", 4500, 50),
        new(UpgradeType.Renovation, "Renovation", "New walls and floor. Customers pay 10% more.", 2500, 50),
        new(UpgradeType.Expansion, "The shop next door", "A display case for 2 more phones, and 10% more customers. Rent +300 kr.",
            7000, 65, UpgradeType.Renovation),
        new(UpgradeType.GrandShop, "Grand reopening", "Customers pay 10% more and wait 20% longer. Rent +500 kr.",
            12000, 80, UpgradeType.Expansion)
    ];

    public static Upgrade Get(UpgradeType type) => All.Single(u => u.Type == type);
}
