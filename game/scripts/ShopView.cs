using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

public partial class ShopView : Node2D
{
    private enum Station { Counter, Shelf, Computer, Bench, Storage }

    private record StationSpot(Station Station, string Name, float X);

    private const int StartingBalance = 1000;
    private const float FloorY = 520f;
    private const float SpawnX = -40f;
    private const float QueueStartX = 420f;
    private const float QueueSpacing = 60f;
    private const float CounterCustomerX = 490f;
    private const float PlayerMinX = 715f;
    private const float PlayerMaxX = 1090f;
    private const float InteractRange = 35f;
    private const int MaxVisibleBoxes = 8;

    private static readonly StationSpot[] Stations =
    {
        new(Station.Counter, "Counter", 725f),
        new(Station.Shelf, "Shelf", 790f),
        new(Station.Computer, "Computer", 870f),
        new(Station.Bench, "Bench", 960f),
        new(Station.Storage, "Storage", 1070f)
    };

    [Export] public float GameMinutesPerSecond { get; set; } = 1f;

    private readonly System.Random _random = new();
    private readonly Dictionary<WaitingCustomer, CustomerNpc> _waiting = new();

    private RepairJobGenerator _generator = null!;
    private Workshop _workshop = null!;
    private WorkDay _day = null!;
    private int _dayNumber;
    private float _minuteAccumulator;

    private Node2D _customerLayer = null!;
    private Node2D _boxLayer = null!;
    private int _shownBoxes = -1;
    private CustomerNpc? _counterNpc;
    private PlayerCharacter _player = null!;

    private Label _dayLabel = null!;
    private Label _clockLabel = null!;
    private Label _balanceLabel = null!;
    private ProgressBar _reputationBar = null!;
    private Label _hintLabel = null!;
    private Label _messageLabel = null!;

    private CounterPanel _counterPanel = null!;
    private BenchPanel _benchPanel = null!;
    private ShelfPanel _shelfPanel = null!;
    private OrderPanel _orderPanel = null!;
    private StoragePanel _storagePanel = null!;

    private PanelContainer _summaryPanel = null!;
    private Label _summaryLabel = null!;
    private VBoxContainer _upgradeList = null!;

    private bool IsStationPanelOpen =>
        _counterPanel.Visible || _benchPanel.Visible || _shelfPanel.Visible
        || _orderPanel.Visible || _storagePanel.Visible;

    public override void _Ready()
    {
        var priceList = PriceList.Default();
        _generator = new RepairJobGenerator(_random, priceList);
        _workshop = new Workshop(new Wallet(StartingBalance), priceList);

        BuildRoom();
        BuildHud();
        StartNextDay();
    }

    public override void _Process(double delta)
    {
        if (_summaryPanel.Visible)
            return;

        AdvanceTime(delta);
        MovePlayer(delta);
        SyncCustomers();
        RefreshStorageBoxes();
        UpdateHud();

        if (_day.IsOver)
            ShowSummary();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_summaryPanel.Visible)
            return;

        if (@event.IsActionPressed("interact"))
        {
            if (IsStationPanelOpen)
                CloseStationPanels();
            else
                Interact();

            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("cancel"))
        {
            CloseStationPanels();
            GetViewport().SetInputAsHandled();
        }
    }

    // --- Time and movement ---

    private void AdvanceTime(double delta)
    {
        _minuteAccumulator += (float)delta * GameMinutesPerSecond;
        var minutes = (int)_minuteAccumulator;

        if (minutes > 0)
        {
            _minuteAccumulator -= minutes;
            _day.Advance(minutes);
        }
    }

    private void MovePlayer(double delta)
    {
        if (IsStationPanelOpen)
        {
            _player.SetPrompt("");
            return;
        }

        var direction = Input.GetAxis("move_left", "move_right");
        _player.Walk(direction, (float)delta, PlayerMinX, PlayerMaxX);

        var spot = NearestStation();
        _player.SetPrompt(spot is null ? "" : $"[E] {spot.Name}");
    }

    private StationSpot? NearestStation() =>
        Stations
            .Where(s => Mathf.Abs(s.X - _player.Position.X) <= InteractRange)
            .OrderBy(s => Mathf.Abs(s.X - _player.Position.X))
            .FirstOrDefault();

    private void Interact()
    {
        var spot = NearestStation();
        if (spot is null)
            return;

        switch (spot.Station)
        {
            case Station.Counter:
                _counterPanel.Open(_day);
                break;
            case Station.Shelf:
                _shelfPanel.Open(_workshop);
                break;
            case Station.Computer:
                _orderPanel.Open(_workshop, _day);
                break;
            case Station.Bench:
                _benchPanel.Open(_day);
                break;
            case Station.Storage:
                _storagePanel.Open(_workshop);
                break;
        }
    }

    private void CloseStationPanels()
    {
        _counterPanel.Visible = false;
        _benchPanel.Visible = false;
        _shelfPanel.Visible = false;
        _orderPanel.Visible = false;
        _storagePanel.Visible = false;
    }

    // --- Building the scene ---

    private void BuildRoom()
    {
        AddRect(new Vector2(0, 80), new Vector2(40, 480), new Color("#2b2f3a"));      // street
        AddRect(new Vector2(40, 80), new Vector2(1072, 440), new Color("#6b5443"));   // wall
        AddRect(new Vector2(1036, 80), new Vector2(76, 440), new Color("#54402f"));   // storage room
        AddRect(new Vector2(40, 520), new Vector2(1072, 40), new Color("#4a3628"));   // floor
        AddRect(new Vector2(1030, 80), new Vector2(6, 300), new Color("#3e2e22"));    // storage wall
        AddRect(new Vector2(60, 340), new Vector2(70, 180), new Color("#8a6a4a"));    // door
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
        AddRoomLabel("Computer", new Vector2(835, 400));
        AddRoomLabel("Bench", new Vector2(940, 405));
        AddRoomLabel("Storage", new Vector2(1044, 395));

        _boxLayer = new Node2D();
        AddChild(_boxLayer);

        _customerLayer = new Node2D();
        AddChild(_customerLayer);

        _player = new PlayerCharacter { Position = new Vector2(Stations[0].X, FloorY) };
        AddChild(_player);
    }

    private void AddRect(Vector2 position, Vector2 size, Color color)
    {
        AddChild(CreateRect(position, size, color));
    }

    private static ColorRect CreateRect(Vector2 position, Vector2 size, Color color) => new()
    {
        Position = position,
        Size = size,
        Color = color,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };

    private void AddRoomLabel(string text, Vector2 position)
    {
        var label = UiFactory.CreateLabel(text, 14);
        label.Position = position;
        AddChild(label);
    }

    private void BuildHud()
    {
        var hud = new CanvasLayer();
        AddChild(hud);

        var header = new HBoxContainer { Position = new Vector2(40, 24) };
        header.AddThemeConstantOverride("separation", 32);
        hud.AddChild(header);

        _dayLabel = UiFactory.CreateLabel(fontSize: 18);
        _clockLabel = UiFactory.CreateLabel(fontSize: 18);
        _balanceLabel = UiFactory.CreateLabel(fontSize: 18);
        header.AddChild(_dayLabel);
        header.AddChild(_clockLabel);
        header.AddChild(_balanceLabel);
        header.AddChild(UiFactory.CreateLabel("Reputation", 18));

        _reputationBar = new ProgressBar
        {
            MinValue = Reputation.Min,
            MaxValue = Reputation.Max,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(140, 20),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
        };
        header.AddChild(_reputationBar);

        _hintLabel = UiFactory.CreateLabel();
        _hintLabel.Position = new Vector2(40, 572);
        hud.AddChild(_hintLabel);

        _messageLabel = UiFactory.CreateLabel();
        _messageLabel.Position = new Vector2(40, 602);
        hud.AddChild(_messageLabel);

        _counterPanel = new CounterPanel { Position = new Vector2(440, 70) };
        _counterPanel.JobTaken += OnJobTaken;
        _counterPanel.JobFinished += OnJobFinished;
        hud.AddChild(_counterPanel);

        _benchPanel = new BenchPanel { Position = new Vector2(560, 70) };
        hud.AddChild(_benchPanel);

        _shelfPanel = new ShelfPanel { Position = new Vector2(440, 70) };
        hud.AddChild(_shelfPanel);

        _storagePanel = new StoragePanel { Position = new Vector2(560, 70) };
        _storagePanel.Unpacked += message => _messageLabel.Text = message;
        hud.AddChild(_storagePanel);

        BuildSummaryPanel(hud);

        _orderPanel = new OrderPanel
        {
            Position = new Vector2(236, 60),
            CustomMinimumSize = new Vector2(680, 0)
        };
        _orderPanel.OrderPlaced += OnOrderPlaced;
        hud.AddChild(_orderPanel);
    }

    private void BuildSummaryPanel(CanvasLayer hud)
    {
        _summaryPanel = new PanelContainer
        {
            Position = new Vector2(276, 60),
            CustomMinimumSize = new Vector2(600, 0),
            Visible = false
        };
        hud.AddChild(_summaryPanel);

        var summaryMargin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            summaryMargin.AddThemeConstantOverride(side, 24);
        _summaryPanel.AddChild(summaryMargin);

        var summaryBox = new VBoxContainer();
        summaryBox.AddThemeConstantOverride("separation", 16);
        summaryMargin.AddChild(summaryBox);

        _summaryLabel = UiFactory.CreateLabel(fontSize: 20);
        summaryBox.AddChild(_summaryLabel);

        summaryBox.AddChild(UiFactory.CreateLabel("Shop upgrades", 18));

        _upgradeList = new VBoxContainer();
        _upgradeList.AddThemeConstantOverride("separation", 6);
        summaryBox.AddChild(_upgradeList);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        summaryBox.AddChild(actions);

        var orderButton = new Button { Text = "Order parts" };
        orderButton.Pressed += () => _orderPanel.Open(_workshop, _day);
        actions.AddChild(orderButton);

        var nextDayButton = new Button { Text = "Start next day" };
        nextDayButton.Pressed += StartNextDay;
        actions.AddChild(nextDayButton);
    }

    // --- Day flow ---

    private void StartNextDay()
    {
        _dayNumber++;

        foreach (var child in _customerLayer.GetChildren())
            child.QueueFree();
        _waiting.Clear();
        _counterNpc = null;

        _day = new WorkDay(_dayNumber, _workshop, _generator, _random);
        _minuteAccumulator = 0;

        _summaryPanel.Visible = false;
        CloseStationPanels();
        _player.Position = new Vector2(Stations[0].X, FloorY);

        _messageLabel.Text = _dayNumber == 1
            ? "Dad's old shop is open! A/D to walk, E to interact, Esc to close."
            : DescribeDeliveries();

        SyncCustomers();
        RefreshStorageBoxes();
        UpdateHud();
    }

    private void SyncCustomers()
    {
        foreach (var customer in _day.Queue)
        {
            if (_waiting.ContainsKey(customer))
                continue;

            var npc = new CustomerNpc
            {
                CustomerName = customer.Job.CustomerName,
                Position = new Vector2(SpawnX, FloorY)
            };
            _customerLayer.AddChild(npc);
            _waiting[customer] = npc;
        }

        var goneFromQueue = _waiting.Keys.Where(c => !_day.Queue.Contains(c)).ToList();
        foreach (var customer in goneFromQueue)
        {
            var npc = _waiting[customer];
            _waiting.Remove(customer);

            if (_day.CurrentJob == customer.Job)
            {
                _counterNpc = npc;
                npc.GoToCounter(CounterCustomerX);
            }
            else
            {
                npc.Leave(happy: false);
            }
        }

        for (var i = 0; i < _day.Queue.Count; i++)
        {
            var customer = _day.Queue[i];
            var npc = _waiting[customer];
            npc.MoveTo(QueueStartX - i * QueueSpacing);
            npc.SetPatience(customer.PatienceLeft(_day.CurrentTime) / (float)customer.Patience);
        }
    }

    private void RefreshStorageBoxes()
    {
        var count = _workshop.Storage.Count;
        if (count == _shownBoxes)
            return;

        _shownBoxes = count;

        foreach (var child in _boxLayer.GetChildren())
            child.QueueFree();

        for (var i = 0; i < Mathf.Min(count, MaxVisibleBoxes); i++)
        {
            var column = i % 2;
            var row = i / 2;
            _boxLayer.AddChild(CreateRect(
                new Vector2(1048 + column * 30, 494 - row * 26),
                new Vector2(26, 24),
                new Color("#c49a5a")));
        }
    }

    private void OnJobTaken()
    {
        SyncCustomers();
        _messageLabel.Text = "Got it. Take the device to the bench.";
    }

    private void OnJobFinished(bool completed, int payment)
    {
        _counterNpc?.Leave(happy: completed);
        _counterNpc = null;
        _messageLabel.Text = completed
            ? $"+{payment} kr! Happy customer."
            : "The customer left grumbling...";
    }

    private void OnOrderPlaced(string message)
    {
        _messageLabel.Text = message;

        if (_summaryPanel.Visible)
            ShowSummary();
    }

    private string DescribeDeliveries()
    {
        if (_day.DeliveredThisMorning.Count == 0)
            return "A new day at the shop. No deliveries today.";

        var items = _day.DeliveredThisMorning
            .GroupBy(o => o.Part)
            .Select(g => $"{g.Sum(o => o.Quantity)}× {g.Key.DisplayName}");

        return $"Delivery in the storage room: {string.Join(", ", items)}";
    }

    // --- HUD ---

    private void UpdateHud()
    {
        _dayLabel.Text = $"Day {_dayNumber}";
        _clockLabel.Text = _day.IsClosed
            ? $"{GameTime.Format(_day.CurrentTime)} (closed)"
            : GameTime.Format(_day.CurrentTime);
        _balanceLabel.Text = $"Cash: {_workshop.Wallet.Balance} kr";
        _reputationBar.Value = _workshop.Reputation.Value;
        _reputationBar.TooltipText = $"{_workshop.Reputation.Stars:0.0} / 5 stars";

        var boxes = _workshop.Storage.Count;

        _hintLabel.Text = _day.CurrentJob is { } job
            ? job.Device.IsWorking
                ? "Repaired! Hand it back at the counter."
                : $"Repair the {job.Device.Model.Name} at the bench."
            : _day.CanTakeNextCustomer ? "A customer is waiting. Go to the counter and press E."
            : boxes > 0 ? $"{boxes} box(es) waiting in the storage room."
            : _day.IsClosed ? "The shop is closed."
            : "Waiting for customers...";
    }

    // --- End of day ---

    private void ShowSummary()
    {
        var report = _day.Report;

        CloseStationPanels();
        _summaryPanel.Visible = true;
        _summaryLabel.Text =
            $"Day {report.DayNumber} is over\n\n" +
            $"Repairs completed: {report.CompletedJobs}\n" +
            $"Earned: {report.Earned} kr\n" +
            $"Spent on parts: {report.PartsCost} kr\n" +
            $"Profit: {report.Profit} kr\n\n" +
            $"Customers who gave up: {report.LostCustomers}\n" +
            $"Turned away: {report.TurnedAway}\n" +
            $"Reputation: {FormatChange(report.ReputationChange)} (now {_workshop.Reputation.Value}/100)\n\n" +
            $"Cash: {_workshop.Wallet.Balance} kr";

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
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);

        row.AddChild(new Label
        {
            Text = $"{upgrade.Name}: {upgrade.Description}",
            CustomMinimumSize = new Vector2(360, 0)
        });

        var buyButton = new Button
        {
            Text = GetUpgradeButtonText(upgrade),
            Disabled = !_workshop.CanBuy(upgrade.Type)
        };
        buyButton.Pressed += () => OnBuyUpgrade(upgrade.Type);
        row.AddChild(buyButton);

        return row;
    }

    private string GetUpgradeButtonText(Upgrade upgrade) =>
        _workshop.Upgrades.Has(upgrade.Type) ? "Owned" :
        _workshop.Reputation.Value < upgrade.RequiredReputation ? $"Needs {upgrade.RequiredReputation} reputation" :
        $"Buy ({upgrade.Cost} kr)";

    private void OnBuyUpgrade(UpgradeType type)
    {
        _workshop.BuyUpgrade(type);
        ShowSummary();
    }

    private static string FormatChange(int change) =>
        change > 0 ? $"+{change}" : change.ToString();
}