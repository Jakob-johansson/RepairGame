using Godot;
using RepairGame.Core.Story;

/// <summary>The storage room between the shop and the flat. Deliveries end up here, and so did a few other things.</summary>
public partial class StorageView : RoomView
{
    private const float DoorX = 52f;
    private const float ShelfX = 184f;
    private const float BoxX = 316f;
    private const float CatBoxX = 250f;
    private const float CatFloorY = 342f;
    private const float DeliveriesX = 480f;
    private const float StairsX = 624f;
    private const int MaxVisibleBoxes = 12;

    private StoragePanel _storagePanel = null!;
    private readonly Node2D _cats = new();
    private Node2D _boxLayer = null!;
    private int _shownBoxes = -1;

    protected override float MinX => 44f;
    protected override float MaxX => 644f;

    // Coming down from the apartment puts you at the stairs.
    protected override float StartX => Session.ArrivalPoint == GameSession.FromApartment ? StairsX : DoorX;

    private static bool HasForgottenBox =>
        Session.SeenDialogues.Contains(ForgottenBox.FoundDialogue) || ForgottenBox.CanFind(Session.DayNumber, Session.SeenDialogues);

    protected override void BuildInteractions()
    {
        _storagePanel = AddPanel(new StoragePanel { Position = new Vector2(260, 84) });
        _storagePanel.Unpacked += message =>
        {
            Session.Sounds.Play("box");
            Session.Message = message;
        };

        AddInteraction("Shop", DoorX, () => Session.ChangeScene(GameSession.ShopScene, GameSession.FromStorage));
        AddInteraction("Deliveries", DeliveriesX, () => _storagePanel.Open(Session.Workshop));
        AddInteraction("Stairs up (home)", StairsX, () => Session.ChangeScene(GameSession.ApartmentScene, GameSession.FromStorage));

        if (LongTable.CanFindTin(Session.SeenDialogues))
        {
            AddInteraction("Something behind the shelf", ShelfX, LookBehindShelf);
            Session.Sounds.Play("click");
        }

        if (HasForgottenBox)
            AddInteraction("Old wooden box", BoxX, OpenForgottenBox);

        AddCats(CatPlace.Storage, new Vector2(StairsX, CatFloorY), [new CatSpot(new Vector2(CatBoxX, CatFloorY - 9), CatBoxX, IsSoft: true)], front: _cats);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        RefreshBoxes();
    }

    private void LookBehindShelf()
    {
        if (!TryOpen(LongTable.TinDialogue))
            Session.Say("Only dust and a towel left.");
    }

    // --- The forgotten box ---

    private void OpenForgottenBox()
    {
        var seen = Session.SeenDialogues;

        if (!seen.Contains(ForgottenBox.FoundDialogue))
            TryOpen(ForgottenBox.FoundDialogue, TakeForgottenPhone);
        else if (Session.Workshop.ForgottenJob is { } job)
            Session.Say(job.IsDone
                ? $"{job.CustomerName}'s phone works. {ForgottenBox.DescribeOwner(job.CustomerName, Session.Day)}"
                : $"One at a time. {job.CustomerName}'s phone is on your bench.");
        else if (ForgottenBox.CanTake(Session.Workshop, seen))
            TakeForgottenPhone();
        else if (ForgottenBox.IsNewlyEmpty(seen))
            TryOpen(ForgottenBox.EmptyDialogue, () => ForgottenBox.Finish(Session.Workshop));
        else
            Session.Say("An empty box. It has never looked better.");
    }

    private void TakeForgottenPhone()
    {
        var job = ForgottenBox.Take(Session.Workshop, Session.SeenDialogues);
        Session.Sounds.Play("pick_up");
        TryOpen(ForgottenBox.TicketDialogue(job.CustomerName));
    }

    // --- Building the scene ---

    protected override void BuildRoom()
    {
        ArtStyle.AddRoom(this, "rooms/storage");

        if (HasForgottenBox)
            DrawForgottenBox();

        _boxLayer = new Node2D();
        AddChild(_boxLayer);
    }

    // Somebody has claimed an empty box. The cat is behind the front of it.
    protected override void BuildInFrontOfPlayer()
    {
        var hasCats = Session.Workshop.Golfen.HasMovedIn || Session.Workshop.Balder.HasMovedIn;
        var box = new PixelCanvas { Position = new Vector2(CatBoxX, CatFloorY), Visible = hasCats };
        AddChild(box);
        box.Box(-30, -26, 60, 24, "#7a4e2c").Rect(-26, -22, 52, 18, "#4a2e1c");
        AddChild(_cats);
        box = new PixelCanvas { Position = box.Position, Visible = hasCats };
        AddChild(box);
        box.Box(-30, -14, 60, 18, "#bb8350").Rect(-20, -8, 12, 6, "#e8dcc8");
    }

    // On top of the second rack.
    private void DrawForgottenBox()
    {
        var box = new PixelCanvas { Position = new Vector2(274, 66) };
        AddChild(box);
        box.Wood(0, 0, 84, 38, "#7a4a4a").Rect(6, 18, 72, 2, "#3a241a");
        box.Box(28, 10, 28, 18, "#e8dcc8").Rect(33, 16, 18, 2, "#6e6559").Rect(33, 20, 12, 2, "#6e6559");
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
            var position = new Vector2(408 + column * 48, 256 - row * 36);

            var box = new PixelCanvas { Position = position };
            box.Carton(0, 0, 46, 36);
            _boxLayer.AddChild(box);
        }
    }

    protected override string Hint
    {
        get
        {
            var day = Session.Day;

            return LongTable.CanFindTin(Session.SeenDialogues) ? "Something fell down behind the shelves when you closed the door."
                : ForgottenBox.CanFind(Session.DayNumber, Session.SeenDialogues) ? "There's an old box on the top shelf. Has it always been there?"
                : day.IsOver ? "The day is over. Take the stairs up to go home."
                : Session.Workshop.Storage.Count > 0 ? Keys.Fill("Press {interact} at the deliveries to unpack.")
                : day.NextCustomer is not null ? "Customers are waiting in the shop!"
                : "Nothing to unpack. Head to the shop.";
        }
    }
}
