using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

public partial class ShopView : Node2D
{
    private const int StartingBalance = 1000;
    private const float FloorY = 520f;
    private const float SpawnX = -40f;
    private const float QueueStartX = 420f;
    private const float QueueSpacing = 60f;
    private const float CounterCustomerX = 490f;

    [Export] public float GameMinutesPerSecond { get; set; } = 1f;

    private readonly System.Random _random = new();
    private readonly Dictionary<WaitingCustomer, CustomerNpc> _waiting = new();

    private RepairJobGenerator _generator = null!;
    private Workshop _workshop = null!;
    private WorkDay _day = null!;
    private int _dayNumber;
    private float _minuteAccumulator;

    private Node2D _customerLayer = null!;
    private CustomerNpc? _counterNpc;

    private Label _dayLabel = null!;
    private Label _clockLabel = null!;
    private Label _balanceLabel = null!;
    private ProgressBar _reputationBar = null!;
    private Label _hintLabel = null!;
    private Label _messageLabel = null!;
    private BenchPanel _benchPanel = null!;
    private OrderPanel _orderPanel = null!;
    private PanelContainer _summaryPanel = null!;
    private Label _summaryLabel = null!;
    private VBoxContainer _upgradeList = null!;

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

        _minuteAccumulator += (float)delta * GameMinutesPerSecond;
        var minutes = (int)_minuteAccumulator;

        if (minutes > 0)
        {
            _minuteAccumulator -= minutes;
            _day.Advance(minutes);
        }

        SyncCustomers();
        UpdateHud();

        if (_day.IsOver)
            ShowSummary();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            return;

        if (_summaryPanel.Visible || !_day.CanTakeNextCustomer)
            return;

        var firstInLine = _day.Queue[0];
        if (_waiting.TryGetValue(firstInLine, out var npc) && npc.ContainsPoint(GetGlobalMousePosition()))
            TakeNextCustomer();
    }

    private void BuildRoom()
    {
        AddRect(new Vector2(0, 80), new Vector2(40, 480), new Color("#2b2f3a"));      // street
        AddRect(new Vector2(40, 80), new Vector2(1072, 440), new Color("#6b5443"));   // wall
        AddRect(new Vector2(40, 520), new Vector2(1072, 40), new Color("#4a3628"));   // floor
        AddRect(new Vector2(60, 340), new Vector2(70, 180), new Color("#8a6a4a"));    // door
        AddRect(new Vector2(520, 440), new Vector2(180, 80), new Color("#a67c52"));   // counter
        AddRect(new Vector2(860, 430), new Vector2(220, 90), new Color("#5c6f7a"));   // bench

        AddRect(new Vector2(745, 460), new Vector2(30, 60), new Color("#d9d9d9"));    // you
        AddRect(new Vector2(748, 434), new Vector2(24, 24), new Color("#e0b48a"));

        AddRoomLabel("Door", new Vector2(76, 315));
        AddRoomLabel("Counter", new Vector2(580, 415));
        AddRoomLabel("You", new Vector2(746, 405));
        AddRoomLabel("Bench", new Vector2(945, 405));

        _customerLayer = new Node2D();
        AddChild(_customerLayer);
    }

    private void AddRect(Vector2 position, Vector2 size, Color color)
    {
        AddChild(new ColorRect
        {
            Position = position,
            Size = size,
            Color = color,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
    }

    private void AddRoomLabel(string text, Vector2 position)
    {
        var label = new Label { Text = text, Position = position };
        label.AddThemeFontSizeOverride("font_size", 14);
        AddChild(label);
    }

    private void BuildHud()
    {
        var hud = new CanvasLayer();
        AddChild(hud);

        var header = new HBoxContainer { Position = new Vector2(40, 24) };
        header.AddThemeConstantOverride("separation", 32);
        hud.AddChild(header);

        _dayLabel = CreateLabel(18);
        _clockLabel = CreateLabel(18);
        _balanceLabel = CreateLabel(18);
        header.AddChild(_dayLabel);
        header.AddChild(_clockLabel);
        header.AddChild(_balanceLabel);

        var reputationLabel = CreateLabel(18);
        reputationLabel.Text = "Reputation";
        header.AddChild(reputationLabel);

        _reputationBar = new ProgressBar
        {
            MinValue = Reputation.Min,
            MaxValue = Reputation.Max,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(140, 20),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
        };
        header.AddChild(_reputationBar);

        var partsButton = new Button { Text = "Parts & orders" };
        partsButton.Pressed += () => _orderPanel.Open(_workshop, _day);
        header.AddChild(partsButton);

        _hintLabel = CreateLabel(16);
        _hintLabel.Position = new Vector2(40, 572);
        hud.AddChild(_hintLabel);

        _messageLabel = CreateLabel(16);
        _messageLabel.Position = new Vector2(40, 602);
        hud.AddChild(_messageLabel);

        _benchPanel = new BenchPanel
        {
            Position = new Vector2(600, 70),
            CustomMinimumSize = new Vector2(520, 0)
        };
        _benchPanel.JobFinished += OnJobFinished;
        hud.AddChild(_benchPanel);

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

        _summaryLabel = CreateLabel(20);
        summaryBox.AddChild(_summaryLabel);

        var upgradesTitle = CreateLabel(18);
        upgradesTitle.Text = "Shop upgrades";
        summaryBox.AddChild(upgradesTitle);

        _upgradeList = new VBoxContainer();
        _upgradeList.AddThemeConstantOverride("separation", 6);
        summaryBox.AddChild(_upgradeList);

        var nextDayButton = new Button { Text = "Start next day" };
        nextDayButton.Pressed += StartNextDay;
        summaryBox.AddChild(nextDayButton);

        _orderPanel = new OrderPanel
        {
            Position = new Vector2(236, 60),
            CustomMinimumSize = new Vector2(680, 0)
        };
        _orderPanel.OrderPlaced += OnOrderPlaced;
        hud.AddChild(_orderPanel);
        nextDayButton.Pressed += StartNextDay;
        summaryBox.AddChild(nextDayButton);
    }

    private static Label CreateLabel(int fontSize)
    {
        var label = new Label();
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }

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
        _benchPanel.Visible = false;
        _orderPanel.Visible = false;
        _messageLabel.Text = _dayNumber == 1
            ? "Dad's old shop is open! Check the parts shelf before you start."
            : DescribeDeliveries();

        SyncCustomers();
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

    private void TakeNextCustomer()
    {
        _day.TakeNextCustomer();
        SyncCustomers();
        _benchPanel.Open(_day);
        _messageLabel.Text = "";
    }

    private void OnJobFinished(bool completed, int payment)
    {
        _counterNpc?.Leave(happy: completed);
        _counterNpc = null;
        _messageLabel.Text = completed
            ? $"+{payment} kr! Happy customer."
            : "The customer left grumbling...";
    }

    private void UpdateHud()
    {
        _dayLabel.Text = $"Day {_dayNumber}";
        _clockLabel.Text = _day.IsClosed
            ? $"{GameTime.Format(_day.CurrentTime)} (closed)"
            : GameTime.Format(_day.CurrentTime);
        _balanceLabel.Text = $"Cash: {_workshop.Wallet.Balance} kr";
        _reputationBar.Value = _workshop.Reputation.Value;
        _reputationBar.TooltipText = $"{_workshop.Reputation.Stars:0.0} / 5 stars";

        _hintLabel.Text =
            _day.CurrentJob is not null ? "" :
            _day.CanTakeNextCustomer ? "Click the first customer in line to take their job." :
            _day.IsClosed ? "The shop is closed." :
            "Waiting for customers...";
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

    private string DescribeDeliveries()
    {
        if (_day.DeliveredThisMorning.Count == 0)
            return "A new day at the shop. No deliveries today.";

        var items = _day.DeliveredThisMorning
            .GroupBy(o => o.Part)
            .Select(g => $"{g.Sum(o => o.Quantity)}× {g.Key.DisplayName}");

        return $"Delivery arrived: {string.Join(", ", items)}";
    }

    private void OnOrderPlaced(string message)
    {
        _messageLabel.Text = message;

        if (_summaryPanel.Visible)
            ShowSummary();
    }

    private static string FormatChange(int change) =>
    change > 0 ? $"+{change}" : change.ToString();
    private void ShowSummary()
    {
        var report = _day.Report;

        _benchPanel.Visible = false;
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
}