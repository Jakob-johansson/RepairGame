using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>The shop. The player stands behind the counter, and the customers in front of it.</summary>
public partial class ShopView : RoomView
{
    private const float QueueY = 328f;
    private const float BackOfFloorY = 297f;
    private const float BehindCounterY = 274f;
    private const float QueueSpacing = 54f;
    private const float PlayerMinX = 344f;
    private const float CounterX = 374f;
    private const float ExtrasX = 442f;
    private const float StorageDoorX = 734f;
    private const float ComputerX = 584f;
    private const float BenchX = 660f;
    private const float DoorX = 52f;
    private const float TableX = 300f;

    private static readonly Vector2 FirstInQueue = new(226, QueueY);
    private const float LastInQueueX = 30f;
    private static readonly Vector2 AtCounter = new(298, 336);

    /// <summary>Right of the counter, where the player can get to them without coming out from behind it.</summary>
    private static readonly Vector2 VisitorSpot = new(500, 346);
    private const float VisitorX = 562f;

    // They are only down here while the shop is open, and then the player can't come out from behind the counter.
    private static readonly CatSpot[] CatSpots =
    [
        new(new Vector2(338, 240), 346, IsOnCounter: true),   // on the counter
        new(new Vector2(629, 279), 692, IsSoft: true),        // on the player's stool
        new(new Vector2(133, 262), null, IsSoft: true),       // on the first chair
        new(new Vector2(400, 350), null),
        new(new Vector2(204, 194), null, IsSoft: true, IsFree: () => !Session.Workshop.OnDisplay.Any(p => p.Device.Model.StandsInWindow))
    ];

    private readonly Dictionary<WaitingCustomer, CustomerNpc> _waiting = new();

    private readonly Node2D _catsOnCounter = new();
    private Node2D _customerLayer = null!;
    private ShopPicture _room = null!;
    private Node2D _counterNight = null!;
    private Node2D _displayCase = null!;
    private Node2D _windowSill = null!;
    private string? _shownDevices;
    private CustomerNpc? _counterNpc;
    private CustomerNpc? _visitor;
    private Node2D? _youths;

    private CounterPanel _counterPanel = null!;
    private PhoneHelpPanel _phoneHelp = null!;
    private ShelfPanel _shelfPanel = null!;
    private ExtrasPanel _extrasPanel = null!;
    private OrderPanel _orderPanel = null!;

    protected override string Hint => BuildHint();

    // While the shop is open the player stays behind the counter.
    protected override float MinX => TownHours.CanGoOut(Session.Day) ? DoorX : PlayerMinX;
    protected override float MaxX => 744f;

    protected override float StartX => Session.ArrivalPoint switch
    {
        GameSession.FromStorage => StorageDoorX,
        GameSession.FromBench => BenchX,
        GameSession.FromTown => DoorX,
        _ => CounterX
    };

    public override void _Ready()
    {
        base._Ready();
        SyncCustomers(placeInstantly: true);
        SyncVisitor(placeInstantly: true);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        SyncCustomers(placeInstantly: false);
        SyncVisitor(placeInstantly: false);

        _room.IsNight = _counterNight.Visible = Session.Day.IsOver;
        if (_youths is null && YouthWorkshop.IsEvening(Session.Day, Session.Workshop) && !IsLongTableDay)
            AddYouthWorkshop();
        RefreshForSale();
    }

    /// <summary>The counter stands out in the room, so the player walks around its corners to get behind it.</summary>
    protected override float FloorAt(float x)
    {
        // First to the back of the floor, beside the counter. The last bit is on the wall, so there the counter has to hide both feet.
        var beside = Mathf.Clamp(Mathf.Min(x - 236, 508 - x) / 36, 0, 1);
        var hidden = Mathf.Clamp(Mathf.Min(x - 287, 455 - x) / 34, 0, 1);
        var back = Mathf.Lerp(FloorY - 8, BackOfFloorY, beside);
        return Mathf.Lerp(back, BehindCounterY, hidden);
    }

    protected override void BuildInteractions()
    {
        BuildPanels();

        AddInteraction("Go out", DoorX, GoOut);
        AddInteraction("Counter", CounterX, OpenCounter, Facing.Down);
        AddInteraction("Extras", ExtrasX, () => _extrasPanel.Open(Session.Workshop, Session.Day));
        AddInteraction("Shelf", 510f, () => _shelfPanel.Open(Session.Workshop));
        AddInteraction("Computer", ComputerX, () => _orderPanel.Open(Session.Workshop, Session.Day));
        AddInteraction("Bench", BenchX, OpenBench);
        AddInteraction("Storage", StorageDoorX, () => Session.ChangeScene(GameSession.StorageScene, GameSession.FromShop));

        AddCats(CatPlace.Shop, new Vector2(StorageDoorX, 348), CatSpots, counter: _catsOnCounter);

        if (IsLongTableDay)
            AddInteraction("Push the counter aside", TableX, SetTable);
    }

    private void BuildPanels()
    {
        _counterPanel = AddPanel(new CounterPanel { Position = new Vector2(300, 70) });
        _counterPanel.CustomerServed += OnCustomerServed;
        _counterPanel.QuickFixFinished += OnQuickFixFinished;
        _counterPanel.OpenShopPressed += OnOpenShopPressed;
        _counterPanel.PhoneHelpPressed += OpenPhoneHelp;

        _shelfPanel = AddPanel(new ShelfPanel { Position = new Vector2(300, 70) });
        _extrasPanel = AddPanel(new ExtrasPanel { Position = new Vector2(190, 100) });

        _orderPanel = AddPanel(new OrderPanel());
        _orderPanel.OrderPlaced += message => Session.Message = message;
        _orderPanel.ShopRedecorated += () => _room.Show(Session.Workshop.Look);

        _phoneHelp = AddPanel(new PhoneHelpPanel());
        _phoneHelp.Closed += ClosePhoneHelp;
    }

    // --- The youth workshop ---

    // A folding table where the queue used to be, with something broken for everybody.
    private void AddYouthWorkshop()
    {
        const float left = 44f, top = 284f;
        _youths = new Node2D();
        _customerLayer.AddChild(_youths);

        for (var i = 0; i < YouthWorkshop.Members.Count; i++)
            _youths.AddChild(new CharacterSprite(YouthWorkshop.Members[i], turns: true)
            {
                Position = new Vector2(left + 40 + i * 72, QueueY - 8),
                LooksAround = true
            });

        var table = new PixelCanvas();
        _youths.AddChild(table);
        table.Wood(left + 14, top + 10, 8, 38, "#68402b").Wood(left + 200, top + 10, 8, 38, "#68402b").Wood(left, top, 222, 14, "#a66e43");
        table.Phone(left + 24, top - 6, 24, 8, "#373636", "#6296c4").Box(left + 62, top - 8, 26, 8, "#2e6b3a").Rect(left + 68, top - 6, 6, 2, "#e6bd5a")
            .Box(left + 104, top - 20, 34, 20, "#b8b2b2").Rect(left + 110, top - 22, 22, 4, "#373636")
            .Phone(left + 154, top - 6, 24, 8, "#797979", "#305e8a").Box(left + 190, top - 14, 12, 14, "#e8dcc8");

        AddInteraction("The youth workshop", left + 110, JoinYouthWorkshop, Facing.Down);
    }

    private void JoinYouthWorkshop()
    {
        if (!YouthWorkshop.IsWaiting(Session.Day, Session.Workshop))
        {
            Session.Say("\"We're fine!\" says Elliot, and holds up something that is not fine at all.");
            return;
        }

        if (Session.Dialogues.FindUnlocked(YouthWorkshop.HostName, DialogueMoment.Youth, Session.SeenDialogues, Session.Workshop.YouthEvenings) is { } dialogue)
            Open(dialogue, FinishYouthEvening);
        else
            FinishYouthEvening();
    }

    private static void FinishYouthEvening()
    {
        YouthWorkshop.FinishEvening(Session.Day, Session.Workshop);
        Session.Sounds.Play("right");
        Session.Announce("Two hours, three phones and one new scratch in the table. Nobody earned anything. It was a good evening.");
    }

    private static bool IsLongTableDay =>
        LongTable.IsPlannedFor(Session.Workshop, Session.DayNumber, Session.SeenDialogues);

    private static void SetTable()
    {
        if (Session.Day.IsOver)
            Session.ChangeScene(GameSession.LongTableScene, "");
        else
            Session.Say("Tonight, after closing. There are customers to take care of first.");
    }

    // A customer with something new to say talks first. The counter opens when they are done.
    private void OpenCounter()
    {
        var day = Session.Day;

        if (day.IsOver)
        {
            Session.Say("The shop is closed, and everybody has gone home.");
            return;
        }

        DialogueMoment? moment = day.CanHandBackPickup ? DialogueMoment.PickupReady
            : day.NextCustomer is { HasNewJob: true } ? DialogueMoment.NewJob
            : day.NextCustomer?.Errand is not null ? DialogueMoment.Errand
            : null;

        Dialogue? dialogue = null;
        if (day.NextCustomer?.Job.StoryId is { } story && moment is not null)
        {
            dialogue = Session.Dialogues.FindById(moment == DialogueMoment.PickupReady ? StoryVisit.PickupIdOf(story) : story, Session.SeenDialogues);
            Session.LastTalkedTo = day.NextCustomer;
        }
        else if (moment is { } now && day.NextCustomer is { } customer && customer != Session.LastTalkedTo)
        {
            var name = customer.Job.CustomerName;
            dialogue = Session.Dialogues.FindForCustomer(
                name, now, Session.SeenDialogues, Session.Workshop.Relationships.GetFriendship(name));
            Session.LastTalkedTo = customer;
        }

        if (dialogue is null)
            _counterPanel.Open(Session.Day);
        else
            Open(dialogue, () => _counterPanel.Open(Session.Day));
    }

    // --- Somebody who only wanted to say something ---

    private void SyncVisitor(bool placeInstantly)
    {
        var visit = ShopMoments.Find(Session.Dialogues, Session.Day, Session.SeenDialogues);
        if (visit is not null && _visitor is null)
        {
            _visitor = SpawnCustomer(visit.Customer!, null, placeInstantly ? VisitorSpot : CustomerNpc.Door);
            _visitor.HidePatience();
            _visitor.MoveTo(VisitorSpot, Facing.Up);
            AddInteraction(visit.Customer!, VisitorX, () => TalkToVisitor(visit), Facing.Down);
            if (!placeInstantly)
                Session.Sounds.Play("shop_door");
        }
        else if (visit is null && _visitor is not null && !IsTalking)
        {
            SendVisitorHome(happy: false);
        }
    }

    private void TalkToVisitor(Dialogue visit) => Open(visit, () =>
    {
        Session.Day.HasHadVisitor = true;
        SendVisitorHome(happy: true);
    });

    private void SendVisitorHome(bool happy)
    {
        if (_visitor is null)
            return;

        RemoveInteraction(_visitor.CustomerName);
        _visitor.Leave(happy);
        _visitor = null;
    }

    private void GoOut()
    {
        if (!TownHours.CanGoOut(Session.Day))
            return;

        Session.Message = "";
        Session.ChangeScene(GameSession.TownScene, GameSession.FromShop);
    }

    private void OnOpenShopPressed()
    {
        Session.OpenShop();

        // So the player sees the first customer walk in.
        ClosePanels();
    }

    private void OpenBench()
    {
        if (Session.Day.BenchJobs.Count == 0 && !BenchView.CanSolderOldBoards)
        {
            Session.Say("No devices to work on. Take a job at the counter first.");
            return;
        }

        Session.ChangeScene(GameSession.BenchScene, GameSession.FromShop);
    }

    protected override void ClosePanels()
    {
        if (_phoneHelp.Visible)
            ClosePhoneHelp();
        else
            base.ClosePanels();
    }

    // --- Building the scene ---

    protected override void BuildRoom()
    {
        _room = CreateRoom();
        AddChild(_room);
        AddChild(_windowSill = new Node2D());
        AddChild(new ExtrasShelf());

        if (LongTable.IsDone(Session.SeenDialogues))
            AddPhotograph();
    }

    // First the counter, and then the customers in front of it.
    protected override void BuildInFrontOfPlayer()
    {
        var stage = Session.Workshop.Upgrades.ShopStage;
        ArtStyle.AddPicture(this, $"rooms/counter_{stage}", CounterPlace);
        _counterNight = new Node2D { Visible = false };
        AddChild(_counterNight);
        ArtStyle.AddPicture(_counterNight, $"rooms/counter_{stage}_evening", CounterPlace);

        _displayCase = new Node2D();
        AddChild(_displayCase);

        AddChild(_catsOnCounter);
        _customerLayer = new Node2D();
        AddChild(_customerLayer);
    }

    /// <summary>The room without the counter.</summary>
    public static ShopPicture CreateRoom() => new(Session.Workshop.Upgrades.ShopStage, Session.Workshop.Look);

    /// <summary>Where the counter stands in the room.</summary>
    public static readonly Rect2 CounterPlace = new(248, 172, 248, 156);

    // Somebody took a picture that evening. There is one head for everybody who came.
    private void AddPhotograph()
    {
        var guests = LongTable.WhoCame(Session.SeenDialogues);
        var photo = new PixelCanvas { Position = new Vector2(-414, -210), Modulate = new Color("#d8c0c4") }; // above the front door
        AddChild(photo);
        photo.Wood(424, 268, 84, 50, "#bb8350").Rect(432, 276, 68, 34, "#e0a458").Rect(432, 276, 68, 12, "#c07a4a");
        for (var i = 0; i < guests.Count; i++)
        {
            var hair = new[] { "#b0653a", "#373636", "#a0432f", "#4a3a2a", "#e6bd5a" }[i % 5];
            photo.Rect(434 + i * 7, 290 - i % 2 * 2, 6, 4, hair).Rect(434 + i * 7, 294 - i % 2 * 2, 6, 6, "#e8b890");
        }
        photo.Rect(432, 300, 68, 4, "#7a4e30");
    }

    // Phones and tablets stand on the window sill, and the rest in the glass front of the counter.
    private void RefreshForSale()
    {
        var onDisplay = Session.Workshop.OnDisplay.Select(p => p.Device.Model).ToList();
        var shown = string.Join(",", onDisplay.Select(m => m.Id));
        if (shown == _shownDevices)
            return;

        _shownDevices = shown;
        UiFactory.Clear(_windowSill);
        UiFactory.Clear(_displayCase);
        DeviceIcons.FillWindow(_windowSill, onDisplay.Where(m => m.StandsInWindow), 194, (140, 178), (192, 258));

        // With nothing for sale the light in it is off.
        var models = onDisplay.Where(m => !m.StandsInWindow).ToList();
        if (models.Count == 0)
        {
            var dark = new PixelCanvas();
            _displayCase.AddChild(dark);
            dark.Rect(CaseGlass.Position.X, CaseGlass.Position.Y, CaseGlass.Size.X, CaseGlass.Size.Y, new Color("#241a30", 0.78f));
        }

        // A console takes twice as much space as a watch, so the air between them is what they share.
        var air = Mathf.Min(16, (CaseGlass.Size.X - models.Sum(DeviceIcons.WidthOf)) / (models.Count + 1));
        var left = CaseGlass.GetCenter().X - (models.Sum(DeviceIcons.WidthOf) + air * (models.Count - 1)) / 2;
        foreach (var model in models)
        {
            var place = new Rect2(left, CaseGlass.Position.Y, DeviceIcons.WidthOf(model), CaseGlass.Size.Y - 4);
            left += place.Size.X + air;
            var canvas = new PixelCanvas();
            _displayCase.AddChild(canvas);
            if (model.IsWatch)
                canvas.Box(place.GetCenter().X - 14, place.End.Y - 12, 28, 12, "#e8dcc8"); // a small cushion
            DeviceIcons.AddTo(canvas, model, place);

            var tag = new PixelCanvas();
            _displayCase.AddChild(tag);
            tag.Rect(place.GetCenter().X - 7, CaseGlass.End.Y - 6, 14, 6, "#fff6e0").Rect(place.GetCenter().X - 5, CaseGlass.End.Y - 4, 10, 2, "#b0503c");
        }

        // The light in the glass, on top of everything.
        var glass = new PixelCanvas { Modulate = new Color(1, 1, 1, 0.35f) };
        _displayCase.AddChild(glass);
        foreach (var x in new[] { 20, 26, 118 })
            for (var y = 0; y < 34; y += 2)
                glass.Rect(CaseGlass.Position.X + x + 34 - y, CaseGlass.Position.Y + 6 + y, 2, 2, "#ffffff");
    }

    /// <summary>The glass in the front of the counter, in the room.</summary>
    private static readonly Rect2 CaseGlass = new(278, 260, 184, 48);

    // --- Customers ---

    private void SyncCustomers(bool placeInstantly)
    {
        var day = Session.Day;

        var gaveUp = _waiting.Keys.Where(c => !day.Queue.Contains(c)).ToList();
        foreach (var customer in gaveUp)
        {
            _waiting[customer].Leave(happy: false);
            _waiting.Remove(customer);
        }

        if (placeInstantly && day.QuickFixJob is { } job && _counterNpc is null)
        {
            _counterNpc = SpawnCustomer(job.CustomerName, CustomerWishes.Of(job), AtCounter);
            _counterNpc.MoveTo(AtCounter, Facing.Up);
            _counterNpc.HidePatience();
        }

        // A long queue stands closer together, so that nobody has to wait outside the picture.
        var behindFirst = day.Queue.Count - (day.QuickFixJob is null ? 2 : 1);
        var spacing = Mathf.Min(QueueSpacing, (FirstInQueue.X - LastInQueueX) / Mathf.Max(1, behindFirst));

        for (var i = 0; i < day.Queue.Count; i++)
        {
            var customer = day.Queue[i];
            var isFirst = i == 0 && day.QuickFixJob is null;
            var place = isFirst ? AtCounter : FirstInQueue + new Vector2((day.QuickFixJob is null ? 1 - i : -i) * spacing, 0);

            if (!_waiting.TryGetValue(customer, out var npc))
            {
                npc = SpawnCustomer(customer.Job.CustomerName, CustomerWishes.Of(customer), placeInstantly ? place : CustomerNpc.Door);
                _waiting[customer] = npc;

                if (!placeInstantly)
                    Session.Sounds.Play("shop_door");
            }

            npc.MoveTo(place, isFirst ? Facing.Up : Facing.Down);
            npc.ShowName(isFirst || spacing == QueueSpacing);
            npc.SetPatience(customer.PatienceLeft(day.CurrentTime) / (float)customer.Patience);
        }
    }

    private CustomerNpc SpawnCustomer(string name, CustomerWish? wish, Vector2 place)
    {
        var npc = new CustomerNpc
        {
            CustomerName = name,
            Wish = wish,
            Position = place
        };
        _customerLayer.AddChild(npc);
        return npc;
    }

    private void OnCustomerServed(WaitingCustomer customer, bool happy, string message)
    {
        Session.Announce(message);

        if (!_waiting.Remove(customer, out var npc))
            return;

        if (Session.Day.QuickFixJob == customer.Job)
        {
            _counterNpc = npc;
            npc.MoveTo(AtCounter, Facing.Up);
            npc.HidePatience();
        }
        else
        {
            npc.Leave(happy);
        }
    }

    private void OpenPhoneHelp()
    {
        _counterPanel.Visible = false;
        _phoneHelp.Open(Session.Day);
    }

    // Back to the counter, where the customer pays or waits.
    private void ClosePhoneHelp()
    {
        _phoneHelp.Visible = false;
        _counterPanel.Open(Session.Day);
    }

    private void OnQuickFixFinished(bool happy, string message)
    {
        Session.Announce(message);
        _counterNpc?.Leave(happy);
        _counterNpc = null;
    }

    private static string BuildHint()
    {
        var day = Session.Day;
        var boxes = Session.Workshop.Storage.Count;
        var foundPhone = Session.Workshop.OwnPhones.FirstOrDefault(Session.Workshop.CanGiveBack);
        var order = Session.Workshop.ActiveOrder;
        var readyPhone = Session.Workshop.OwnPhones.FirstOrDefault(Session.Workshop.CanPutInWindow);
        var ready = Session.Workshop.TownJobs.FirstOrDefault(j => j.IsReady && j.WhereIs(day.DayNumber).IsAnybodyThere(day));
        var unfinished = Session.Workshop.RepairShelf.Count(d => !d.Job.Device.IsWorking);

        return day.QuickFixJob is { } quickFix
            ? quickFix.IsDone
                ? "All done! Hand it back at the counter."
                : quickFix.AppHelp is not null ? $"{quickFix.CustomerName} is waiting for help with the {quickFix.Device.Model.Name}. Go to the counter."
                : $"{quickFix.CustomerName} is waiting. Fix it at the bench."
            : day.NextCustomer is { IsPickup: true } ? "Someone is here to pick up. Go to the counter."
            : day.NextCustomer?.Errand is { } errand ? $"{errand.Person} is here for the {errand.Model.Name} you found."
            : day.NextCustomer is { IsBuying: true } ? "Someone wants to buy a phone. Go to the counter."
            : day.IsHaggling ? $"{day.NextCustomer!.Job.CustomerName} has been to FixItFast, and wants to talk about the price."
            : day.NextCustomer is { HasBooked: true } booked ? $"{booked.Job.CustomerName} is here for the booked time. Go to the counter."
            : day.NextCustomer is not null ? Keys.Fill("A customer is waiting. Go to the counter and press {interact}.")
            : day.IsClosed && IsLongTableDay ? "People are gathering outside. Push the counter aside and let them in."
            : day.IsDayOff && !day.IsClosed ? "Your day off! Work in peace at the bench, or go out. Rest in bed until the evening."
            : YouthWorkshop.IsWaiting(day, Session.Workshop) ? $"{YouthWorkshop.HostName} and the others are here with their tools. Go and say hello."
            : !day.HasOpened && FleaMarket.IsOpen(day) ? MorningNews.FleaMarketNews
            : TownHours.CanGoOut(day) && ready is not null ? $"{ready.Person} is waiting for the {ready.Model.Name}. {ready.WhereIs(day.DayNumber).Describe()}."
            : TownHours.CanGoOut(day) && BoardNews.HasUnread(day, Session.Workshop, Session.SeenDialogues) ? "There is a new note on the notice board outside."
            : unfinished > 0 ? $"{unfinished} device(s) on the repair shelf. Work on them at the bench."
            : foundPhone is not null ? $"Somebody left something on the {foundPhone.Device.Model.Name}. Look at it at the shelf."
            : order is { IsDone: true } ? "The big order is ready. Hand it over at the notice board in town."
            : order is not null ? $"The order for {order.Order.Sender}: {order.DoneCount} of {order.Jobs.Count} done, back {Calendar.Describe(order.DueDay, day.DayNumber)}."
            : readyPhone is not null ? $"Your {readyPhone.Device.Model.Name} works! Put it up for sale at the shelf."
            : boxes > 0 ? $"{boxes} box(es) waiting in the storage room."
            : day.IsClosed ? "The shop is closed. Go out through the front door, or home through the storage room."
            : !day.HasOpened ? Keys.Fill("Press {interact} at the counter to open the shop, or take a walk through the front door.")
            : "Waiting for customers...";
    }
}
