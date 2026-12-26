using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

public partial class ShopView : Node2D
{
    private const float FloorY = 328f;
    private const float BackOfFloorY = 297f;
    private const float BehindCounterY = 274f;
    private const float QueueSpacing = 54f;
    private const float PlayerMinX = 344f;
    private const float PlayerMaxX = 744f;
    private const float CounterX = 374f;
    private const float ExtrasX = 442f;
    private const float StorageDoorX = 734f;
    private const float ComputerX = 584f;
    private const float BenchX = 660f;
    private const float DoorX = 52f;
    private const float TableX = 300f;

    private static readonly Vector2 FirstInQueue = new(226, FloorY);
    private const float LastInQueueX = 30f;
    private static readonly Vector2 AtCounter = new(298, 336);

    /// <summary>Right of the counter, where the player can get to them without coming out from behind it.</summary>
    private static readonly Vector2 VisitorSpot = new(500, 346);
    private const float VisitorX = 562f;

    private readonly Dictionary<WaitingCustomer, CustomerNpc> _waiting = new();

    private Node2D _customerLayer = null!;
    private RoomPicture _room = null!;
    private Node2D _counterNight = null!;
    private Node2D _windowPhones = null!;
    private string? _shownPhones;
    private CustomerNpc? _counterNpc;
    private CustomerNpc? _visitor;
    private Node2D? _youths;
    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private Interaction[] _interactions = null!;

    private CounterPanel _counterPanel = null!;
    private PhoneHelpPanel _phoneHelp = null!;
    private ShelfPanel _shelfPanel = null!;
    private ExtrasPanel _extrasPanel = null!;
    private OrderPanel _orderPanel = null!;
    private DialogueBox _dialogueBox = null!;


    private static GameSession Session => GameSession.Instance;

    private bool IsStationPanelOpen =>
        _counterPanel.Visible || _phoneHelp.Visible || _shelfPanel.Visible || _extrasPanel.Visible || _orderPanel.Visible;

    public override void _Ready()
    {
        RoomView.ZoomIn(this);
        BuildRoom();
        BuildHud();
        BuildInteractions();

        var startX = Session.ArrivalPoint switch
        {
            GameSession.FromStorage => StorageDoorX,
            GameSession.FromBench => BenchX,
            GameSession.FromTown => DoorX,
            _ => CounterX
        };
        _player.Position = new Vector2(startX, FloorAt(startX));

        SyncCustomers(placeInstantly: true);
        SyncVisitor(placeInstantly: true);
        _hud.Refresh(BuildHint());
    }

    public override void _Process(double delta)
    {
        MovePlayer(delta);
        SyncCustomers(placeInstantly: false);
        SyncVisitor(placeInstantly: false);
        _hud.Refresh(BuildHint());

        _room.IsNight = _counterNight.Visible = Session.Day.IsOver;
        if (_youths is null && YouthWorkshop.IsEvening(Session.Day, Session.Workshop) && !IsLongTableDay)
            AddYouthWorkshop();
        RefreshWindowPhones();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Session.IsTransitioning)
            return;

        if (_phoneHelp.Visible && (@event.IsActionPressed("interact") || @event.IsActionPressed("cancel")))
        {
            ClosePhoneHelp();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("interact"))
        {
            if (IsStationPanelOpen)
                CloseStationPanels();
            else
                Interaction.Nearest(_interactions, _player.Position.X)?.Run();

            GetViewport().SetInputAsHandled();
        }
        else if (IsStationPanelOpen && @event.IsActionPressed("cancel"))
        {
            CloseStationPanels();
            GetViewport().SetInputAsHandled();
        }
    }

    // --- Movement and interaction ---

    private void MovePlayer(double delta)
    {
        if (IsStationPanelOpen || _dialogueBox.Visible)
        {
            _player.StandStill();
            _player.SetPrompt("");
            return;
        }

        var direction = Input.GetAxis("move_left", "move_right");

        // While the shop is open the player stays behind the counter.
        var minX = TownHours.CanGoOut(Session.Day) ? DoorX : PlayerMinX;
        _player.Walk(direction, (float)delta, minX, PlayerMaxX);
        _player.Position = new Vector2(_player.Position.X, FloorAt(_player.Position.X));

        var nearest = Interaction.Nearest(_interactions, _player.Position.X);
        _player.SetPrompt(nearest is null ? "" : $"[E] {nearest.Name}");
        _player.Rest = nearest?.Looks ?? Facing.Down;
    }

    /// <summary>The counter stands out in the room, so the player walks around its corners to get behind it.</summary>
    private static float FloorAt(float x)
    {
        // First to the back of the floor, beside the counter. The last bit is on the wall, so there the counter has to hide both feet.
        var beside = Mathf.Clamp(Mathf.Min(x - 236, 508 - x) / 36, 0, 1);
        var hidden = Mathf.Clamp(Mathf.Min(x - 287, 455 - x) / 34, 0, 1);
        var back = Mathf.Lerp(FloorY - 8, BackOfFloorY, beside);
        return Mathf.Lerp(back, BehindCounterY, hidden);
    }

    private void BuildInteractions()
    {
        _interactions = new[]
        {
            new Interaction("Go out", DoorX, GoOut),
            new Interaction("Counter", CounterX, OpenCounter, Facing.Down),
            new Interaction("Extras", ExtrasX, () => _extrasPanel.Open(Session.Workshop, Session.Day)),
            new Interaction("Shelf", 510f, () => _shelfPanel.Open(Session.Workshop)),
            new Interaction("Computer", ComputerX, () => _orderPanel.Open(Session.Workshop, Session.Day)),
            new Interaction("Bench", BenchX, OpenBench),
            new Interaction("Storage", StorageDoorX, () => Session.ChangeScene(GameSession.StorageScene, GameSession.FromShop))
        };

        if (IsLongTableDay)
            _interactions = [.. _interactions, new Interaction("Push the counter aside", TableX, SetTable)];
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
                Position = new Vector2(left + 40 + i * 72, FloorY - 8),
                LooksAround = true
            });

        var table = new PixelCanvas();
        _youths.AddChild(table);
        table.Wood(left + 14, top + 10, 8, 38, "#68402b").Wood(left + 200, top + 10, 8, 38, "#68402b").Wood(left, top, 222, 14, "#a66e43");
        table.Phone(left + 24, top - 6, 24, 8, "#373636", "#6296c4").Box(left + 62, top - 8, 26, 8, "#2e6b3a").Rect(left + 68, top - 6, 6, 2, "#e6bd5a")
            .Box(left + 104, top - 20, 34, 20, "#b8b2b2").Rect(left + 110, top - 22, 22, 4, "#373636")
            .Phone(left + 154, top - 6, 24, 8, "#797979", "#305e8a").Box(left + 190, top - 14, 12, 14, "#e8dcc8");

        _interactions = [.. _interactions, new Interaction("The youth workshop", left + 110, JoinYouthWorkshop, Facing.Down)];
    }

    private void JoinYouthWorkshop()
    {
        if (!YouthWorkshop.IsWaiting(Session.Day, Session.Workshop))
        {
            Session.Say("\"We're fine!\" says Axel, and holds up something that is not fine at all.");
            return;
        }

        if (Session.Dialogues.FindUnlocked(YouthWorkshop.HostName, DialogueMoment.Youth, Session.SeenDialogues, Session.Workshop.YouthEvenings) is { } dialogue)
            _dialogueBox.Open(dialogue, FinishYouthEvening);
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
            _dialogueBox.Open(dialogue, () => _counterPanel.Open(Session.Day));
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
            _interactions = [.. _interactions, new Interaction(visit.Customer!, VisitorX, () => TalkToVisitor(visit), Facing.Down)];
            if (!placeInstantly)
                Session.Sounds.Play("shop_door");
        }
        else if (visit is null && _visitor is not null && !_dialogueBox.Visible)
        {
            SendVisitorHome(happy: false);
        }
    }

    private void TalkToVisitor(Dialogue visit) => _dialogueBox.Open(visit, () =>
    {
        Session.Day.HasHadVisitor = true;
        SendVisitorHome(happy: true);
    });

    private void SendVisitorHome(bool happy)
    {
        _visitor?.Leave(happy);
        _visitor = null;
        _interactions = _interactions.Where(i => i.X != VisitorX).ToArray();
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

        // Close the panel, so the player sees the first customer walk in.
        CloseStationPanels();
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

    private void CloseStationPanels()
    {
        _counterPanel.Visible = false;
        _phoneHelp.Visible = false;
        _shelfPanel.Visible = false;
        _extrasPanel.Visible = false;
        _orderPanel.Visible = false;
    }

    // --- Building the scene ---

    private void BuildRoom()
    {
        var stage = Session.Workshop.Upgrades.ShopStage;
        _room = CreateRoom(stage);
        AddChild(_room);
        _windowPhones = new Node2D();
        AddChild(_windowPhones);
        AddChild(new ExtrasShelf());

        if (LongTable.IsDone(Session.SeenDialogues))
            AddPhotograph();

        // From the back to the front: the player, the counter, and the customers.
        _player = new PlayerCharacter { WalkSpeed = RoomView.IndoorSpeed };
        AddChild(_player);

        var counter = new Rect2(248, 172, 248, 156);
        ArtStyle.AddPicture(this, $"rooms/counter_{stage}", counter);
        _counterNight = new Node2D { Visible = false };
        AddChild(_counterNight);
        ArtStyle.AddPicture(_counterNight, $"rooms/counter_{stage}_evening", counter);

        _customerLayer = new Node2D();
        AddChild(_customerLayer);
        AddChild(new RoomMood());
    }

    /// <summary>The room without the counter.</summary>
    public static RoomPicture CreateRoom(int stage) => new($"shop_{stage}", "shop", glassLeft: 53);

    // Somebody took a picture that evening. There is one head for everybody who came.
    private void AddPhotograph()
    {
        var guests = LongTable.Guests(Session.SeenDialogues);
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

    // The phones for sale stand on the window sill.
    private void RefreshWindowPhones()
    {
        var phones = Session.Workshop.OwnPhones.Where(p => p.IsInWindow).ToList();
        var shown = string.Join(",", phones.Select(p => p.Device.Model.Id));
        if (shown == _shownPhones)
            return;

        _shownPhones = shown;
        foreach (var child in _windowPhones.GetChildren())
            child.QueueFree();

        var canvas = new PixelCanvas();
        _windowPhones.AddChild(canvas);
        for (var i = 0; i < Mathf.Min(3, phones.Count); i++)
        {
            // Two of them to the right of the bar in the middle.
            var x = new[] { 140, 184, 214 }[i];
            DeviceIcons.AddTo(canvas, phones[i].Device.Model, new Rect2(x, 124, 24, 42));
            canvas.Box(x + 8, 156, 18, 12, "#e8dcc8").Rect(x + 12, 160, 10, 2, "#a00a0a");
        }

        // The next two stand in the display case, the rest are at the market stall.
        var hasDisplayCase = Session.Workshop.Upgrades.ShopStage >= 2;
        for (var i = 3; hasDisplayCase && i < Mathf.Min(5, phones.Count); i++)
            DeviceIcons.AddTo(canvas, phones[i].Device.Model, new Rect2(292 + (i - 3) * 38, 130, 20, 38));
    }

    private void BuildHud()
    {
        _hud = new GameHud();
        AddChild(_hud);

        _counterPanel = new CounterPanel { Position = new Vector2(300, 70) };
        _counterPanel.CustomerServed += OnCustomerServed;
        _counterPanel.QuickFixFinished += OnQuickFixFinished;
        _counterPanel.OpenShopPressed += OnOpenShopPressed;
        _counterPanel.PhoneHelpPressed += OpenPhoneHelp;
        _hud.AddChild(_counterPanel);

        _shelfPanel = new ShelfPanel { Position = new Vector2(300, 70) };
        _hud.AddChild(_shelfPanel);

        _extrasPanel = new ExtrasPanel { Position = new Vector2(190, 100) };
        _hud.AddChild(_extrasPanel);

        _orderPanel = new OrderPanel();
        _orderPanel.OrderPlaced += OnOrderPlaced;
        _hud.AddChild(_orderPanel);

        _phoneHelp = new PhoneHelpPanel();
        _phoneHelp.Closed += ClosePhoneHelp;
        _hud.AddChild(_phoneHelp);

        foreach (var panel in new Control[] { _counterPanel, _shelfPanel, _extrasPanel, _orderPanel, _phoneHelp })
            panel.AddToGroup(UiFactory.PanelGroup);

        _dialogueBox = new DialogueBox { AtTop = true };
        _hud.AddChild(_dialogueBox);
    }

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

    private void OnOrderPlaced(string message)
    {
        Session.Message = message;
    }

    private string BuildHint()
    {
        var day = Session.Day;
        var boxes = Session.Workshop.Storage.Count;
        var foundPhone = Session.Workshop.OwnPhones.FirstOrDefault(Session.Workshop.CanGiveBack);
        var order = Session.Workshop.ActiveOrder;
        var readyPhone = Session.Workshop.OwnPhones.FirstOrDefault(Session.Workshop.CanPutInWindow);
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
            : day.NextCustomer is not null ? "A customer is waiting. Go to the counter and press E."
            : day.IsClosed && IsLongTableDay ? "People are gathering outside. Push the counter aside and let them in."
            : day.IsDayOff && !day.IsClosed ? "Your day off! Work in peace at the bench, or go out. Rest in bed until the evening."
            : YouthWorkshop.IsWaiting(day, Session.Workshop) ? $"{YouthWorkshop.HostName} and the others are here with their tools. Go and say hello."
            : unfinished > 0 ? $"{unfinished} device(s) on the repair shelf. Work on them at the bench."
            : foundPhone is not null ? $"Somebody left something on the {foundPhone.Device.Model.Name}. Look at it at the shelf."
            : order is { IsDone: true } ? "The big order is ready. Hand it over at the notice board in town."
            : order is not null ? $"The order for {order.Order.Sender}: {order.DoneCount} of {order.Jobs.Count} done, back {Calendar.Describe(order.DueDay, day.DayNumber)}."
            : readyPhone is not null ? $"Your {readyPhone.Device.Model.Name} works! Put it up for sale at the shelf."
            : boxes > 0 ? $"{boxes} box(es) waiting in the storage room."
            : day.IsClosed ? "The shop is closed. Go out through the front door, or home through the storage room."
            : !day.HasOpened ? "Press E at the counter to open the shop, or take a walk through the front door."
            : "Waiting for customers...";
    }
}
