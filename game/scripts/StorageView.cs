using Godot;
using RepairGame.Core.Story;

public partial class StorageView : Node2D
{
    private const float FloorY = 520f;
    private const float PlayerMinX = 120f;
    private const float PlayerMaxX = 1040f;
    private const float DoorX = 145f;
    private const float DeliveriesX = 760f;
    private const float StairsX = 990f;
    private const float ShelfX = 480f;
    private const int MaxVisibleBoxes = 12;

    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private StoragePanel _storagePanel = null!;
    private DialogueBox _dialogueBox = null!;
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

        _dialogueBox = new DialogueBox { AtTop = true };
        _hud.AddChild(_dialogueBox);

        if (LongTable.CanFindTin(Session.SeenDialogues))
        {
            _interactions = [.. _interactions, new Interaction("Something behind the shelf", ShelfX, LookBehindShelf)];
            Session.Sounds.Play("click");
        }

        // Coming down from the apartment puts you at the stairs.
        var startX = Session.ArrivalPoint == GameSession.FromApartment ? StairsX : DoorX;
        _player = new PlayerCharacter { Position = new Vector2(startX, FloorY) };
        AddChild(_player);
        AddChild(new RoomMood());
    }

    public override void _Process(double delta)
    {
        if (_storagePanel.Visible || _dialogueBox.Visible)
        {
            _player.StandStill();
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
        else if (_storagePanel.Visible && @event.IsActionPressed("cancel"))
        {
            _storagePanel.Visible = false;
            GetViewport().SetInputAsHandled();
        }
    }

    private void LookBehindShelf()
    {
        if (Session.Dialogues.FindById(LongTable.TinDialogue, Session.SeenDialogues) is { } dialogue)
            _dialogueBox.Open(dialogue);
        else
            Session.Message = "Only dust and a towel left.";
    }

    private void BuildRoom()
    {
        if (!ArtStyle.TryAddPicture(this, "rooms/storage", new Vector2(0, 80)))
            DrawRoom();

        _boxLayer = new Node2D();
        AddChild(_boxLayer);
    }

    private void DrawRoom()
    {
        var room = new PixelCanvas();
        AddChild(room);

        room.Wall(0, 80, 1152, 440, "#94826c", "#68402b");
        room.BarePatch(220, 130, 110, 80).BarePatch(860, 170, 90, 90);
        room.Floor(0, 520, 1152, 40, "#875535");
        room.Door(105, 340, 80, 180, "#a66e43");

        foreach (var x in new[] { 290, 420, 550 })
        {
            room.Box(x, 256, 8, 264, "#797979").Box(x + 92, 256, 8, 264, "#797979");
            for (var y = 312; y <= 504; y += 64)
            {
                room.Box(x, y, 100, 10, "#9c9fa0");
                room.Carton(x + 12, y - 32, 36, 32).Box(x + 52, y - 24, 32, 24, y % 128 == 56 ? "#3b6e9e" : "#797979");
            }
        }

        room.Rect(676, 500, 168, 8, "#a07a50").Rect(684, 508, 16, 12, "#7a5a38")      // pallet
            .Rect(752, 508, 16, 12, "#7a5a38").Rect(820, 508, 16, 12, "#7a5a38");

        // Stairs up to the apartment: a few steps going up to the right.
        for (var i = 0; i < 7; i++)
        {
            var (x, y) = (932 + i * 32, 488 - i * 32);
            room.Rect(x, y, 1152 - x, 32, "#875535").Rect(x, y, 4, 32, "#68402b")
                .Rect(x - 4, y, 40, 8, "#a67c52").Rect(x, y + 8, 36, 4, "#68402b");
        }

        room.Lamp(480, 96, 520).Lamp(760, 96, 520);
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

            var box = new PixelCanvas { Position = position };
            box.Carton(0, 0, 46, 36);
            _boxLayer.AddChild(box);
        }
    }

    private string BuildHint()
    {
        var day = Session.Day;
        var boxes = Session.Workshop.Storage.Count;

        return day.IsOver ? "The day is over. Take the stairs up to go home."
            : LongTable.CanFindTin(Session.SeenDialogues) ? "Something fell down behind the shelves when you closed the door."
            : boxes > 0 ? "Press E at the deliveries to unpack."
            : day.NextCustomer is not null ? "Customers are waiting in the shop!"
            : "Nothing to unpack. Head to the shop.";
    }
}