using System.Linq;
using Godot;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

/// <summary>The market square, at the end of Main Street: Nilla's parts, the flea market and the player's own stall.</summary>
public partial class MarketView : StreetView
{
    private const float FrontY = 400f;
    private const float SquareBottom = 800f;

    private static readonly Vector2 RoadIn = new(90, 560);
    private static readonly Vector2 NillaSpot = new(330, 446);
    private static readonly Vector2 StallSpot = new(1130, 640);

    private static readonly (string Seller, Vector2 Position)[] Tables =
    [
        ("Seller 1", new Vector2(480, 640)),
        ("Seller 2", new Vector2(680, 640)),
        ("Seller 3", new Vector2(880, 640))
    ];

    private UsedPhonePanel _fleaPanel = null!;
    private OrderPanel _partsPanel = null!;

    private static bool OwnsStall => Session.Workshop.Upgrades.Has(UpgradeType.MarketStall);

    protected override Vector2 WorldSize => new(1400, 900);
    protected override Vector2 StartPosition => RoadIn;

    protected override string Hint =>
        FleaMarket.IsOpen(Session.Day) ? "The flea market is here! Every table has a story, and most of them are lies."
        : "The market square. The flea market is here on Saturdays.";

    protected override void BuildStreet()
    {
        if (!TryAddStreetPicture("market"))
            DrawSquare();

        foreach (var x in new[] { 170, 530, 930, 1330 })
            AddLamp(x, 470);

        // Things that make the square feel lived in.
        Sorted.AddChild(TownArt.Create("bin", new Vector2(1290, 470), TownArt.Bin));
        Sorted.AddChild(TownArt.Create("crates", new Vector2(476, 436), TownArt.Crates));
        Sorted.AddChild(TownArt.Create("bench", new Vector2(260, 760), TownArt.Bench));
        Sorted.AddChild(TownArt.Create("bench", new Vector2(1010, 760), TownArt.Bench));
        Block(200, 732, 320, 762);
        Block(950, 732, 1070, 762);

        AddPerson(PartsDealer.OwnerName, NillaSpot + new Vector2(62, -18));

        Sorted.AddChild(TownArt.Create(OwnsStall ? "your_stall" : "empty_stall", StallSpot,
            c => TownArt.Stall(c, OwnsStall ? "#3b6e9e" : "#797979")));
        AddStallPhones();
        if (OwnsStall)
            AddGlow(StallSpot + new Vector2(0, -70), 1.6f);

        if (FleaMarket.IsOpen(Session.Day))
            BuildFleaMarket();

        Block(0, 0, WorldSize.X, FrontY + 6);
        Block(0, SquareBottom - 20, WorldSize.X, WorldSize.Y);
        Block(-40, 0, 40, WorldSize.Y);
        Block(1360, 0, 1440, WorldSize.Y);
        Block(StallSpot.X - 80, StallSpot.Y - 40, StallSpot.X + 80, StallSpot.Y);
        AddGlow(new Vector2(330, 330), 1.6f);
        AddGlow(new Vector2(720, 260), 1.8f);
        AddGlow(new Vector2(1130, 260), 1.8f);
    }

    private void DrawSquare()
    {
        var ground = new PixelCanvas();
        AddChild(ground);
        Grass(ground, WorldSize);
        Paving(ground, 0, FrontY, WorldSize.X, SquareBottom - FrontY, "#b3a28c");
        Paving(ground, 0, 500, 200, 120, "#8f877c");

        // A ring of darker stones in the middle of the square.
        Paving(ground, 392, 676, 576, 48, "#9c8b76");

        AddChild(TownArt.Create("tree", new Vector2(60, 384), TownArt.Tree));
        AddChild(TownArt.Create("nilla_shop", new Vector2(330, FrontY), TownArt.PartsShop));
        AddChild(TownArt.Create("market_house_1", new Vector2(720, FrontY), TownArt.YellowHouse));
        AddChild(TownArt.Create("market_house_2", new Vector2(1130, FrontY), TownArt.GreenHouse));
        AddSign("Nilla's Parts", new Vector2(330, 254));

        foreach (var (x, y) in new[] { (120, 880), (360, 896), (640, 884), (900, 896), (1260, 880) })
            AddChild(TownArt.Create("tree", new Vector2(x, y), TownArt.Tree));

        foreach (var x in new[] { 180, 600, 846, 1000, 1262 })
            AddChild(TownArt.Create("flower_pot", new Vector2(x, 424), TownArt.FlowerPot));
    }

    protected override void BuildPlaces()
    {
        _fleaPanel = AddPanel(new UsedPhonePanel
        {
            Position = new Vector2(96, 88),
            Title = "The flea market",
            EmptyText = "Only toasters left. There are always toasters left.",
            GetOffers = () => Session.Day.FleaMarketOffers
        });
        _partsPanel = AddPanel(new OrderPanel { IsDealer = true, Position = new Vector2(236, 90), CustomMinimumSize = new Vector2(680, 0) });
        _partsPanel.OrderPlaced += message => Session.Message = message;

        AddSpot("Main Street", RoadIn, () => GoTo(GameSession.TownScene, GameSession.FromMarket));
        AddSpot(PartsDealer.OwnerName, NillaSpot, TalkToNilla);
        AddSpot(OwnsStall ? "Your stall" : "Empty stall", StallSpot + new Vector2(0, 28), LookAtStall);
        AddClosedPlace("Door", new Vector2(720, 428), "Somebody lives here. They have a very judgmental cat in the window.");
        AddClosedPlace("Door", new Vector2(1130, 428), "\"Office for rent. Third floor, no lift, great view of the toasters.\"");

        AddTownsperson(TownPlace.Market, new Vector2(780, 500));

        if (!FleaMarket.IsOpen(Session.Day))
            return;

        foreach (var (_, position) in Tables)
            AddSpot("Flea market", position + new Vector2(0, 28), _fleaPanel.Open);
    }

    private void BuildFleaMarket()
    {
        foreach (var (seller, position) in Tables)
        {
            AddPerson(seller, position + new Vector2(0, -34));
            Sorted.AddChild(TownArt.Create("flea_table", position, TownArt.FleaTable));
            AddGlow(position + new Vector2(0, -50), 1.5f);
            Block(position.X - 64, position.Y - 40, position.X + 64, position.Y);
        }
    }

    // The phones that don't fit in the shop are for sale here.
    private void AddStallPhones()
    {
        if (!OwnsStall)
            return;

        var spotsInShop = Session.Workshop.WindowSpots - 3;
        var models = Session.Workshop.OwnPhones.Where(p => p.IsInWindow).Skip(spotsInShop).Select(p => p.Device.Model).ToList();
        var phones = new PixelCanvas { Position = StallSpot + new Vector2(0, 1) };
        for (var i = 0; i < models.Count; i++)
            DeviceIcons.AddTo(phones, models[i], new Rect2(-54 + i * 42, -78, 22, 36));
        Sorted.AddChild(phones);
    }

    private void TalkToNilla()
    {
        if (Session.FindTownDialogue(PartsDealer.OwnerName) is { } dialogue)
            DialogueBox.Open(dialogue, OpenParts);
        else
            OpenParts();
    }

    private void OpenParts()
    {
        if (PartsDealer.IsOpen(Session.Day))
            _partsPanel.Open(Session.Workshop, Session.Day);
        else
            Session.Message = "\"Sorry, closed on Sundays. I'm only standing here because I like the square.\"";
    }

    private static void LookAtStall() => Session.Message = OwnsStall
        ? "Your own stall. Phones that don't fit in the shop window are sold here."
        : "\"Market stall for rent.\" It needs some paint. You can rent it under Shop upgrades after closing.";
}
