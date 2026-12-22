using Godot;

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

	private static readonly Color DayWindow = new("#8ec5e8");
	private static readonly Color NightWindow = new("#1d2a4a");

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
	private ColorRect _window = null!;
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

		_dialogueBox = new DialogueBox();
		_hud.AddChild(_dialogueBox);

		_interactions = new[]
		{
			new Interaction("Stairs down", DoorX, () => Session.ChangeScene(GameSession.StorageScene, GameSession.FromApartment)),
			new Interaction("Dad's notebook", NotebookX, OpenNotebook),
			new Interaction("Computer", ComputerX, () => _orderPanel.Open(Session.Workshop, Session.Day)),
			new Interaction("Bed", BedX, GoToBed)
		};

		// Coming up the stairs puts you at the door; a new game or a new morning starts at the bed.
		var startX = Session.ArrivalPoint is GameSession.FromStorage or GameSession.FromShop ? DoorX : BedX;
		_player = new PlayerCharacter { Position = new Vector2(startX, FloorY) };
		AddChild(_player);

		if (Session.DayNumber == 1 && Session.Dialogues.FindById("tutorial_intro", Session.SeenDialogues) is { } intro)
			_dialogueBox.Open(intro);
	}

	public override void _Process(double delta)
	{
		if (IsPanelOpen || Session.IsTransitioning)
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

		_window.Color = Session.Day.IsOver ? NightWindow : DayWindow;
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
		else if (@event.IsActionPressed("cancel"))
		{
			ClosePanels();
			GetViewport().SetInputAsHandled();
		}
	}

	// --- Actions ---

	private void GoToBed()
	{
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

		return day.IsOver ? "It's late. Press E at the bed to sleep."
			: Session.NotebookPagesRead < UnlockedPages ? "Dad's notebook has a page you haven't read."
			: !day.HasOpened ? "Take the stairs down and open the shop when you're ready."
			: day.NextCustomer is not null ? "Customers are waiting downstairs!"
			: "Take the stairs down to the shop.";
	}

	// --- Building the scene ---

	private void BuildRoom()
	{
		AddRect(new Vector2(0, 80), new Vector2(1152, 440), new Color("#6b5a4a"));    // walls
		AddRect(new Vector2(0, 520), new Vector2(1152, 40), new Color("#4a3628"));    // floor
		AddRect(new Vector2(0, 500), new Vector2(1152, 20), new Color("#5a4636"));    // skirting board

		AddRect(new Vector2(100, 340), new Vector2(90, 180), new Color("#8a6a4a"));   // door to the stairs

		_window = UiFactory.CreateRect(new Vector2(500, 180), new Vector2(200, 130), DayWindow);
		AddChild(_window);
		AddRect(new Vector2(596, 180), new Vector2(8, 130), new Color("#4a3628"));    // window cross
		AddRect(new Vector2(500, 241), new Vector2(200, 8), new Color("#4a3628"));
		AddRect(new Vector2(490, 310), new Vector2(220, 10), new Color("#5a4636"));   // window sill

		AddRect(new Vector2(370, 440), new Vector2(110, 80), new Color("#7a5c3e"));   // small shelf
		AddRect(new Vector2(395, 425), new Vector2(40, 15), new Color("#c9a66b"));    // Dad's notebook

		AddRect(new Vector2(590, 460), new Vector2(110, 60), new Color("#5a4a3a"));   // computer desk
		AddRect(new Vector2(615, 420), new Vector2(50, 36), new Color("#2b2f3a"));    // monitor

		AddRect(new Vector2(840, 450), new Vector2(180, 70), new Color("#7d4e57"));   // bed
		AddRect(new Vector2(840, 430), new Vector2(50, 25), new Color("#e8dcc8"));    // pillow
		AddRect(new Vector2(1010, 400), new Vector2(14, 120), new Color("#5a4636"));  // headboard

		AddLabel("Stairs down", new Vector2(95, 315));
		AddLabel("Dad's notebook", new Vector2(360, 400));
		AddLabel("Computer", new Vector2(605, 395));
		AddLabel("Bed", new Vector2(910, 405));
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

	private void AddRect(Vector2 position, Vector2 size, Color color) =>
		AddChild(UiFactory.CreateRect(position, size, color));

	private void AddLabel(string text, Vector2 position)
	{
		var label = UiFactory.CreateLabel(text, 14);
		label.Position = position;
		AddChild(label);
	}
}
