using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;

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

    private readonly Dictionary<WaitingCustomer, CustomerNpc> _waiting = new();

    private Node2D _customerLayer = null!;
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
    private VBoxContainer _upgradeList = null!;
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
            _ => CounterX
        };
        _player.Position = new Vector2(startX, FloorY);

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

        if (Session.Day.IsOver)
            ShowSummary();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_summaryPanel.Visible || Session.IsTransitioning)
            return;

        if (@event.IsActionPressed("interact"))
        {
            if (IsStationPanelOpen)
                CloseStationPanels();
            else
                Interaction.Nearest(_interactions, _player.Position.X)?.Run();

            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("cancel"))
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
            _player.SetPrompt("");
            return;
        }

        var direction = Input.GetAxis("move_left", "move_right");
        _player.Walk(direction, (float)delta, PlayerMinX, PlayerMaxX);

        var nearest = Interaction.Nearest(_interactions, _player.Position.X);
        _player.SetPrompt(nearest is null ? "" : $"[E] {nearest.Name}");
    }

    private void BuildInteractions()
    {
        _interactions = new[]
        {
            new Interaction("Counter", CounterX, OpenCounter),
            new Interaction("Shelf", 790f, () => _shelfPanel.Open(Session.Workshop)),
            new Interaction("Computer", 870f, () => _orderPanel.Open(Session.Workshop, Session.Day)),
            new Interaction("Bench", BenchX, OpenBench),
            new Interaction("Storage", StorageDoorX, () => Session.ChangeScene(GameSession.StorageScene, GameSession.FromShop))
        };
    }

    // A customer with something new to say talks first. The counter opens when they are done.
    private void OpenCounter()
    {
        var day = Session.Day;
        DialogueMoment? moment = day.CanHandBackPickup ? DialogueMoment.PickupReady
            : day.NextCustomer is { IsPickup: false } ? DialogueMoment.NewJob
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
        AddRect(new Vector2(0, 80), new Vector2(40, 480), new Color("#2b2f3a"));      // street
        AddRect(new Vector2(40, 80), new Vector2(1072, 440), new Color("#6b5443"));   // wall
        AddRect(new Vector2(1036, 80), new Vector2(76, 440), new Color("#54402f"));   // storage doorway
        AddRect(new Vector2(40, 520), new Vector2(1072, 40), new Color("#4a3628"));   // floor
        AddRect(new Vector2(1030, 80), new Vector2(6, 300), new Color("#3e2e22"));    // storage wall
        AddRect(new Vector2(60, 340), new Vector2(70, 180), new Color("#8a6a4a"));    // front door
        AddRect(new Vector2(520, 440), new Vector2(180, 80), new Color("#a67c52"));   // counter

        AddRect(new Vector2(760, 300), new Vector2(60, 220), new Color("#7a5c3e"));   // shelf
        for (var y = 340; y <= 480; y += 45)
            AddRect(new Vector2(760, y), new Vector2(60, 4), new Color("#4a3628"));   // shelf boards

        AddRect(new Vector2(840, 460), new Vector2(60, 60), new Color("#5a4a3a"));    // computer desk
        AddRect(new Vector2(852, 425), new Vector2(36, 28), new Color("#2b2f3a"));    // monitor

        AddRect(new Vector2(915, 430), new Vector2(95, 90), new Color("#5c6f7a"));    // bench

        AddRoomLabel("Door", new Vector2(76, 315));
        AddRoomLabel("Counter", new Vector2(580, 415));
        AddRoomLabel("Shelf", new Vector2(770, 275));
        AddRoomLabel("Computer", new Vector2(818, 400));
        AddRoomLabel("Bench", new Vector2(940, 405));
        AddRoomLabel("Storage", new Vector2(1020, 395));

        _customerLayer = new Node2D();
        AddChild(_customerLayer);

        _player = new PlayerCharacter();
        AddChild(_player);
    }

    private void AddRect(Vector2 position, Vector2 size, Color color) =>
        AddChild(UiFactory.CreateRect(position, size, color));

    private void AddRoomLabel(string text, Vector2 position)
    {
        var label = UiFactory.CreateLabel(text, 14);
        label.Position = position;
        AddChild(label);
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

        _shelfPanel = new ShelfPanel { Position = new Vector2(340, 70) };
        _hud.AddChild(_shelfPanel);

        BuildSummaryPanel();

        _orderPanel = new OrderPanel
        {
            Position = new Vector2(236, 60),
            CustomMinimumSize = new Vector2(680, 0)
        };
        _orderPanel.OrderPlaced += OnOrderPlaced;
        _hud.AddChild(_orderPanel);

        _dialogueBox = new DialogueBox();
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
        _summaryLabel.CustomMinimumSize = new Vector2(300, 0);
        _summaryLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        columns.AddChild(_summaryLabel);

        var upgradesColumn = new VBoxContainer();
        upgradesColumn.AddThemeConstantOverride("separation", 8);
        columns.AddChild(upgradesColumn);

        upgradesColumn.AddChild(UiFactory.CreateLabel("Shop upgrades", 18));

        _upgradeList = new VBoxContainer();
        _upgradeList.AddThemeConstantOverride("separation", 6);
        upgradesColumn.AddChild(_upgradeList);

        _servicesLabel = UiFactory.CreateLabel(fontSize: 16);
        _servicesLabel.CustomMinimumSize = new Vector2(680, 0);
        _servicesLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        upgradesColumn.AddChild(_servicesLabel);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        summaryBox.AddChild(actions);

        var orderButton = new Button { Text = "Order parts" };
        orderButton.Pressed += () => _orderPanel.Open(Session.Workshop, Session.Day);
        actions.AddChild(orderButton);

        var homeButton = new Button { Text = "Go home" };
        homeButton.Pressed += () => Session.ChangeScene(GameSession.ApartmentScene, GameSession.FromShop);
        actions.AddChild(homeButton);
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
            _counterNpc = SpawnCustomer(job.CustomerName, CounterCustomerX);
            _counterNpc.GoToCounter(CounterCustomerX);
        }

        for (var i = 0; i < day.Queue.Count; i++)
        {
            var customer = day.Queue[i];
            var queueX = QueueStartX - i * QueueSpacing;

            if (!_waiting.TryGetValue(customer, out var npc))
            {
                npc = SpawnCustomer(DisplayName(customer), placeInstantly ? queueX : SpawnX);
                _waiting[customer] = npc;
            }

            npc.MoveTo(queueX);
            npc.SetPatience(customer.PatienceLeft(day.CurrentTime) / (float)customer.Patience);
        }
    }

    private static string DisplayName(WaitingCustomer customer) =>
        customer.IsPickup ? $"{customer.Job.CustomerName} (pickup)" : customer.Job.CustomerName;

    private CustomerNpc SpawnCustomer(string name, float x)
    {
        var npc = new CustomerNpc
        {
            CustomerName = name,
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
        var unfinished = Session.Workshop.RepairShelf.Count(d => !d.Job.Device.IsWorking);

        return day.QuickFixJob is { } quickFix
            ? quickFix.Device.IsWorking
                ? "Quick fix done! Hand it back at the counter."
                : $"{quickFix.CustomerName} is waiting. Fix it at the bench."
            : day.NextCustomer is { IsPickup: true } ? "Someone is here to pick up. Go to the counter."
            : day.NextCustomer is not null ? "A customer is waiting. Go to the counter and press E."
            : unfinished > 0 ? $"{unfinished} device(s) on the repair shelf. Work on them at the bench."
            : boxes > 0 ? $"{boxes} box(es) waiting in the storage room."
            : day.IsClosed ? "The shop is closed."
            : !day.HasOpened ? "Press E at the counter to open the shop."
            : "Waiting for customers...";
    }

    // --- End of day ---

    

    private void ShowSummary()
    {
        var report = Session.Day.Report;
        var workshop = Session.Workshop;

        CloseStationPanels();
        _summaryPanel.Visible = true;
        _summaryLabel.Text =
            $"Day {report.DayNumber} is over\n\n" +
            $"Repairs completed: {report.CompletedJobs}\n" +
            $"Devices dropped off: {report.DroppedOff}\n" +
            $"Earned: {report.Earned} kr\n" +
            $"Spent on parts: {report.PartsCost} kr\n" +
            $"Profit: {report.Profit} kr\n\n" +
            $"Customers who gave up: {report.LostCustomers}\n" +
            $"Turned away: {report.TurnedAway}\n" +
            $"Missed pickups: {report.MissedPickups}\n" +
            $"Reputation: {FormatChange(report.ReputationChange)} (now {workshop.Reputation.Value}/100)\n\n" +
            $"Cash: {workshop.Wallet.Balance} kr";
        _servicesLabel.Text = "\n" + DescribeServices(report.DayNumber + 1);

        RefreshUpgrades();
    }

    private void RefreshUpgrades()
    {
        foreach (var child in _upgradeList.GetChildren())
            child.QueueFree();

        foreach (var upgrade in UpgradeCatalog.All)
            _upgradeList.AddChild(CreateUpgradeRow(upgrade));
    }

    private HBoxContainer CreateUpgradeRow(Upgrade upgrade)
    {
        var workshop = Session.Workshop;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);

        row.AddChild(new Label
        {
            Text = $"{upgrade.Name}: {upgrade.Description}",
            CustomMinimumSize = new Vector2(430, 0),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });

        var buyButton = new Button
        {
            Text = GetUpgradeButtonText(upgrade),
            Disabled = !workshop.CanBuy(upgrade.Type)
        };
        buyButton.Pressed += () => OnBuyUpgrade(upgrade.Type);
        row.AddChild(buyButton);

        return row;
    }

    private static string GetUpgradeButtonText(Upgrade upgrade)
    {
        var workshop = Session.Workshop;

        return workshop.Upgrades.Has(upgrade.Type) ? "Owned"
            : workshop.Reputation.Value < upgrade.RequiredReputation ? $"Needs {upgrade.RequiredReputation} reputation"
            : $"Buy ({upgrade.Cost} kr)";
    }

    private void OnBuyUpgrade(UpgradeType type)
    {
        Session.Workshop.BuyUpgrade(type);
        ShowSummary();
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