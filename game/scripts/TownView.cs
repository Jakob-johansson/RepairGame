using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>Main Street seen from above. Open in the morning and in the evening, and time stands still here.</summary>
public partial class TownView : StreetView
{
    private const float WorldWidth = 1800f;
    private const float WorldHeight = 1000f;
    private const float FrontY = 400f;       // where the houses meet the pavement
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

    private static readonly Vector2 Board = new(528, 462);

    // In front of the houses, but out of the way of everybody who walks by.
    private static readonly Vector2[] WaitingPlaces = [new(1130, 474), new(1010, 474), new(950, 474)];
    private static readonly Vector2[] LostPlaces = [new(1330, 692), new(1120, 696), new(1540, 470)];
    private static readonly Vector2 CallerPlace = new(748, 474);

    private NoticePanel _noticePanel = null!;
    private StreetBoard _board = null!;

    // The last evening of the year there are no cars. The tree stands in the middle of the road, with everybody around it.
    private static readonly Vector2 YearTree = new(900, 570);
    private static readonly (string Name, Vector2 Position)[] LastEveningGuests =
    [
        ("Grandma Inga", new Vector2(800, 600)), ("Agneta", new Vector2(690, 570)), ("Lisa", new Vector2(610, 610)),
        ("Mehmet", new Vector2(720, 500)), ("Kevin", new Vector2(520, 540)), ("Emelie", new Vector2(1000, 600)),
        ("Ralf", new Vector2(1090, 540)), ("Nilla", new Vector2(1170, 600)), ("Sune", new Vector2(1000, 500)),
        ("Viggo", new Vector2(1270, 560))
    ];

    private static readonly Vector2 Clock = new(330, 672);

    private YearEndPanel _yearEndPanel = null!;

    private const string OutAtTheTree = "Dark and locked. Everybody is out by the tree tonight.";

    private static bool IsLastEvening => YearEnd.IsLastEvening(Session.Day);

    /// <summary>Everybody the player has got to know. Viggo only comes if there is peace.</summary>
    private static IEnumerable<(string Name, Vector2 Position)> GuestsTonight => LastEveningGuests.Where(g =>
        g.Name == ViggoStory.Name ? FixItFast.HasTruce(Session.Workshop) : Session.Dialogues.HasMet(g.Name, Session.SeenDialogues));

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

    protected override string Hint => IsLastEvening
        ? YearEnd.IsTime(Session.Day, Session.SeenDialogues) ? "The last evening of the year. Everybody is out. Say hello, and go to the tree when you're ready."
            : "Happy new year! The shop opens at nine tomorrow, like always."
        : IsEvening
        ? "The shop is closed for the day. Look around, then go home through the shop and sleep."
        : Session.Day.IsDayOff ? "Your day off. Nobody is waiting for you, so look around."
        : "A quiet morning. The shop opens when you do, so take your time.";

    protected override void BuildStreet()
    {
        _ = Session.Day.StreetOffer; // whoever it is, they aren't out for a walk as well
        AddStreetPicture($"main_street_{Session.Workshop.Upgrades.ShopStage}");

        if (Session.Workshop.Look.HasOwnName)
            AddShopName();
        if (HasFixItFast)
            AddFixItFast();

        AddWindowPhones();
        AddSmoke(464, 34);
        AddSmoke(1024, 28);
        BuildWalls();
        BuildStreetThings();
        AddGlow(new Vector2(340, 345), 1.7f);
        if (TownProjects.IsBuilt(Session.Workshop, TownProjects.Mast))
        {
            AddChild(TownArt.Create("radio_mast", new Vector2(1240, 106)));
            AddChild(TownArt.Create(RadioStory.IsOnAir(Session.SeenDialogues) ? "radio_sign_on" : "radio_sign_off", new Vector2(BarDoor.X, 290)));
        }
        if (TownProjects.IsBuilt(Session.Workshop, TownProjects.Clock))
            AddClock();

        if (SuneShop.IsOpen(Session.Day))
            AddGlow(new Vector2(600, 190), 1.6f);
    }

    // --- What you can do here ---

    protected override void BuildPlaces()
    {
        _noticePanel = AddPanel(new NoticePanel { Position = new Vector2(16, 78) });

        AddSpot("Your shop", ShopDoor, () => GoTo(GameSession.ShopScene, GameSession.FromTown));
        AddSpot("Notice board", Board + new Vector2(0, 14), () =>
        {
            _noticePanel.Open(Session.DayNumber);
            _board.Refresh();
        });
        AddSpot("Sune's Umbrellas", AlleyDoor, EnterSuneShop);

        if (TownProjects.IsBuilt(Session.Workshop, TownProjects.Lights))
        {
            AddChild(new StreetLights(IsEvening));
            AddSpot("The lights", new Vector2(330, 480), () => TalkAtProject(TownProjects.Lights,
                "Two hundred and six lights. One of them blinks. It's fine. It's supposed to."));
        }
        if (TownProjects.IsBuilt(Session.Workshop, TownProjects.Clock))
            AddSpot("The town clock", Clock + new Vector2(0, 18), () => TalkAtProject(TownProjects.Clock,
                "Three minutes slow. The whole street has agreed to be."));

        if (IsLastEvening)
        {
            AddLastEvening();
        }
        else
        {
            AddTownsperson(TownPlace.NoticeBoard, new Vector2(626, 448));
            AddTownsperson(TownPlace.BusStop, BusStop + new Vector2(-50, 10));
            AddTownJobs(MeetingPlace.Mailbox, WaitingPlaces, LostPlaces);
            AddStreetOffer(CallerPlace);
        }

        // The street opens up one place at a time.
        AddPlace("Cafe", CafeDoor, Cafe.IsOpen(Session.Day), GameSession.CafeScene,
            IsLastEvening ? OutAtTheTree : $"\"Opening on {Calendar.WeekdayOf(Cafe.OpensOnDay)}!\" Somebody inside is arguing with an oven.");
        AddPlace("Bar", BarDoor, Bar.IsOpen(Session.Day), GameSession.BarScene,
            IsLastEvening ? OutAtTheTree : Session.DayNumber < Bar.OpensOnDay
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
            if (!IsLastEvening)
                AddSpot(ViggoStory.Name, ViggosSpot + new Vector2(0, 14), TalkToViggo);
        }

        if (IsRoadOpen)
            AddSpot("The market square", EastRoad, () => GoTo(GameSession.MarketScene, GameSession.FromTown));
        else
            AddClosedPlace("Roadworks", EastRoad, "The road is closed. \"Open on Saturday,\" says a man in a yellow vest.");

        if (!IsLastEvening && IngaStory.IsInTown(Session.Day, Session.Workshop, Session.SeenDialogues))
            AddSpot(IngaStory.CustomerName, IngasBench + new Vector2(0, 26), TalkToInga);
    }

    private void AddPlace(string name, Vector2 position, bool isOpen, string scene, string closedMessage)
    {
        if (isOpen)
            AddSpot(name, position, () => GoTo(scene, GameSession.FromTown));
        else
            AddClosedPlace(name, position, closedMessage);
    }

    // --- The last evening of the year ---

    private void AddLastEvening()
    {
        _yearEndPanel = AddPanel(new YearEndPanel());
        AddSpot("The tree", YearTree + new Vector2(0, 26), () =>
        {
            if (YearEnd.IsTime(Session.Day, Session.SeenDialogues))
                _yearEndPanel.Open(() => Session.Announce("Somebody takes a photograph. \"Everybody look here! Kevin, not at the ice!\""));
            else
                Session.Say("Another year. The lights blink a little unevenly. You could fix that. Not tonight.");
        });

        foreach (var (name, position) in GuestsTonight)
            AddSpot(name, position + new Vector2(0, 14), () =>
            {
                if (Session.Dialogues.FindUnlocked(name, DialogueMoment.YearEnd, Session.SeenDialogues) is { } greeting)
                    DialogueBox.Open(greeting);
            });
    }

    private void EnterSuneShop()
    {
        if (SuneShop.IsOpen(Session.Day))
        {
            GoTo(GameSession.SuneScene, GameSession.FromTown);
            return;
        }

        Session.Say($"Locked. A note on the door says: {SuneShop.DescribeOpenDays()}, evenings only.");
    }

    private void TalkToInga()
    {
        var dialogue = Session.FindTownDialogue(IngaStory.CustomerName);

        if (dialogue is null)
            Session.Say("Inga is busy with the sparrows. Come back tomorrow for more gossip.");
        else
            DialogueBox.Open(dialogue);
    }

    private void TalkToViggo()
    {
        var dialogue = Session.FindTownDialogue(ViggoStory.Name);

        if (dialogue is null)
            Session.Say("Viggo is counting balloons. Come back tomorrow.");
        else
            DialogueBox.Open(dialogue);
    }

    // --- Building the scene ---

    // Not a part of the street's picture, because it only appears after a week.
    private void AddFixItFast()
    {
        var isOpen = FixItFast.IsOpen(Session.DayNumber);
        var name = $"fixitfast_{(isOpen ? "open" : "soon")}_{(IsEvening ? "evening" : "day")}";
        AddChild(TownArt.Create(SeasonLook.PictureName($"town/{name}")["town/".Length..], new Vector2(1650, FrontY + 16)));

        if (isOpen)
            AddGlow(new Vector2(1650, 330), 1.8f);
    }

    /// <summary>The player's own name for the shop, painted over the letters above the door.</summary>
    private void AddShopName()
    {
        var stage = Session.Workshop.Upgrades.ShopStage;
        var board = stage == 0 ? new Rect2(96, 116, 138, 14) : new Rect2(112, 107, 148, 29); // in pixels of the picture
        if (ArtStyle.Find(SeasonLook.PictureName($"town/main_street_{stage}_{(IsEvening ? "evening" : "day")}")) is not { } street)
            return;

        // The colour of the board follows the light outside.
        var paint = street.GetImage().GetPixelv((Vector2I)board.Position);
        var sign = new Node2D { Position = board.Position * PixelCanvas.Pixel };
        AddChild(sign);
        var size = board.Size * PixelCanvas.Pixel;
        sign.AddChild(new PixelCanvas().Rect(0, 0, size.X, size.Y, paint));

        var look = Session.Workshop.Look;
        var ink = stage == 0 ? new Color(IsEvening ? "#b8946c" : "#e8d0a8") : ShopPicture.InkOf(look, stage);
        if (ink.Luminance < 0.4f)
            ink = new Color("#eef6ff"); // the board is dark, whatever the sign inside looks like
        sign.AddChild(ShopPicture.CreateName(look.Name, size, ink, glows: stage > 0));
    }

    // The same phones as on the window sill inside.
    private void AddWindowPhones() =>
        DeviceIcons.FillWindow(this, Session.Workshop.OnDisplay.Select(p => p.Device.Model).Where(m => m.StandsInWindow), FrontY - 26, (286, 334), (346, 422));

    private void BuildStreetThings()
    {
        foreach (var x in new[] { 110, 700, 1100, 1490 })
            AddLamp(x, 462);

        _board = new StreetBoard { Position = Board };
        Sorted.AddChild(_board);
        Block(Board.X - 56, Board.Y - 12, Board.X + 56, Board.Y);
        AddGlow(Board + new Vector2(0, -92), 1.3f);

        Sorted.AddChild(TownArt.Create("bus_stop", BusStop));
        Block(BusStop.X - 96, BusStop.Y - 26, BusStop.X + 96, BusStop.Y);

        if (!IsRoadOpen)
            Sorted.AddChild(TownArt.Create("road_block", new Vector2(1720, 615)));
        Sorted.AddChild(TownArt.Create("road_block", new Vector2(20, 615)));
        Sorted.AddChild(TownArt.Create("bench", IngasBench));
        Sorted.AddChild(TownArt.Create("bin", new Vector2(960, 668)));
        Sorted.AddChild(TownArt.Create("mailbox", new Vector2(1060, 440)));

        if (IsLastEvening)
        {
            AddChristmasTree(YearTree);
            foreach (var (name, position) in GuestsTonight)
                AddPerson(name, position);
            return;
        }

        AddLife();

        if (FixItFast.IsOpen(Session.DayNumber))
            AddPerson(ViggoStory.Name, ViggosSpot);

        if (IngaStory.IsInTown(Session.Day, Session.Workshop, Session.SeenDialogues))
            AddPerson(IngaStory.CustomerName, IngasBench + new Vector2(-28, 2));
    }

    // Two along the houses, two on the other side of the road, and one between the park and the cafe.
    private void AddLife()
    {
        AddPassersby(Passersby.OnMainStreet(Session.DayNumber, IsEvening, Session.Day.BusyInTown()), new Vector2(1130, 672),
            [new(-50, 430), new(330, 430, 4, Facing.Up), new(980, 430, 3, Facing.Up), new(1850, 430)],
            [new(1850, 630), new(600, 630), new(-50, 630)],
            [new(1250, 760), new(1250, 690), new(1255, 500), new(1000, 448), new(CafeDoor.X, 414)],
            [new(-50, 708), new(560, 708, 4), new(1850, 708)],
            [new(1850, 444), new(1210, 444, 4, Facing.Up), new(BarDoor.X, 440), new(BarDoor.X, 414)]);
        AddSparrows(new Vector2(790, 700), new Vector2(822, 712), new Vector2(938, 704), new Vector2(400, 560), new Vector2(436, 572));
    }

    // Three minutes slow, whatever the time is.
    private void AddClock()
    {
        Sorted.AddChild(TownArt.Create("town_clock", Clock));
        Block(Clock.X - 26, Clock.Y - 18, Clock.X + 26, Clock.Y);
        AddGlow(Clock + new Vector2(0, -150), 1.4f);

        var minutes = Session.Day.CurrentTime - 3;
        var hands = new PixelCanvas { Position = Clock + new Vector2(0, 1) };
        Sorted.AddChild(hands);
        AddHand(hands, minutes / 60f / 12, 8);
        AddHand(hands, minutes % 60 / 60f, 11);
    }

    private static void AddHand(PixelCanvas canvas, float turn, int length)
    {
        var direction = Vector2.Up.Rotated(turn * Mathf.Tau);
        for (var i = 0; i < length; i++)
        {
            var pixel = (direction * i).Round() * PixelCanvas.Pixel;
            canvas.Rect(pixel.X, pixel.Y - 155, 2, 2, "#3a2c3e");
        }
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
