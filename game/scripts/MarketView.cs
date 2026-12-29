using System.Linq;
using Godot;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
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
    private PresentPanel _presentPanel = null!;

    // On the free side of the square, above the tables of the flea market.
    private static readonly (string Seller, Vector2 Position)[] ChristmasStalls =
        [("Bengt", new Vector2(600, 545)), ("Sonja", new Vector2(930, 545))];
    private static readonly Vector2 ChristmasTree = new(250, 640);

    private static readonly Vector2 Fountain = new(680, 734);
    private static bool HasFountain => TownProjects.IsBuilt(Session.Workshop, TownProjects.Fountain);

    private static bool OwnsStall => Session.Workshop.Upgrades.Has(UpgradeType.MarketStall);

    // In front of the fountain, when there is one.
    private static float PathY => HasFountain ? 750 : 706;

    protected override Vector2 WorldSize => new(1400, 900);
    protected override Vector2 StartPosition => RoadIn;

    protected override string Hint =>
        ChristmasMarket.IsOpen(Session.Day) ? "The Christmas market! Buy something small for somebody you know." :
        FleaMarket.IsOpen(Session.Day) ? "The flea market is here! Every table has a story, and most of them are lies."
        : "The market square. The flea market is here on Saturdays.";

    protected override void BuildStreet()
    {
        AddStreetPicture("market");

        foreach (var x in new[] { 170, 530, 930, 1330 })
            AddLamp(x, 470);

        // Things that make the square feel lived in.
        Sorted.AddChild(TownArt.Create("bin", new Vector2(1290, 470)));
        Sorted.AddChild(TownArt.Create("crates", new Vector2(476, 436)));
        Sorted.AddChild(TownArt.Create("bench", new Vector2(260, 760)));
        Sorted.AddChild(TownArt.Create("bench", new Vector2(1010, 760)));
        Block(200, 732, 320, 762);
        Block(950, 732, 1070, 762);

        AddPassersby(Passersby.AtMarket(Session.DayNumber, IsEvening, Session.Day.BusyInTown()), new Vector2(850, 650),
            [new(-50, PathY), new(560, PathY, 4, Facing.Up), new(1450, PathY)],
            [new(1450, 496), new(420, 496, 4, Facing.Up), new(-50, 496)],
            [new(-50, 570), new(400, 575, 3), new(1020, 570), new(1450, 570)]);
        AddSparrows(new Vector2(560, 760), new Vector2(592, 772), new Vector2(1230, 730));

        if (HasFountain)
        {
            Sorted.AddChild(TownArt.Create("fountain", Fountain));
            Block(Fountain.X - 74, Fountain.Y - 40, Fountain.X + 74, Fountain.Y - 4);
            AddGlow(Fountain + new Vector2(0, -60), 1.4f);
        }

        if (!YearEnd.IsLastEvening(Session.Day))
            AddPerson(PartsDealer.OwnerName, NillaSpot + new Vector2(62, -18));

        Sorted.AddChild(TownArt.Create(OwnsStall ? "your_stall" : "empty_stall", StallSpot));
        AddStallPhones();
        if (OwnsStall)
            AddGlow(StallSpot + new Vector2(0, -70), 1.6f);

        if (FleaMarket.IsOpen(Session.Day))
            BuildFleaMarket();
        if (ChristmasMarket.IsOpen(Session.Day))
            BuildChristmasMarket();

        Block(0, 0, WorldSize.X, FrontY + 6);
        Block(0, SquareBottom - 20, WorldSize.X, WorldSize.Y);
        Block(-40, 0, 40, WorldSize.Y);
        Block(1360, 0, 1440, WorldSize.Y);
        Block(StallSpot.X - 80, StallSpot.Y - 40, StallSpot.X + 80, StallSpot.Y);
        AddGlow(new Vector2(330, 330), 1.6f);
        AddGlow(new Vector2(720, 260), 1.8f);
        AddGlow(new Vector2(1130, 260), 1.8f);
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
        _partsPanel = AddPanel(new OrderPanel { IsDealer = true });
        _partsPanel.OrderPlaced += message => Session.Message = message;

        AddSpot("Main Street", RoadIn, () => GoTo(GameSession.TownScene, GameSession.FromMarket));
        if (!YearEnd.IsLastEvening(Session.Day))
            AddSpot(PartsDealer.OwnerName, NillaSpot, TalkToNilla);
        AddSpot(OwnsStall ? "Your stall" : "Empty stall", StallSpot + new Vector2(0, 28), LookAtStall);
        AddClosedPlace("Door", new Vector2(720, 428), "Somebody lives here. They have a very judgmental cat in the window.");
        AddClosedPlace("Door", new Vector2(1130, 428), "\"Office for rent. Third floor, no lift, great view of the toasters.\"");

        if (HasFountain)
            AddSpot("The fountain", Fountain + new Vector2(0, 14), () => TalkAtProject(TownProjects.Fountain, "The water sounds like somebody who has a lot to tell. You throw in a krona."));

        AddTownsperson(TownPlace.Market, new Vector2(780, 500));
        AddTownJobs(MeetingPlace.Market, [new(440, 524), new(1060, 508), new(1240, 524)], [new(400, 700), new(850, 712), new(1240, 690)]);

        if (ChristmasMarket.IsOpen(Session.Day))
        {
            _presentPanel = AddPanel(new PresentPanel { Position = new Vector2(166, 88) });
            foreach (var (_, position) in ChristmasStalls)
                AddSpot("Christmas market", position + new Vector2(0, 28), _presentPanel.Open);
            AddClosedPlace("Christmas tree", ChristmasTree + new Vector2(0, 26), "It's a little crooked. Everybody in town has an opinion about who did it.");
        }

        if (!FleaMarket.IsOpen(Session.Day))
            return;

        foreach (var (_, position) in Tables)
            AddSpot("Flea market", position + new Vector2(0, 28), _fleaPanel.Open);
    }

    private void BuildChristmasMarket()
    {
        foreach (var (seller, position) in ChristmasStalls)
        {
            // The stall has a back wall, so they stand next to it.
            AddPerson(seller, position + new Vector2(-104, 0));
            Sorted.AddChild(TownArt.Create("christmas_stall", position));
            AddGlow(position + new Vector2(0, -70), 1.8f);
            Block(position.X - 80, position.Y - 40, position.X + 80, position.Y);
        }

        AddChristmasTree(ChristmasTree);
    }

    private void BuildFleaMarket()
    {
        foreach (var (seller, position) in Tables)
        {
            AddPerson(seller, position + new Vector2(0, -34));
            Sorted.AddChild(TownArt.Create("flea_table", position));
            AddGlow(position + new Vector2(0, -50), 1.5f);
            Block(position.X - 64, position.Y - 40, position.X + 64, position.Y);
        }
    }

    // The phones that don't fit in the shop are for sale here.
    private void AddStallPhones()
    {
        if (!OwnsStall)
            return;

        var models = Session.Workshop.AtStall.Select(p => p.Device.Model).ToList();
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
            Session.Say("\"Sorry, closed on Sundays. I'm only standing here because I like the square.\"");
    }

    private static void LookAtStall() => Session.Say(OwnsStall
        ? "Your own stall. What doesn't fit in the shop is sold here."
        : "\"Market stall for rent.\" It needs some paint. You can rent it from the Builders on the computer.");
}
