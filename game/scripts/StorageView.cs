using Godot;

public partial class StorageView : Node2D
{
    private const float FloorY = 520f;
    private const float PlayerMinX = 120f;
    private const float PlayerMaxX = 1040f;
    private const float DoorX = 145f;
    private const float DeliveriesX = 760f;
    private const float StairsX = 990f;
    private const int MaxVisibleBoxes = 12;

    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private StoragePanel _storagePanel = null!;
    private Node2D _boxLayer = null!;
    private Interaction[] _interactions = null!;
    private int _shownBoxes = -1;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        BuildRoom();

        _hud = new GameHud();
        AddChild(_hud);

        _storagePanel = new StoragePanel { Position = new Vector2(440, 70) };
        _storagePanel.Unpacked += message => Session.Message = message;
        _hud.AddChild(_storagePanel);

        _interactions = new[]
        {
            new Interaction("Shop", DoorX, () => Session.ChangeScene(GameSession.ShopScene, GameSession.FromStorage)),
            new Interaction("Deliveries", DeliveriesX, () => _storagePanel.Open(Session.Workshop)),
            new Interaction("Stairs up (home)", StairsX, () => Session.ChangeScene(GameSession.ApartmentScene, GameSession.FromStorage))
        };

        // Coming down from the apartment puts you at the stairs.
        var startX = Session.ArrivalPoint == GameSession.FromApartment ? StairsX : DoorX;
        _player = new PlayerCharacter { Position = new Vector2(startX, FloorY) };
        AddChild(_player);
    }

    public override void _Process(double delta)
    {
        if (_storagePanel.Visible)
        {
            _player.SetPrompt("");
        }
        else
        {
            var direction = Input.GetAxis("move_left", "move_right");
            _player.Walk(direction, (float)delta, PlayerMinX, PlayerMaxX);

            var nearest = Interaction.Nearest(_interactions, _player.Position.X);
            _player.SetPrompt(nearest is null ? "" : $"[E] {nearest.Name}");
        }

        RefreshBoxes();
        _hud.Refresh(BuildHint());
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Session.IsTransitioning)
            return;

        if (@event.IsActionPressed("interact"))
        {
            if (_storagePanel.Visible)
                _storagePanel.Visible = false;
            else
                Interaction.Nearest(_interactions, _player.Position.X)?.Run();

            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("cancel"))
        {
            _storagePanel.Visible = false;
            GetViewport().SetInputAsHandled();
        }
    }

    private void BuildRoom()
    {
        AddChild(UiFactory.CreateRect(new Vector2(0, 80), new Vector2(1152, 440), new Color("#54402f")));   // walls
        AddChild(UiFactory.CreateRect(new Vector2(0, 520), new Vector2(1152, 40), new Color("#3e2e22")));   // floor
        AddChild(UiFactory.CreateRect(new Vector2(100, 340), new Vector2(90, 180), new Color("#8a6a4a")));  // door

        foreach (var x in new[] { 300, 420 })
        {
            AddChild(UiFactory.CreateRect(new Vector2(x, 260), new Vector2(90, 260), new Color("#5a5a5a")));  // metal shelf
            for (var y = 300; y <= 480; y += 60)
                AddChild(UiFactory.CreateRect(new Vector2(x, y), new Vector2(90, 4), new Color("#3a3a3a")));
        }

        AddChild(UiFactory.CreateRect(new Vector2(680, 500), new Vector2(160, 20), new Color("#3a2a1e")));  // pallet

        // Stairs up to the apartment: a few steps going up to the right.
        for (var i = 0; i < 6; i++)
            AddChild(UiFactory.CreateRect(new Vector2(940 + i * 18, 490 - i * 30), new Vector2(120 - i * 18, 30), new Color("#6b5443")));

        AddLabel("To the shop", new Vector2(100, 315));
        AddLabel("Deliveries", new Vector2(725, 300));
        AddLabel("Home", new Vector2(990, 285));

        _boxLayer = new Node2D();
        AddChild(_boxLayer);
    }

    private void AddLabel(string text, Vector2 position)
    {
        var label = UiFactory.CreateLabel(text, 14);
        label.Position = position;
        AddChild(label);
    }

    private void RefreshBoxes()
    {
        var count = Session.Workshop.Storage.Count;
        if (count == _shownBoxes)
            return;

        _shownBoxes = count;

        foreach (var child in _boxLayer.GetChildren())
            child.QueueFree();

        for (var i = 0; i < Mathf.Min(count, MaxVisibleBoxes); i++)
        {
            var column = i % 3;
            var row = i / 3;
            var position = new Vector2(690 + column * 48, 466 - row * 36);

            _boxLayer.AddChild(UiFactory.CreateRect(position, new Vector2(44, 34), new Color("#c49a5a")));
            _boxLayer.AddChild(UiFactory.CreateRect(position + new Vector2(20, 0), new Vector2(4, 34), new Color("#a07a40")));
        }
    }

    private string BuildHint()
    {
        var day = Session.Day;
        var boxes = Session.Workshop.Storage.Count;

        return day.IsOver ? "The day is over. Take the stairs up to go home."
            : boxes > 0 ? "Press E at the deliveries to unpack."
            : day.NextCustomer is not null ? "Customers are waiting in the shop!"
            : "Nothing to unpack. Head to the shop.";
    }
}