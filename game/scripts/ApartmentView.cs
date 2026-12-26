using System.Linq;
using Godot;
using RepairGame.Core.Home;
using RepairGame.Core.Player;
using RepairGame.Core.Story;

/// <summary>
/// The flat above the shop. Each day starts and ends here:
/// sleep in the bed, read Dad's notebook, order parts from the computer,
/// and take the stairs down to the storage room.
/// </summary>
public partial class ApartmentView : RoomView
{
    private const float DoorX = 52f;
    private const float NotebookX = 432f;
    private const float ComputerX = 366f;
    private const float BedX = 696f;
    private const float GolfenX = 590f;
    private const float BalderX = 664f; // on the bed
    private const float BedTop = 250f;
    private const float EnvelopeX = 482f;
    private const float PhoneX = 296f;
    private const float MirrorX = 122f;
    private const string RingingPhone = "Ringing phone";
    private const float SecondsBetweenRings = 4f;

    // Dad's notes. One new page unlocks each day.
    private static readonly string[] NotebookPages =
    {
        "If you're reading this, the shop is yours now.\n\n" +
        "Be patient with the old phones, and with the old people who bring them in. " +
        "They're the ones who keep the lights on.\n\n- Dad",

        "Always unplug the battery before you touch anything else.\n\n" +
        "I learned that one the expensive way. Twice.",

        "Grandma Inga comes in every few weeks with the same phone.\n\n" +
        "Don't try to sell her a new one. Just fix it, and let her tell you about her grandchildren. " +
        "Best part of the week.",

        "Heat first, then pry. Slowly.\n\n" +
        "Patience is cheaper than a new screen.",

        "Order a few spare batteries and ports. They break more than anything else.\n\n" +
        "Bigger orders are cheaper too. The supplier likes regulars.",

        "The shop was never really about the money.\n\n" +
        "But check the cash box anyway."
    };

    private OrderPanel _orderPanel = null!;
    private DaySummaryPanel _summaryPanel = null!;
    private JournalPanel _journalPanel = null!;
    private MorningPanel _morningPanel = null!;
    private YearEndPanel _yearEndPanel = null!;
    private CharacterCreator _creator = null!;
    private PanelContainer _notebookPanel = null!;
    private Label _notebookTitle = null!;
    private Label _notebookText = null!;
    private Button _prevPageButton = null!;
    private Button _nextPageButton = null!;
    private RoomPicture _room = null!;
    private HomeFurniture _furniture = null!;
    private Node2D _phone = null!;
    private bool _isRinging;
    private float _ringTime;
    private int _page;

    private static int UnlockedPages => Mathf.Min(Session.DayNumber, NotebookPages.Length);

    protected override float MinX => 44f;
    protected override float MaxX => 744f;

    // Coming up the stairs puts you at the door; a new game or a new morning starts at the bed.
    protected override float StartX =>
        Session.ArrivalPoint is GameSession.FromStorage or GameSession.FromShop ? DoorX : BedX;

    public override void _Ready()
    {
        base._Ready();

        if (Session.DayNumber == 1)
            TryOpen("tutorial_intro");
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        _room.IsNight = Session.Day.IsOver;
        RingPhone((float)delta);

        if (Session.UnreadMorning is { } news && !Session.IsTransitioning && !IsPanelOpen)
        {
            Session.UnreadMorning = null;
            _morningPanel.Open(news);
        }
    }

    protected override void BuildInteractions()
    {
        _orderPanel = AddPanel(new OrderPanel { IsAtHome = true });
        _orderPanel.OrderPlaced += message => Session.Message = message;
        _orderPanel.FurnitureBought += type =>
        {
            _furniture.Refresh();
            AddFurnitureSpot(type);
        };

        BuildNotebookPanel();
        _journalPanel = AddPanel(new JournalPanel());
        _summaryPanel = AddPanel(new DaySummaryPanel());
        _summaryPanel.SleepPressed += FallAsleep;
        _morningPanel = AddPanel(new MorningPanel());
        _yearEndPanel = AddPanel(new YearEndPanel());
        _creator = AddPanel(new CharacterCreator { Position = new Vector2(14, 84) }); // beside the notices
        AddKeepsakes();

        AddInteraction("Stairs down", DoorX, () => Session.ChangeScene(GameSession.StorageScene, GameSession.FromApartment));
        AddInteraction("Dad's notebook", NotebookX, OpenNotebook);
        AddInteraction("Mirror", MirrorX, () => _creator.Open(Session.Workshop.Player, "Looks good", ChangeLook));
        AddInteraction("Computer", ComputerX, () => _orderPanel.Open(Session.Workshop, Session.Day));
        AddInteraction("Bed", BedX, GoToBed);

        if (Session.SeenDialogues.Contains(LongTable.TinDialogue))
            AddInteraction("The envelope", EnvelopeX, LookAtEnvelope);
        if (Session.Workshop.Golfen.HasMovedIn)
            AddInteraction("Golfen", GolfenX, () => PetCat(Session.Workshop.Golfen));
        if (Session.Workshop.Balder.HasMovedIn)
            AddInteraction("Balder", BedX - 56, () => PetCat(Session.Workshop.Balder));
        foreach (var type in Session.Workshop.Home.Owned)
            AddFurnitureSpot(type);
    }

    // Lights and rugs look nice by themselves. The rest is worth stopping for.
    private void AddFurnitureSpot(Furniture type)
    {
        var info = FurnitureCatalog.Get(type);
        if (info.Thoughts.Count > 0)
            AddInteraction(type == Furniture.Aquarium ? "Aquarium" : type == Furniture.Guitar ? "Guitar" : "Record player", HomeFurniture.StandAt(type),
                () => Session.Say(info.Thoughts[Session.DayNumber % info.Thoughts.Count]));
    }

    // --- Dad's calls ---

    // He rings until somebody answers, or until the player goes to sleep.
    private void RingPhone(float delta)
    {
        if (Session.IsPhoneRinging != _isRinging)
        {
            _isRinging = Session.IsPhoneRinging;
            _ringTime = 0;
            _phone.Rotation = 0;

            if (_isRinging)
                AddInteraction(RingingPhone, PhoneX, AnswerPhone);
            else
                RemoveInteraction(RingingPhone);
        }

        if (!_isRinging || IsPanelOpen || Session.IsTransitioning)
            return;

        if (_ringTime <= 0)
        {
            Session.Sounds.Play("phone_ring");
            _ringTime = SecondsBetweenRings;
        }

        _ringTime -= delta;
        var isShaking = _ringTime > SecondsBetweenRings - 0.8f;
        _phone.Rotation = isShaking ? Mathf.Sin(_ringTime * 50) * 0.12f : 0;
    }

    private void AnswerPhone()
    {
        if (Session.AnswerPhone() is { } call)
            Open(call);
    }

    // --- Actions ---

    private static void ChangeLook(PlayerProfile player)
    {
        if (player != Session.Workshop.Player)
            Session.Say("There. The same person, only better dressed.");
        Session.Workshop.Player = player;
    }

    private static void PetCat(Cat cat)
    {
        if (!cat.CanPet(Session.DayNumber))
        {
            Session.Say($"{cat.Name} opens one eye. That was enough for today.");
            return;
        }

        cat.Pet(Session.DayNumber);
        Session.Sounds.Play("purr");
        Session.Say(cat == Session.Workshop.Golfen
            ? "Golfen purrs like a broken fan. For once it doesn't need cleaning."
            : "Balder purrs so the whole bed hums. You are allowed to use what is left of it.");
    }

    private static void LookAtEnvelope() => Session.Say(LongTable.IsDone(Session.SeenDialogues)
        ? "\"Thursday.\" He asked you to wait for him. So you wait."
        : "The envelope from the cake tin. \"Thursday.\" The glue is old. It would be easy. You put it back.");

    private void GoToBed()
    {
        if (Session.Day.CanRest)
        {
            Session.RestUntilEvening();
            return;
        }

        if (!Session.Day.IsOver)
        {
            Session.Say(Session.Day.IsClosed
                ? "Not yet. Somebody is still waiting in the shop."
                : Session.Day.HasOpened
                ? "You're not tired yet. The shop downstairs is still open."
                : "You just got up! The shop needs opening first.");
            return;
        }

        _summaryPanel.Open();
    }

    private void FallAsleep()
    {
        // Whoever stayed in on the last evening of the year still gets to read how it went.
        if (YearEnd.IsTime(Session.Day, Session.SeenDialogues))
            _yearEndPanel.Open(Session.Sleep);
        else
            Session.Sleep();
    }

    private void AddKeepsakes()
    {
        if (Session.Workshop.Keepsakes.Count == 0)
            return;

        var panel = AddPanel(new PanelContainer { Position = new Vector2(276, 90), Visible = false });
        var scroll = UiFactory.CreateScrollText(600, 340, out var text);
        text.Text = KeepsakeShelf.Describe();
        UiFactory.CreatePanelContent(panel, "THINGS THAT CAN'T BE BOUGHT").AddChild(scroll);
        AddInteraction("Shelf of small things", KeepsakeShelf.StandAt, () => panel.Visible = true);
    }

    private void OpenNotebook()
    {
        // Open on the newest unread page, or the last page if everything has been read.
        _page = Mathf.Min(Session.NotebookPagesRead, UnlockedPages - 1);
        ShowPage();
        _notebookPanel.Visible = true;
    }

    private void ShowPage()
    {
        _notebookTitle.Text = $"Dad's notebook, page {_page + 1}/{UnlockedPages}";
        _notebookText.Text = NotebookPages[_page];
        _prevPageButton.Disabled = _page == 0;
        _nextPageButton.Disabled = _page >= UnlockedPages - 1;

        Session.NotebookPagesRead = Mathf.Max(Session.NotebookPagesRead, _page + 1);
    }

    private void TurnPage(int step)
    {
        _page = Mathf.Clamp(_page + step, 0, UnlockedPages - 1);
        ShowPage();
    }

    protected override string Hint
    {
        get
        {
            var day = Session.Day;

            return Session.IsPhoneRinging ? "The phone on the wall is ringing. It's Sunday, so you know who it is."
                : day.IsOver ? Session.Workshop.RepairShelf.Any(d => !d.Job.Device.IsWorking)
                    ? "It's late. Sleep, or go down and work a little more at the bench."
                    : Keys.Fill("It's late. Press {interact} at the bed to sleep.")
                : Session.NotebookPagesRead < UnlockedPages ? "Dad's notebook has a page you haven't read."
                : day.IsDayOff ? "Your day off! Go out, fix things in peace, or rest in bed until the evening."
                : !day.HasOpened ? "Take the stairs down and open the shop when you're ready."
                : day.NextCustomer is not null ? "Customers are waiting downstairs!"
                : "Take the stairs down to the shop.";
        }
    }

    // --- Building the scene ---

    protected override void BuildRoom()
    {
        _room = new RoomPicture("apartment", "apartment", glassLeft: 169);
        AddChild(_room);

        AddChild(new KeepsakeShelf());
        _furniture = new HomeFurniture();
        AddChild(_furniture);

        // On the wall between the bookcase and the desk, and it turns around its middle when it rings.
        _phone = new Node2D { Position = new Vector2(PhoneX, 170) };
        _phone.AddChild(new PixelCanvas()
            .Box(-12, -18, 24, 36, "#a34a3a").Inset(-7, -2, 14, 14, "#e8dcc8").Rect(-2, 3, 4, 4, "#a34a3a")
            .Box(-16, -22, 32, 10, "#7c3228"));
        AddChild(_phone);

        if (Session.Workshop.Golfen.HasMovedIn)
            AddChild(ParkView.CreateCat(Session.Workshop.Golfen, "sleeping", new Vector2(GolfenX, FloorY - 6)));
        if (Session.Workshop.Balder.HasMovedIn)
            AddChild(ParkView.CreateCat(Session.Workshop.Balder, "sleeping", new Vector2(BalderX, BedTop)));
    }

    private void BuildNotebookPanel()
    {
        _notebookPanel = AddPanel(new PanelContainer
        {
            Position = new Vector2(316, 110),
            CustomMinimumSize = new Vector2(520, 0),
            Visible = false
        });

        var margin = UiFactory.CreateMargin(24);
        _notebookPanel.AddChild(margin);

        var content = UiFactory.CreateColumn(16);
        margin.AddChild(content);

        _notebookTitle = UiFactory.CreateLabel(fontSize: 16);
        content.AddChild(_notebookTitle);

        _notebookText = UiFactory.CreateLabel(fontSize: 16);
        _notebookText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _notebookText.CustomMinimumSize = new Vector2(472, 160);
        content.AddChild(_notebookText);

        var buttons = UiFactory.CreateRow(12);
        content.AddChild(buttons);

        _prevPageButton = new Button { Text = "< Previous", FocusMode = Control.FocusModeEnum.None };
        _prevPageButton.Pressed += () => TurnPage(-1);
        buttons.AddChild(_prevPageButton);

        _nextPageButton = new Button { Text = "Next >", FocusMode = Control.FocusModeEnum.None };
        _nextPageButton.Pressed += () => TurnPage(1);
        buttons.AddChild(_nextPageButton);

        var tipsButton = new Button { Text = "Repair tips", FocusMode = Control.FocusModeEnum.None };
        tipsButton.Pressed += () =>
        {
            ClosePanels();
            _journalPanel.Open();
        };
        buttons.AddChild(tipsButton);

        var closeButton = new Button { FocusMode = Control.FocusModeEnum.None };
        Keys.Write(closeButton, "Close ({interact})");
        closeButton.Pressed += ClosePanels;
        buttons.AddChild(closeButton);
    }
}
