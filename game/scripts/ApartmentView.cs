using System.Linq;
using Godot;
using RepairGame.Core.Story;

/// <summary>
/// The flat above the shop. Each day starts and ends here:
/// sleep in the bed, read Dad's notebook, order parts from the computer,
/// and take the stairs down to the storage room.
/// </summary>
public partial class ApartmentView : Node2D
{
	private const float FloorY = 520f;
	private const float PlayerMinX = 120f;
	private const float PlayerMaxX = 1040f;
	private const float DoorX = 145f;
	private const float NotebookX = 420f;
	private const float ComputerX = 640f;
	private const float BedX = 920f;
	private const float CatX = 760f;
	private const float EnvelopeX = 505f;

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

	private PlayerCharacter _player = null!;
	private GameHud _hud = null!;
	private OrderPanel _orderPanel = null!;
	private JournalPanel _journalPanel = null!;
	private DialogueBox _dialogueBox = null!;
	private PanelContainer _notebookPanel = null!;
	private Label _notebookTitle = null!;
	private Label _notebookText = null!;
	private Button _prevPageButton = null!;
	private Button _nextPageButton = null!;
	private RoomWindow _window = null!;
	private Interaction[] _interactions = null!;
	private int _page;

	private static GameSession Session => GameSession.Instance;

	private static int UnlockedPages => Mathf.Min(Session.DayNumber, NotebookPages.Length);

	private bool IsPanelOpen => _orderPanel.Visible || _notebookPanel.Visible
		|| _journalPanel.Visible || _dialogueBox.Visible;

	public override void _Ready()
	{
		BuildRoom();

		_hud = new GameHud();
		AddChild(_hud);

		_orderPanel = new OrderPanel
		{
			Position = new Vector2(236, 60),
			CustomMinimumSize = new Vector2(680, 0)
		};
		_orderPanel.OrderPlaced += message => Session.Message = message;
		_hud.AddChild(_orderPanel);

		BuildNotebookPanel();

		_journalPanel = new JournalPanel();
		_hud.AddChild(_journalPanel);

		_dialogueBox = new DialogueBox { AtTop = true };
		_hud.AddChild(_dialogueBox);

		_interactions = new[]
		{
			new Interaction("Stairs down", DoorX, () => Session.ChangeScene(GameSession.StorageScene, GameSession.FromApartment)),
			new Interaction("Dad's notebook", NotebookX, OpenNotebook),
			new Interaction("Computer", ComputerX, () => _orderPanel.Open(Session.Workshop, Session.Day)),
			new Interaction("Bed", BedX, GoToBed)
		};
		if (Session.SeenDialogues.Contains(LongTable.TinDialogue))
			_interactions = [.. _interactions, new Interaction("The envelope", EnvelopeX, LookAtEnvelope)];
		if (Session.Workshop.Biscuit.HasMovedIn)
			_interactions = [.. _interactions, new Interaction("Biscuit", CatX - 40, PetCat)];

		// Coming up the stairs puts you at the door; a new game or a new morning starts at the bed.
		var startX = Session.ArrivalPoint is GameSession.FromStorage or GameSession.FromShop ? DoorX : BedX;
		_player = new PlayerCharacter { Position = new Vector2(startX, FloorY) };
		AddChild(_player);
		AddChild(new RoomMood());

		if (Session.DayNumber == 1 && Session.Dialogues.FindById("tutorial_intro", Session.SeenDialogues) is { } intro)
			_dialogueBox.Open(intro);
	}

	public override void _Process(double delta)
	{
		if (IsPanelOpen || Session.IsTransitioning)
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

		_window.IsNight = Session.Day.IsOver;
		_hud.Refresh(BuildHint());
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (Session.IsTransitioning)
			return;

		if (@event.IsActionPressed("interact"))
		{
			if (IsPanelOpen)
				ClosePanels();
			else
				Interaction.Nearest(_interactions, _player.Position.X)?.Run();

			GetViewport().SetInputAsHandled();
		}
		else if (IsPanelOpen && @event.IsActionPressed("cancel"))
		{
			ClosePanels();
			GetViewport().SetInputAsHandled();
		}
	}

	// --- Actions ---

	private static void PetCat()
	{
		var cat = Session.Workshop.Biscuit;

		if (!cat.CanPet(Session.DayNumber))
		{
			Session.Message = "Biscuit opens one eye. That was enough for today.";
			return;
		}

		cat.Pet(Session.DayNumber);
		Session.Sounds.Play("purr");
		Session.Message = "Biscuit purrs like a broken fan. For once it doesn't need cleaning.";
	}

	private static void LookAtEnvelope() => Session.Message = LongTable.IsDone(Session.SeenDialogues)
		? "\"Thursday.\" He asked you to wait for him. So you wait."
		: "The envelope from the cake tin. \"Thursday.\" The glue is old. It would be easy. You put it back.";

	private void GoToBed()
	{
		if (Session.Day.CanRest)
		{
			Session.RestUntilEvening();
			return;
		}

		if (!Session.Day.IsOver)
		{
			Session.Message = Session.Day.HasOpened
				? "You're not tired yet. The shop downstairs is still open."
				: "You just got up! The shop needs opening first.";
			return;
		}

		Session.Sleep();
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

	private void ClosePanels()
	{
		_orderPanel.Visible = false;
		_notebookPanel.Visible = false;
	}

	private string BuildHint()
	{
		var day = Session.Day;

		return day.IsOver ? Session.Workshop.RepairShelf.Any(d => !d.Job.Device.IsWorking)
				? "It's late. Sleep, or go down and work a little more at the bench."
				: "It's late. Press E at the bed to sleep."
			: Session.NotebookPagesRead < UnlockedPages ? "Dad's notebook has a page you haven't read."
			: day.IsDayOff ? "Your day off! Go out, fix things in peace, or rest in bed until the evening."
			: !day.HasOpened ? "Take the stairs down and open the shop when you're ready."
			: day.NextCustomer is not null ? "Customers are waiting downstairs!"
			: "Take the stairs down to the shop.";
	}

	// --- Building the scene ---

	private void BuildRoom()
	{
		var hasPicture = ArtStyle.TryAddPicture(this, "rooms/apartment", new Vector2(0, 80));
		if (!hasPicture)
			DrawRoom();

		_window = new RoomWindow(new Vector2(500, 180), new Vector2(200, 128));
		AddChild(_window);

		if (!hasPicture)
		{
			var lamps = new PixelCanvas();
			AddChild(lamps);
			lamps.Lamp(430, 96, 520).Lamp(890, 96, 520);
		}

		if (Session.Workshop.Biscuit.HasMovedIn)
			AddChild(ParkView.CreateCat("biscuit_sleeping", new Vector2(CatX, FloorY + 8)));
	}

	private void DrawRoom()
	{
		var room = new PixelCanvas();
		AddChild(room);

		room.Wall(0, 80, 1152, 440, "#b79f80", "#875535");
		room.Floor(0, 520, 1152, 40, "#a66e43");
		room.Door(105, 340, 80, 180, "#a66e43");

		room.BarePatch(30, 150, 90, 70).BarePatch(1040, 220, 96, 72);
		room.Picture(270, 210, 80, 60);
		room.Picture(790, 220, 64, 48);
		room.Plant(300, 520);

		// The little shelf with Dad's notebook on top.
		room.Wood(368, 440, 116, 80, "#a66e43").Inset(378, 452, 96, 28, "#4a3025").Inset(378, 486, 96, 28, "#4a3025");
		foreach (var (x, color) in new[] { (384, "#a00a0a"), (394, "#196f0d"), (404, "#a67c09"), (420, "#3b6e9e"), (430, "#6d4a72") })
			room.Box(x, 456, 10, 24, color);
		room.Box(400, 424, 48, 16, "#c9a66b").Rect(408, 428, 32, 4, "#f0e2c2");

		// The computer desk.
		room.Wood(596, 468, 100, 52, "#875535").Wood(588, 460, 116, 12, "#a66e43");
		room.Computer(618, 406).Box(680, 444, 14, 16, "#e8dcc8");

		// The bed.
		room.Wood(1012, 396, 20, 124, "#875535").Wood(824, 440, 16, 80, "#875535");
		room.Wood(836, 476, 180, 32, "#a66e43").Box(836, 452, 180, 28, "#e8dcc8");
		room.Box(836, 448, 124, 40, "#305e8a").Rect(852, 460, 8, 8, "#6296c4").Rect(884, 468, 8, 8, "#6296c4").Rect(916, 460, 8, 8, "#6296c4");
		room.Box(964, 436, 48, 24, "#f5ecdc");
	}

	private void BuildNotebookPanel()
	{
		_notebookPanel = new PanelContainer
		{
			Position = new Vector2(316, 110),
			CustomMinimumSize = new Vector2(520, 0),
			Visible = false
		};
		_hud.AddChild(_notebookPanel);

		var margin = new MarginContainer();
		foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
			margin.AddThemeConstantOverride(side, 24);
		_notebookPanel.AddChild(margin);

		var content = new VBoxContainer();
		content.AddThemeConstantOverride("separation", 16);
		margin.AddChild(content);

		_notebookTitle = UiFactory.CreateLabel(fontSize: 16);
		content.AddChild(_notebookTitle);

		_notebookText = UiFactory.CreateLabel(fontSize: 16);
		_notebookText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_notebookText.CustomMinimumSize = new Vector2(472, 160);
		content.AddChild(_notebookText);

		var buttons = new HBoxContainer();
		buttons.AddThemeConstantOverride("separation", 12);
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

		var closeButton = new Button { Text = "Close (E)", FocusMode = Control.FocusModeEnum.None };
		closeButton.Pressed += ClosePanels;
		buttons.AddChild(closeButton);
	}
}
