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
    private const float FloorY = 520f;
    private const float SpawnX = -40f;
    private const float QueueStartX = 420f;
    private const float QueueSpacing = 90f;
    private const float CounterCustomerX = 490f;
    private const float PlayerMinX = 715f;
    private const float PlayerMaxX = 1090f;
    private const float CounterX = 725f;
    private const float StorageDoorX = 1070f;
    private const float BenchX = 960f;
    private const float DoorX = 95f;
    private const float TableX = 610f;

    private readonly Dictionary<WaitingCustomer, CustomerNpc> _waiting = new();

    private Node2D _customerLayer = null!;
    private RoomWindow _window = null!;
    private Node2D _windowPhones = null!;
    private string? _shownPhones;
    private CustomerNpc? _counterNpc;
    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private Interaction[] _interactions = null!;

    private CounterPanel _counterPanel = null!;
    private ShelfPanel _shelfPanel = null!;
    private OrderPanel _orderPanel = null!;
    private DialogueBox _dialogueBox = null!;

    private PanelContainer _summaryPanel = null!;
    private Label _summaryLabel = null!;
    private UpgradePanel _upgradePanel = null!;
    private Button _payRentButton = null!;
    private Label _servicesLabel = null!;

    private static GameSession Session => GameSession.Instance;

    private bool IsStationPanelOpen =>
        _counterPanel.Visible || _shelfPanel.Visible || _orderPanel.Visible;

    public override void _Ready()
    {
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
        _player.Position = new Vector2(startX, FloorY);

        // Coming back from an evening in town, the player has already read the summary. A day off has nothing to sum up.
        if (Session.Day.IsDayOff || Session.Day.IsOver && Session.ArrivalPoint == GameSession.FromTown)
            Session.SummarySeenOnDay = Session.DayNumber;

        SyncCustomers(placeInstantly: true);
        _hud.Refresh(BuildHint());
    }

    public override void _Process(double delta)
    {
        if (_summaryPanel.Visible)
            return;

        MovePlayer(delta);
        SyncCustomers(placeInstantly: false);
        _hud.Refresh(BuildHint());

        _window.IsNight = Session.Day.IsOver;
        RefreshWindowPhones();

        if (Session.Day.IsOver && Session.SummarySeenOnDay != Session.DayNumber)
        {
            // What happened at the counter is in the summary now.
            Session.Message = "";
            ShowSummary();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Session.IsTransitioning)
            return;

        if (_summaryPanel.Visible)
        {
            if (!@event.IsActionPressed("cancel"))
                return;

            CloseSummary();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event.IsActionPressed("interact"))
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

        var nearest = Interaction.Nearest(_interactions, _player.Position.X);
        _player.SetPrompt(nearest is null ? "" : $"[E] {nearest.Name}");
    }

    private void BuildInteractions()
    {
        _interactions = new[]
        {
            new Interaction("Go out", DoorX, GoOut),
            new Interaction("Counter", CounterX, OpenCounter),
            new Interaction("Shelf", 790f, () => _shelfPanel.Open(Session.Workshop)),
            new Interaction("Computer", 870f, () => _orderPanel.Open(Session.Workshop, Session.Day)),
            new Interaction("Bench", BenchX, OpenBench),
            new Interaction("Storage", StorageDoorX, () => Session.ChangeScene(GameSession.StorageScene, GameSession.FromShop))
        };

        if (IsLongTableDay)
            _interactions = [.. _interactions, new Interaction("Push the counter aside", TableX, SetTable)];
    }

    private static bool IsLongTableDay =>
        LongTable.IsPlannedFor(Session.Workshop, Session.DayNumber, Session.SeenDialogues);

    private static void SetTable()
    {
        if (Session.Day.IsOver)
            Session.ChangeScene(GameSession.LongTableScene, "");
        else
            Session.Message = "Tonight, after closing. There are customers to take care of first.";
    }

    // A customer with something new to say talks first. The counter opens when they are done.
    private void OpenCounter()
    {
        var day = Session.Day;

        // After closing, the counter shows the day's summary again.
        if (day.IsOver)
        {
            ShowSummary();
            return;
        }

        DialogueMoment? moment = day.CanHandBackPickup ? DialogueMoment.PickupReady
            : day.NextCustomer is { HasNewJob: true } ? DialogueMoment.NewJob
            : day.NextCustomer?.Errand is not null ? DialogueMoment.Errand
            : null;

        Dialogue? dialogue = null;
        if (moment is { } now && day.NextCustomer is { } customer && customer != Session.LastTalkedTo)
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
        if (Session.Day.BenchJobs.Count == 0)
        {
            Session.Message = "No devices to work on. Take a job at the counter first.";
            return;
        }

        Session.ChangeScene(GameSession.BenchScene, GameSession.FromShop);
    }

    private void CloseStationPanels()
    {
        _counterPanel.Visible = false;
        _shelfPanel.Visible = false;
        _orderPanel.Visible = false;
    }

    // --- Building the scene ---

    private void BuildRoom()
    {
        var stage = Session.Workshop.Upgrades.ShopStage;
        var hasPicture = AddRoom(this, stage);
        _window = new RoomWindow(new Vector2(200, 180), new Vector2(180, 128));
        AddChild(_window);
        _windowPhones = new Node2D();
        AddChild(_windowPhones);

        if (!hasPicture || !ArtStyle.TryAddPicture(this, $"rooms/counter_{stage}", new Vector2(498, 396)))
            DrawFront();

        if (LongTable.IsDone(Session.SeenDialogues))
            AddPhotograph();

        _customerLayer = new Node2D();
        AddChild(_customerLayer);

        _player = new PlayerCharacter();
        AddChild(_player);
        AddChild(new RoomMood());
    }

    /// <summary>The room without the window and the counter.</summary>
    /// <returns>True if there was a picture of it.</returns>
    public static bool AddRoom(Node parent, int stage)
    {
        if (ArtStyle.TryAddPicture(parent, $"rooms/shop_{stage}", new Vector2(0, 80)))
            return true;

        DrawRoom(parent, stage);
        return false;
    }

    private static void DrawRoom(Node parent, int stage)
    {
        var room = new PixelCanvas();
        parent.AddChild(room);

        // Every step of the renovation changes the walls and the floor.
        var (plaster, panels, floor) = stage switch
        {
            0 => ("#c19a6b", "#875535", "#a66e43"),
            1 => ("#d9c39a", "#a66e43", "#bb8350"),
            2 => ("#a9b89c", "#a66e43", "#bb8350"),
            _ => ("#8fb0bd", "#68402b", "#c08a58")
        };
        room.Wall(0, 80, 1152, 440, plaster, panels);
        if (stage == 0)
            room.BarePatch(6, 128, 96, 76).BarePatch(1060, 150, 88, 70);
        else
            room.Clock(56, 160, 30);
        room.Floor(0, 520, 1152, 40, floor);

        // The grand shop has a runner from the door to the counter.
        if (stage >= 3)
            room.Rect(140, 520, 372, 8, "#a00a0a").Rect(140, 520, 372, 2, "#c94a3a").Rect(140, 526, 372, 2, "#e6bd5a");
        room.Door(DoorX - 38, 336, 76, 184, "#3b6e9e");
        room.Inset(DoorX - 26, 350, 52, 66, "#a9c6cf").Rect(DoorX - 18, 358, 4, 40, "#d2e4e8").Rect(DoorX - 10, 358, 2, 24, "#d2e4e8");

        room.Picture(424, 196, 84, 62);

        // The price board.
        room.Wood(548, 168, 124, 84, "#a66e43").Inset(558, 178, 104, 64, "#2f4a3d");
        foreach (var (y, width) in new[] { (190, 44), (204, 56), (218, 36) })
            room.Rect(568, y, width, 2, "#dfe8d8").Rect(636, y, 16, 2, "#f0c878");

        // Phone cases on hooks.
        room.Wood(740, 128, 160, 128, "#bb8350");
        for (var i = 0; i < 8; i++)
        {
            var color = new[] { "#373636", "#3b6e9e", "#a00a0a", "#a67c09", "#196f0d", "#b8b2b2", "#6d4a72", "#305e8a" }[i];
            room.Rect(765 + i % 4 * 34, 138 + i / 4 * 58, 4, 6, "#797979");
            room.Phone(757 + i % 4 * 34, 142 + i / 4 * 58, 22, 42, color, "#242424");
        }

        room.Plant(168, 520);

        // A doormat, and an umbrella from you know who.
        room.Rect(DoorX - 44, 518, 88, 6, "#5a3f28").Rect(DoorX - 44, 518, 88, 2, "#875535");
        room.Rect(30, 448, 4, 60, "#373636").Box(24, 452, 14, 48, "#373636").Rect(28, 444, 10, 4, "#9c9fa0").Box(18, 488, 26, 32, "#875535");
        if (stage >= 2)
            room.Wood(398, 474, 104, 46, "#a66e43").Box(402, 408, 96, 68, "#a9c6cf").Rect(410, 416, 4, 40, "#d2e4e8").Rect(406, 468, 88, 4, "#875535");
        else
            room.Plant(400, 520);

        // The repair shelf, with devices on it.
        room.Carton(758, 268, 36, 30).Carton(796, 276, 28, 22);
        room.Wood(750, 294, 80, 226, "#a66e43");
        for (var y = 306; y <= 474; y += 42)
        {
            room.Inset(758, y, 64, 34, "#4a3025");
            room.Phone(764, y + 6, 14, 26, "#373636", "#305e8a").Phone(782, y + 10, 14, 22, "#797979", "#181818");
            room.Box(800, y + 14, 18, 18, y % 84 == 54 ? "#bb8350" : "#3b6e9e");
        }

        // The computer desk.
        room.Wood(840, 470, 62, 50, "#875535").Inset(848, 480, 46, 14, "#875535").Inset(848, 500, 46, 14, "#875535");
        room.Wood(832, 460, 78, 12, "#a66e43").Computer(845, 406);

        // The bench, with a blue mat, a lamp and tools on the wall.
        room.Wood(922, 452, 84, 68, "#875535").Inset(932, 466, 28, 44, "#875535").Inset(968, 466, 28, 44, "#875535");
        room.Wood(910, 440, 108, 16, "#a66e43").Box(926, 434, 60, 8, "#3b6e9e").Phone(946, 422, 12, 14, "#373636", "#6296c4");
        room.Rect(1002, 396, 4, 46, "#373636").Rect(984, 394, 20, 4, "#373636").Box(970, 392, 24, 12, "#a00a0a").Rect(974, 404, 16, 2, "#ffe9a8");
        room.Wood(914, 292, 100, 74, "#bb8350");
        foreach (var (x, color) in new[] { (926, "#a00a0a"), (942, "#a67c09"), (958, "#3b6e9e") })
            room.Rect(x + 3, 302, 2, 22, "#9c9fa0").Box(x, 322, 8, 28, color);
        room.Box(976, 304, 26, 38, "#373636").Rect(980, 308, 18, 12, "#8aa884");

        room.Wood(1026, 326, 96, 194, "#a66e43").Rect(1036, 336, 76, 184, "#261a0e");       // storage doorway
        room.Carton(1052, 444, 44, 38).Carton(1042, 480, 66, 40).Rect(1036, 336, 76, 184, new Color(0.1f, 0.06f, 0.03f, 0.35f));
        AddRoomLabel(parent, "Storage", new Vector2(1032, 292));
    }

    // The lamps and the counter, in front of the window.
    private void DrawFront()
    {
        var front = new PixelCanvas();
        AddChild(front);
        front.Lamp(300, 96, 520).Lamp(610, 96, 520).Lamp(965, 96, 520);
        front.Wood(526, 452, 168, 68, "#875535").Inset(540, 466, 64, 44, "#875535").Inset(616, 466, 64, 44, "#875535");
        front.Rect(552, 474, 20, 20, "#e8d27a").Rect(552, 474, 20, 4, "#d2b95c").Rect(632, 478, 20, 18, "#d99aa0");   // sticky notes
        front.Wood(514, 436, 192, 20, "#bb8350");
        front.Box(646, 402, 44, 36, "#b8b2b2").Inset(652, 408, 32, 10, "#1f4a3c").Rect(658, 412, 14, 2, "#7fd0a0");     // cash register
        for (var x = 654; x < 682; x += 8)
            front.Rect(x, 424, 4, 4, "#5d5d5d").Rect(x, 430, 4, 4, "#5d5d5d");
        front.Ellipse(552, 432, 10, 8, new Color("#a67c09")).Rect(546, 428, 6, 2, "#f0d890").Rect(540, 434, 24, 4, "#373636"); // bell
        front.Rect(592, 432, 32, 4, "#e8dcc8").Rect(594, 430, 30, 2, "#ffffff");                                       // papers
    }

    // Somebody took a picture that evening. There is one head for everybody who came.
    private void AddPhotograph()
    {
        var guests = LongTable.Guests(Session.SeenDialogues);
        var photo = new PixelCanvas();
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
            DeviceIcons.AddTo(canvas, phones[i].Device.Model, new Rect2(224 + i * 52, 274, 24, 42));
            canvas.Box(250 + i * 52, 302, 18, 14, "#e8dcc8")
                .Rect(254 + i * 52, 308, 10, 2, "#a00a0a");
        }

        // The next two stand in the display case, the rest are at the market stall.
        var hasDisplayCase = Session.Workshop.Upgrades.ShopStage >= 2;
        for (var i = 3; hasDisplayCase && i < Mathf.Min(5, phones.Count); i++)
            DeviceIcons.AddTo(canvas, phones[i].Device.Model, new Rect2(420 + (i - 3) * 38, 430, 20, 38));
    }

    private static void AddRoomLabel(Node parent, string text, Vector2 position)
    {
        var label = UiFactory.CreateLabel(text, 14);
        label.Position = position;
        UiFactory.AddOutline(label);
        parent.AddChild(label);
    }

    private void BuildHud()
    {
        _hud = new GameHud();
        AddChild(_hud);

        _counterPanel = new CounterPanel { Position = new Vector2(420, 70) };
        _counterPanel.CustomerServed += OnCustomerServed;
        _counterPanel.QuickFixFinished += OnQuickFixFinished;
        _counterPanel.OpenShopPressed += OnOpenShopPressed;
        _hud.AddChild(_counterPanel);

        _shelfPanel = new ShelfPanel { Position = new Vector2(300, 70) };
        _hud.AddChild(_shelfPanel);

        BuildSummaryPanel();

        _orderPanel = new OrderPanel
        {
            Position = new Vector2(236, 60),
            CustomMinimumSize = new Vector2(680, 0)
        };
        _orderPanel.OrderPlaced += OnOrderPlaced;
        _hud.AddChild(_orderPanel);

        _dialogueBox = new DialogueBox { AtTop = true };
        _hud.AddChild(_dialogueBox);
    }

    private void BuildSummaryPanel()
    {
        _summaryPanel = new PanelContainer
        {
            Position = new Vector2(40, 70),
            CustomMinimumSize = new Vector2(1072, 0),
            Visible = false
        };
        _hud.AddChild(_summaryPanel);

        var summaryMargin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            summaryMargin.AddThemeConstantOverride(side, 24);
        _summaryPanel.AddChild(summaryMargin);

        var summaryBox = new VBoxContainer();
        summaryBox.AddThemeConstantOverride("separation", 20);
        summaryMargin.AddChild(summaryBox);

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 40);
        summaryBox.AddChild(columns);

        _summaryLabel = UiFactory.CreateLabel(fontSize: 16);
        _summaryLabel.CustomMinimumSize = new Vector2(340, 0);
        _summaryLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        columns.AddChild(_summaryLabel);

        _servicesLabel = UiFactory.CreateLabel(fontSize: 16);
        _servicesLabel.CustomMinimumSize = new Vector2(620, 0);
        _servicesLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        columns.AddChild(_servicesLabel);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        summaryBox.AddChild(actions);

        var orderButton = new Button { Text = "Computer" };
        orderButton.Pressed += () => _orderPanel.Open(Session.Workshop, Session.Day);
        actions.AddChild(orderButton);

        var upgradeButton = new Button { Text = "Shop upgrades" };
        upgradeButton.Pressed += () => _upgradePanel.Open();
        actions.AddChild(upgradeButton);

        _payRentButton = new Button();
        _payRentButton.Pressed += OnPayRent;
        actions.AddChild(_payRentButton);

        var stayButton = new Button { Text = "Stay and work" };
        stayButton.Pressed += CloseSummary;
        actions.AddChild(stayButton);

        var homeButton = new Button { Text = "Go home" };
        homeButton.Pressed += () => Session.ChangeScene(GameSession.ApartmentScene, GameSession.FromShop);
        actions.AddChild(homeButton);

        var townButton = new Button { Text = "Go out into town" };
        townButton.Pressed += GoOut;
        actions.AddChild(townButton);

        _upgradePanel = new UpgradePanel { Position = new Vector2(40, 70) };
        _upgradePanel.Bought += ShowSummary;
        _hud.AddChild(_upgradePanel);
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
            _counterNpc = SpawnCustomer(job.CustomerName, CustomerWishes.SymptomOf(job.Device), CounterCustomerX);
            _counterNpc.GoToCounter(CounterCustomerX);
        }

        for (var i = 0; i < day.Queue.Count; i++)
        {
            var customer = day.Queue[i];
            var queueX = QueueStartX - i * QueueSpacing;

            if (!_waiting.TryGetValue(customer, out var npc))
            {
                npc = SpawnCustomer(customer.Job.CustomerName, CustomerWishes.Of(customer), placeInstantly ? queueX : SpawnX);
                _waiting[customer] = npc;

                if (!placeInstantly)
                    Session.Sounds.Play("bell");
            }

            npc.MoveTo(queueX);
            npc.SetPatience(customer.PatienceLeft(day.CurrentTime) / (float)customer.Patience);
        }
    }

    private CustomerNpc SpawnCustomer(string name, CustomerWish wish, float x)
    {
        var npc = new CustomerNpc
        {
            CustomerName = name,
            Wish = wish,
            Position = new Vector2(x, FloorY)
        };
        _customerLayer.AddChild(npc);
        return npc;
    }

    private void OnCustomerServed(WaitingCustomer customer, bool happy, string message)
    {
        Session.Message = message;

        if (!_waiting.Remove(customer, out var npc))
            return;

        if (Session.Day.QuickFixJob == customer.Job)
        {
            _counterNpc = npc;
            npc.GoToCounter(CounterCustomerX);
        }
        else
        {
            npc.Leave(happy);
        }
    }

    private void OnQuickFixFinished(bool happy, string message)
    {
        Session.Message = message;
        _counterNpc?.Leave(happy);
        _counterNpc = null;
    }

    private void OnOrderPlaced(string message)
    {
        Session.Message = message;

        if (_summaryPanel.Visible)
            ShowSummary();
    }

    private string BuildHint()
    {
        var day = Session.Day;
        var boxes = Session.Workshop.Storage.Count;
        var readyPhone = Session.Workshop.OwnPhones.FirstOrDefault(Session.Workshop.CanPutInWindow);
        var unfinished = Session.Workshop.RepairShelf.Count(d => !d.Job.Device.IsWorking);

        return day.QuickFixJob is { } quickFix
            ? quickFix.Device.IsWorking
                ? "Quick fix done! Hand it back at the counter."
                : $"{quickFix.CustomerName} is waiting. Fix it at the bench."
            : day.NextCustomer is { IsPickup: true } ? "Someone is here to pick up. Go to the counter."
            : day.NextCustomer?.Errand is { } errand ? $"{errand.Person} is here for the {errand.Model.Name} you found."
            : day.NextCustomer is { IsBuying: true } ? "Someone wants to buy a phone. Go to the counter."
            : day.IsHaggling ? $"{day.NextCustomer!.Job.CustomerName} has been to FixItFast, and wants to talk about the price."
            : day.NextCustomer is { HasBooked: true } booked ? $"{booked.Job.CustomerName} is here for the booked time. Go to the counter."
            : day.NextCustomer is not null ? "A customer is waiting. Go to the counter and press E."
            : day.IsClosed && IsLongTableDay ? "People are gathering outside. Push the counter aside and let them in."
            : day.IsDayOff && !day.IsClosed ? "Your day off! Work in peace at the bench, or go out. Rest in bed until the evening."
            : unfinished > 0 ? $"{unfinished} device(s) on the repair shelf. Work on them at the bench."
            : readyPhone is not null ? $"Your {readyPhone.Device.Model.Name} works! Put it up for sale at the shelf."
            : boxes > 0 ? $"{boxes} box(es) waiting in the storage room."
            : day.IsClosed ? "The shop is closed. Go out through the front door, or home through the storage room."
            : !day.HasOpened ? "Press E at the counter to open the shop, or take a walk through the front door."
            : "Waiting for customers...";
    }

    // --- End of day ---

    

    private void ShowSummary()
    {
        var report = Session.Day.Report;
        var workshop = Session.Workshop;
        var otherCosts = report.PhonesCost + report.AccessoriesCost;

        CloseStationPanels();
        _summaryPanel.Visible = true;
        Session.SummarySeenOnDay = Session.DayNumber;
        _summaryLabel.Text =
            (Session.Day.IsDayOff ? $"Day {report.DayNumber} was a day off\n\n" : $"Day {report.DayNumber} is over\n\n") +
            $"Repairs completed: {report.CompletedJobs}\n" +
            $"Devices dropped off: {report.DroppedOff}\n" +
            DescribeSales(report) +
            $"Earned: {report.Earned} kr\n" +
            $"Spent on parts: {report.PartsCost} kr\n" +
            (otherCosts != 0 ? $"Spent on things to sell: {otherCosts} kr\n" : "") +
            $"Profit: {report.Profit} kr\n\n" +
            $"Customers who gave up: {report.LostCustomers}\n" +
            $"Turned away: {report.TurnedAway}" + (report.LostToRival > 0 ? $"  |  FixItFast: {report.LostToRival}\n" : "\n") +
            $"Missed pickups: {report.MissedPickups}\n" +
            $"Reputation: {FormatChange(report.ReputationChange)} (now {workshop.Reputation.Value}/100)\n\n" +
            $"Cash: {workshop.Wallet.Balance} kr";
        _servicesLabel.Text = $"{DescribeRent(report.DayNumber)}\n\n{DescribeServices(report.DayNumber + 1)}";
        _payRentButton.Visible = workshop.RentDebt > 0;
        _payRentButton.Disabled = !workshop.CanPayRentDebt;
        _payRentButton.Text = $"Pay the landlord ({workshop.RentDebt} kr)";
    }

    // The upgrades and the computer open on top of the summary, so they close first.
    private void CloseSummary()
    {
        if (_orderPanel.Visible)
            _orderPanel.Visible = false;
        else if (_upgradePanel.Visible)
            _upgradePanel.Visible = false;
        else
            _summaryPanel.Visible = false;
    }

    private void OnPayRent()
    {
        Session.Workshop.PayRentDebt();
        Session.Message = "The landlord counts the money twice, and almost smiles.";
        ShowSummary();
    }

    // One line at most, so the summary always fits on the screen.
    private static string DescribeSales(DayReport report)
    {
        var sold = new List<string>();
        if (report.PhonesSold > 0)
            sold.Add($"{report.PhonesSold} phone(s)");
        if (report.AccessoriesSold > 0)
            sold.Add($"{report.AccessoriesSold} extra(s)");

        return sold.Count > 0 ? $"Sold: {string.Join(", ", sold)}\n" : "";
    }

    private static string DescribeRent(int today)
    {
        var workshop = Session.Workshop;
        var amount = Rent.WeeklyAmount(workshop.Upgrades);
        var when = Rent.DaysUntilRent(today) switch
        {
            0 => "tonight",
            1 => "tomorrow night",
            var days => $"on Sunday, in {days} days"
        };

        return $"Rent: {amount} kr {when}."
            + (workshop.RentDebt > 0 ? $"\nYou also owe the landlord {workshop.RentDebt} kr." : "");
    }

    private static string DescribeServices(int nextDay)
    {
        var workshop = Session.Workshop;
        var allTypes = System.Enum.GetValues<ComponentType>();
        var offered = allTypes.Where(t => RepairServices.IsOffered(t, nextDay, workshop)).ToList();
        var locked = allTypes.Except(offered)
            .Select(t => $"{t} ({RepairServices.DescribeUnlock(t)})")
            .ToList();

        var text = $"Tomorrow's services: {string.Join(", ", offered)}";
        return locked.Count > 0
            ? $"{text}\nLocked: {string.Join(", ", locked)}"
            : text;
    }

    private static string FormatChange(int change) =>
        change > 0 ? $"+{change}" : change.ToString();
}