using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>Main Street seen from above. Open in the morning and in the evening, and time stands still here.</summary>
public partial class TownView : StreetView
{
    private const float WorldWidth = 1800f;
    private const float WorldHeight = 1000f;
    private const float FrontY = 400f;       // where the houses meet the pavement
    private const float RoadTop = 470f;
    private const float RoadBottom = 620f;
    private const float FenceY = 730f;

    private static readonly Vector2 ShopDoor = new(195, 428);
    private static readonly Vector2 AlleyDoor = new(600, 238);
    private static readonly Vector2 IngasBench = new(860, 668);
    private static readonly Vector2 EastRoad = new(1660, 545);
    private static readonly Vector2 CafeDoor = new(880, 428);
    private static readonly Vector2 BarDoor = new(1320, 428);
    private static readonly Vector2 ParkGate = new(1250, 706);
    private static readonly Vector2 FixItFastDoor = new(1668, 428);
    private static readonly Vector2 ViggosSpot = new(1590, 462);

    // FixItFast had the bus stop moved across the street. It was in the way of their sign.
    private static Vector2 BusStop => HasFixItFast ? new Vector2(1430, 664) : new Vector2(1610, 456);

    private NoticePanel _noticePanel = null!;

    private static bool IsRoadOpen => MarketDistrict.IsRoadOpen(Session.DayNumber);

    private static bool HasFixItFast => FixItFast.IsBuilding(Session.DayNumber) || FixItFast.IsOpen(Session.DayNumber);

    protected override Vector2 WorldSize => new(WorldWidth, WorldHeight);

    protected override Vector2 StartPosition => Session.ArrivalPoint switch
    {
        GameSession.FromAlley => AlleyDoor,
        GameSession.FromMarket => EastRoad,
        GameSession.FromCafe => CafeDoor,
        GameSession.FromBar => BarDoor,
        GameSession.FromPark => ParkGate,
        _ => ShopDoor
    };

    protected override string Hint => IsEvening
        ? "The shop is closed for the day. Look around, then go home through the shop and sleep."
        : Session.Day.IsDayOff ? "Your day off. Nobody is waiting for you, so look around."
        : "A quiet morning. The shop opens when you do, so take your time.";

    protected override void BuildStreet()
    {
        if (!TryAddStreetPicture($"main_street_{Session.Workshop.Upgrades.ShopStage}"))
        {
            BuildGround();
            BuildHouses();
        }

        if (HasFixItFast)
            AddFixItFast();

        AddWindowPhones();
        BuildWalls();
        BuildStreetThings();
        AddGlow(new Vector2(340, 345), 1.7f);

        if (SuneShop.IsOpen(Session.Day))
            AddGlow(new Vector2(600, 190), 1.6f);
    }

    // --- What you can do here ---

    protected override void BuildPlaces()
    {
        _noticePanel = AddPanel(new NoticePanel { Position = new Vector2(226, 84) });

        AddSpot("Your shop", ShopDoor, () => GoTo(GameSession.ShopScene, GameSession.FromTown));
        AddSpot("Notice board", new Vector2(475, 428), () => _noticePanel.Open(Session.DayNumber));
        AddSpot("Sune's Umbrellas", AlleyDoor, EnterSuneShop);

        AddTownsperson(TownPlace.NoticeBoard, new Vector2(545, 440));
        AddTownsperson(TownPlace.BusStop, BusStop + new Vector2(-50, 10));

        // The street opens up one place at a time.
        AddPlace("Cafe", CafeDoor, Cafe.IsOpen(Session.Day), GameSession.CafeScene,
            $"\"Opening on {Calendar.WeekdayOf(Cafe.OpensOnDay)}!\" Somebody inside is arguing with an oven.");
        AddPlace("Bar", BarDoor, Bar.IsOpen(Session.Day), GameSession.BarScene,
            Session.DayNumber < Bar.OpensOnDay
                ? $"\"Back on {Calendar.WeekdayOf(Bar.OpensOnDay)}. Gone fishing.\" Somewhere inside, a radio is still on."
                : "The bar opens in the evening. Somewhere inside, a radio is still on.");
        AddPlace("Park gate", ParkGate, Park.IsOpen(Session.Day), GameSession.ParkScene,
            "\"Open tomorrow.\" They are fixing the fountain. You can hear it dripping.");

        if (FixItFast.IsBuilding(Session.DayNumber))
            AddClosedPlace("Building site", FixItFastDoor,
                $"\"FixItFast. Opening on {Calendar.WeekdayOf(FixItFast.OpensOnDay)}!\" Repairs in nine minutes. That can't be good for anyone.");
        else if (FixItFast.IsOpen(Session.DayNumber))
        {
            AddClosedPlace("FixItFast", FixItFastDoor, FixItFast.HasSale(Session.DayNumber) && !FixItFast.HasTruce(Session.Workshop)
                ? "FAST THURSDAY! There is a queue, a trumpet and a lot of balloons. It will be quiet at your place today."
                : "Everything is white, and a clock counts every repair. Their prices are about a quarter lower than yours.");
            AddSpot(ViggoStory.Name, ViggosSpot + new Vector2(0, 14), TalkToViggo);
        }

        if (IsRoadOpen)
            AddSpot("The market square", EastRoad, () => GoTo(GameSession.MarketScene, GameSession.FromTown));
        else
            AddClosedPlace("Roadworks", EastRoad, "The road is closed. \"Open on Saturday,\" says a man in a yellow vest.");

        if (IngaStory.IsInTown(Session.Day, Session.Workshop, Session.SeenDialogues))
            AddSpot(IngaStory.CustomerName, IngasBench + new Vector2(0, 26), TalkToInga);
    }

    private void AddPlace(string name, Vector2 position, bool isOpen, string scene, string closedMessage)
    {
        if (isOpen)
            AddSpot(name, position, () => GoTo(scene, GameSession.FromTown));
        else
            AddClosedPlace(name, position, closedMessage);
    }

    private void EnterSuneShop()
    {
        if (SuneShop.IsOpen(Session.Day))
        {
            GoTo(GameSession.SuneScene, GameSession.FromTown);
            return;
        }

        Session.Message = $"Locked. A note on the door says: {SuneShop.DescribeOpenDays()}, evenings only.";
    }

    private void TalkToInga()
    {
        var dialogue = Session.FindTownDialogue(IngaStory.CustomerName);

        if (dialogue is null)
            Session.Message = "Inga is busy with the sparrows. Come back tomorrow for more gossip.";
        else
            DialogueBox.Open(dialogue);
    }

    private void TalkToViggo()
    {
        var dialogue = Session.FindTownDialogue(ViggoStory.Name);

        if (dialogue is null)
            Session.Message = "Viggo is counting balloons. Come back tomorrow.";
        else
            DialogueBox.Open(dialogue);
    }

    // --- Building the scene ---

    private void BuildGround()
    {
        var ground = new PixelCanvas();
        AddChild(ground);

        Grass(ground, WorldSize);
        Paving(ground, 520, 120, 160, FrontY - 120, "#76706c");
        Paving(ground, 0, FrontY, WorldWidth, RoadTop - FrontY, "#b3a899");
        Paving(ground, 0, RoadBottom, WorldWidth, FenceY - RoadBottom, "#b3a899");

        ground.Rect(0, RoadTop, WorldWidth, RoadBottom - RoadTop, "#5d5a5e");
        ground.Rect(0, RoadTop, WorldWidth, 8, "#8f877c").Rect(0, RoadTop + 8, WorldWidth, 4, "#47454a");
        ground.Rect(0, RoadBottom - 8, WorldWidth, 8, "#8f877c");
        var random = new Random(7);
        for (var i = 0; i < 160; i++)
            ground.Rect(random.Next(0, 450) * 4, random.Next(122, 150) * 4, 6, 2, "#6f6b6e");
        for (var x = 24; x < WorldWidth; x += 96)
            ground.Rect(x, 540, 48, 4, "#d8cda8");
    }

    private void BuildHouses()
    {
        var stage = Session.Workshop.Upgrades.ShopStage;
        var trees = new List<int> { 1730 };
        if (stage < 2)
            trees.Add(60);
        if (!HasFixItFast)
            trees.Add(1620);

        foreach (var x in trees)
            AddChild(TownArt.Create("tree", new Vector2(x, 380), TownArt.Tree));

        if (stage >= 2)
            AddChild(TownArt.Create("repair_shop_annex", new Vector2(82, FrontY), c => TownArt.ShopAnnex(c, stage)));

        AddChild(TownArt.Create("sune_shop", new Vector2(600, 210), TownArt.SuneShop));
        AddChild(TownArt.Create(stage == 0 ? "repair_shop" : $"repair_shop_{stage}", new Vector2(330, FrontY), c => TownArt.RepairShop(c, stage)));

        AddChild(TownArt.Create("cafe", new Vector2(880, FrontY), TownArt.Cafe));
        AddChild(TownArt.Create("market_hall", new Vector2(1320, FrontY), TownArt.Market));
        AddChild(TownArt.Create("notice_board", new Vector2(475, FrontY + 4), TownArt.NoticeBoard));

        AddSign(stage >= 3 ? "Repairs of all kinds" : "Phone Repairs", new Vector2(330, 262));
        AddSign("Umbrellas", new Vector2(600, 112));
        AddSign("Cafe", new Vector2(880, 252));
        AddSign("Ralf's Bar", new Vector2(1320, 238));

        // The park behind the fence.
        AddChild(TownArt.Create("fountain", new Vector2(1250, 900), TownArt.Fountain));
        foreach (var (x, y) in new[] { (110, 860), (330, 940), (560, 850), (790, 930), (1010, 860), (1480, 870), (1690, 940) })
            AddChild(TownArt.Create("tree", new Vector2(x, y), TownArt.Tree));

        var fence = new PixelCanvas();
        AddChild(fence);
        for (var x = 0; x < WorldWidth; x += 24)
            if (x is < 1200 or > 1284)
                fence.Box(x, FenceY - 24, 10, 42, "#e8dcc8");
        fence.Rect(0, FenceY - 12, 1200, 6, "#d2c7b0").Rect(1300, FenceY - 12, WorldWidth - 1300, 6, "#d2c7b0");
        fence.Box(1200, FenceY - 44, 100, 60, "#3d4248");
        for (var x = 1212; x < 1292; x += 16)
            fence.Rect(x, FenceY - 36, 8, 44, "#737b84");
    }

    // Not a part of the street's picture, because it only appears after a week.
    private void AddFixItFast()
    {
        var isOpen = FixItFast.IsOpen(Session.DayNumber);
        var name = $"fixitfast_{(isOpen ? "open" : "soon")}_{(IsEvening ? "evening" : "day")}";
        AddChild(TownArt.Create(name, new Vector2(1650, FrontY + ArtStyle.Pick(0, 16)), c => TownArt.FixItFast(c, isOpen)));

        if (!ArtStyle.IsModern && isOpen)
            AddSign("FixItFast", new Vector2(1650, 262));
        if (isOpen)
            AddGlow(new Vector2(1650, 330), 1.8f);
    }

    // The same phones as on the window sill inside.
    private void AddWindowPhones()
    {
        var phones = new PixelCanvas();
        AddChild(phones);
        var models = Session.Workshop.OwnPhones.Where(p => p.IsInWindow).Take(3).Select(p => p.Device.Model).ToList();
        for (var i = 0; i < models.Count; i++)
            DeviceIcons.AddTo(phones, models[i], new Rect2(282 + i * 40, FrontY - 70, 22, 40));
    }

    private void BuildStreetThings()
    {
        foreach (var x in new[] { 110, 700, 1100, HasFixItFast ? 1490 : ArtStyle.Pick(1580, 1490) })
            AddLamp(x, 462);

        if (ArtStyle.IsModern)
        {
            Sorted.AddChild(TownArt.Create("bus_stop", BusStop, _ => { }));
            Block(BusStop.X - 96, BusStop.Y - 26, BusStop.X + 96, BusStop.Y);
        }

        if (!IsRoadOpen)
            Sorted.AddChild(TownArt.Create("road_block", new Vector2(1720, 615), TownArt.RoadBlock));
        Sorted.AddChild(TownArt.Create("road_block", new Vector2(20, 615), TownArt.RoadBlock));
        Sorted.AddChild(TownArt.Create("bench", IngasBench, TownArt.Bench));
        Sorted.AddChild(TownArt.Create("bin", new Vector2(960, 668), TownArt.Bin));
        Sorted.AddChild(TownArt.Create("mailbox", new Vector2(1060, 440), TownArt.Mailbox));
        foreach (var x in ArtStyle.IsModern ? [] : new[] { 262, 800, 960 })
            AddChild(TownArt.Create("flower_pot", new Vector2(x, 422), TownArt.FlowerPot));

        if (FixItFast.IsOpen(Session.DayNumber))
            AddPerson(ViggoStory.Name, ViggosSpot);

        if (IngaStory.IsInTown(Session.Day, Session.Workshop, Session.SeenDialogues))
            AddPerson(IngaStory.CustomerName, IngasBench + new Vector2(-28, 2));
    }

    private void BuildWalls()
    {
        Block(0, 0, 520, FrontY + 6);                  // the repair shop
        Block(520, 0, 680, 216);                       // Sune's shop, at the end of the alley
        Block(680, 0, WorldWidth, FrontY + 6);         // the cafe and the bar
        Block(0, FenceY - 10, WorldWidth, FenceY + 40);
        Block(-40, 0, 44, WorldHeight);
        Block(1700, 0, WorldWidth, WorldHeight);
        Block(IngasBench.X - 60, IngasBench.Y - 28, IngasBench.X + 60, IngasBench.Y + 2);
    }
}
