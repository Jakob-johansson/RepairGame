using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>The notes on the notice board in town.</summary>
public partial class NoticePanel : PanelContainer
{
    private static readonly string[] PinColors = ["#c8483e", "#3f78c8", "#d8a030", "#4f9a5a"];

    private readonly VBoxContainer[] _columns = [new(), new()];

    /// <summary>The pin at the top of a note. The note is a container, so the pin covers all of it and draws in the middle.</summary>
    private partial class NotePin : Control
    {
        private readonly Color _color;

        public NotePin() : this(Colors.White) { }
        public NotePin(Color color)
        {
            _color = color;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw()
        {
            var x = Mathf.Round(Size.X / 2);
            DrawRect(new Rect2(x - 4, -14, 12, 12), new Color(0, 0, 0, 0.25f));
            DrawRect(new Rect2(x - 6, -18, 12, 12), _color.Darkened(0.3f));
            DrawRect(new Rect2(x - 6, -18, 10, 10), _color);
            DrawRect(new Rect2(x - 4, -16, 4, 4), _color.Lightened(0.5f));
        }
    }

    public override void _Ready()
    {
        Visible = false;

        // Cork in a wooden frame.
        AddThemeStyleboxOverride("panel", Skins.CreateBox("#b98a58", 4, "#6a4c30", 8));
        Theme = Skins.Paper;
        var content = UiFactory.CreatePanelContent(this, "Notice board");

        var board = UiFactory.CreateRow(20);
        content.AddChild(board);
        foreach (var column in _columns)
        {
            column.CustomMinimumSize = new Vector2(400, 0);
            column.AddThemeConstantOverride("separation", 16);
            board.AddChild(column);
        }
    }

    /// <summary>The notes hang in two columns, every other one in each.</summary>
    private void Pin(PanelContainer note)
    {
        var count = _columns.Sum(column => column.GetChildCount());
        _columns[count % _columns.Length].AddChild(note);
        note.AddChild(new NotePin(new Color(PinColors[count % PinColors.Length])));
    }

    public void Open(int dayNumber)
    {
        foreach (var column in _columns)
            UiFactory.Clear(column);

        var notices = NoticeBoard.ForDay(dayNumber, GameSession.Instance.Workshop is { Golfen.HasMovedIn: true, Balder.HasMovedIn: true }).ToList();

        // The big order needs a lot of space, so two of the others have to go.
        if (CreateOrder(dayNumber) is { } order)
        {
            Pin(order);
            notices.RemoveRange(0, Mathf.Min(2, notices.Count));
        }

        if (GameSession.Instance.Day.BoardNote is { } request)
        {
            Pin(CreateRequest(request, dayNumber));
            if (notices.Count > 0)
                notices.RemoveAt(notices.Count - 1);
        }

        if (Errands.Current(GameSession.Instance.Workshop, dayNumber) is { } errand)
        {
            Pin(CreateErrand(errand, dayNumber));

            // There is only room for so many notes.
            if (notices.Count > 0)
                notices.RemoveAt(notices.Count - 1);
        }

        if (LongTable.IsAskingAround(GameSession.Instance.Workshop, GameSession.Instance.SeenDialogues))
        {
            Pin(CreateLongTableNote(dayNumber));
            if (notices.Count > 0)
                notices.RemoveAt(notices.Count - 1);
        }

        if (TownProjects.Current(GameSession.Instance.Workshop, dayNumber, GameSession.Instance.SeenDialogues) is { } project)
        {
            Pin(CreateJar(project, dayNumber));
            if (notices.Count > 0)
                notices.RemoveAt(notices.Count - 1);
        }

        foreach (var notice in notices)
            Pin(CreateNote(notice));

        BoardNews.MarkRead(GameSession.Instance.Day, GameSession.Instance.Workshop, GameSession.Instance.SeenDialogues);
        Visible = true;
    }

    /// <summary>This week's big order: the one the player has at home, or the one that hangs here.</summary>
    private PanelContainer? CreateOrder(int dayNumber)
    {
        var session = GameSession.Instance;
        if (session.Workshop.ActiveOrder is { } active)
        {
            var note = CreateNote(new Notice($"{active.Order.Title} ({active.Pay} kr)",
                $"{active.DoneCount} of {active.Jobs.Count} work. They need them back {Calendar.Describe(active.DueDay, dayNumber)}."));
            AddButton(note, "Hand them over", () => DeliverOrder(dayNumber), isDisabled: !session.Day.CanDeliverOrder);
            return note;
        }

        if (session.Day.OfferedOrder is not { } order)
            return null;

        var offer = CreateNote(new Notice($"{order.Title} ({session.Day.PayForOrder(order)} kr)",
            $"{order.Text}\n{order.Count} x {order.Model.Name}, back within {WeeklyOrders.DaysToFinish} days. - {order.Sender}"));
        AddButton(offer, "Carry them home", () =>
        {
            session.Day.TakeOrder(order);
            session.Sounds.Play("pick_up");
            session.Message = $"{order.Count} x {order.Model.Name}, in a box that is heavier than it looks. They are on your bench.";
            Open(dayNumber);
        });
        return offer;
    }

    /// <summary>A small job somewhere in town. The player tears the note off and takes it along.</summary>
    private PanelContainer CreateRequest(TownOffer offer, int dayNumber)
    {
        var session = GameSession.Instance;
        var note = CreateNote(new Notice($"{offer.Request.Title} ({offer.Pay} kr)", $"{offer.Request.Text} - {offer.Person}"));
        AddButton(note, session.Day.CanTakeTownJob ? "Tear off the note" : "You have promised enough", () =>
        {
            var job = session.Day.TakeBoardNote();
            session.Sounds.Play("page");
            session.Announce(job.IsLost
                ? $"The note is in your pocket. {job.Request.MeetAt.DescribeSearch()}. Keep your eyes on the ground."
                : $"The note is in your pocket. {job.Person} is waiting for you. {job.WhereIs(dayNumber).Describe()}.");
            Open(dayNumber);
        }, isDisabled: !session.Day.CanTakeTownJob);
        return note;
    }

    private void DeliverOrder(int dayNumber)
    {
        var session = GameSession.Instance;
        var order = session.Workshop.ActiveOrder!.Order;
        var pay = session.Day.DeliverOrder();
        session.Sounds.Play("pay");
        session.Message = $"+{pay} kr! {order.Thanks} You also got something for the shelf at home: {Keepsakes.Get(order.Keepsake).Name.ToLowerInvariant()}.";
        Open(dayNumber);
    }

    private static void AddButton(PanelContainer note, string text, System.Action run, bool isDisabled = false)
    {
        var button = new Button { Text = text, Disabled = isDisabled, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        button.Pressed += run;
        note.GetChild<VBoxContainer>(0).AddChild(button);
    }

    private PanelContainer CreateLongTableNote(int dayNumber)
    {
        var session = GameSession.Instance;
        var guests = LongTable.SaidYes(session.SeenDialogues);
        var note = CreateNote(new Notice("The long table", guests.Count == 0
            ? $"An empty spot on the board. It needs {LongTable.EnoughGuests} people who say yes first."
            : $"Coming: {string.Join(", ", guests)}, and Inga with the chairs."));

        if (!LongTable.CanPlan(session.Workshop, session.SeenDialogues))
            return note;

        var button = new Button
        {
            Text = session.Day.HasOpened ? "Put up the note: tomorrow evening!" : "Put up the note: tonight!",
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin
        };
        button.Pressed += () =>
        {
            LongTable.Plan(session.Workshop, session.Day, session.SeenDialogues);
            session.Sounds.Play("right");
            session.Announce("\"The long table. After closing. Bring something broken.\" There. Now the whole street will know.");
            Open(dayNumber);
        };
        note.GetChild<VBoxContainer>(0).AddChild(button);
        return note;
    }

    /// <summary>What the town is saving for. It's built during the night when there is enough.</summary>
    private PanelContainer CreateJar(TownProject project, int dayNumber)
    {
        var session = GameSession.Instance;
        var workshop = session.Workshop;
        var missing = TownProjects.Missing(workshop, project);
        var note = CreateNote(new Notice(project.Name, missing > 0 ? project.Text : "That's enough! They start tonight."));
        var column = note.GetChild<VBoxContainer>(0);
        column.AddChild(new MoneyJar { Collected = project.Cost - missing, Cost = project.Cost });
        if (missing == 0)
            return note;

        var row = UiFactory.CreateRow(8);
        column.AddChild(row);
        foreach (var amount in TownProjects.Gifts.Where(g => g < missing).Append(missing))
        {
            var button = new Button
            {
                Text = amount == missing ? $"The rest ({amount})" : $"{amount} kr",
                Disabled = !TownProjects.CanGive(workshop, project, amount),
                FocusMode = FocusModeEnum.None
            };
            button.Pressed += () =>
            {
                TownProjects.Give(workshop, project, amount);
                session.Sounds.Play("pay");
                if (TownProjects.Missing(workshop, project) == 0)
                    session.Announce("The jar is full! Somebody behind you starts to clap. They begin tonight.");
                Open(dayNumber);
            };
            row.AddChild(button);
        }

        return note;
    }

    /// <summary>A line that fills up like a thermometer, drawn with a pen on the note.</summary>
    private partial class MoneyJar : Control
    {
        public int Collected { get; init; }
        public int Cost { get; init; }

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(376, 36);
            MouseFilter = MouseFilterEnum.Ignore;
            var words = Skins.CreateText($"{Collected} of {Cost} kr", Skins.PaperInk);
            words.Position = new Vector2(0, 12);
            AddChild(words);
        }

        public override void _Draw()
        {
            var ink = new Color("#5a4632");
            DrawRect(new Rect2(2, 0, 372, 2), ink);
            DrawRect(new Rect2(2, 12, 372, 2), ink);
            DrawRect(new Rect2(0, 2, 2, 10), ink);
            DrawRect(new Rect2(374, 2, 2, 10), ink);

            // Crayon: every other pixel is a little lighter.
            var filled = (int)(368f * Collected / Cost) / 2;
            for (var x = 0; x < filled; x++)
                for (var y = 0; y < 4; y++)
                    DrawRect(new Rect2(4 + x * 2, 3 + y * 2, 2, 2), new Color((x + y) % 3 == 0 ? "#d8685a" : "#c8483e"));
        }
    }

    private PanelContainer CreateErrand(Errand errand, int dayNumber)
    {
        var note = CreateNote(new Notice($"{errand.Title} ({errand.Reward} kr)", $"{errand.Text} - {errand.Person}"));
        var column = note.GetChild<VBoxContainer>(0);
        var workshop = GameSession.Instance.Workshop;

        if (workshop.ActiveErrand is not null)
        {
            var status = UiFactory.CreateLabel(
                $"You said yes. When you have a working {errand.Model.Name}, {errand.Person} comes by the shop in the morning.");
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            status.AddThemeColorOverride("font_color", new Color("#2f6f9f"));
            column.AddChild(status);
            return note;
        }

        var button = new Button
        {
            Text = "I'll find one",
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin
        };
        button.Pressed += () =>
        {
            workshop.TakeErrand(errand);
            GameSession.Instance.Message = $"You promised {errand.Person} a {errand.Model.Name}. Try Sune, or the flea market.";
            Open(dayNumber);
        };
        column.AddChild(button);
        return note;
    }

    private static PanelContainer CreateNote(Notice notice)
    {
        var paper = new StyleBoxFlat { BgColor = new Color("#f0e2c2") };
        paper.SetContentMarginAll(12);

        var note = new PanelContainer();
        note.AddThemeStyleboxOverride("panel", paper);

        var column = new VBoxContainer();
        note.AddChild(column);

        var title = UiFactory.CreateLabel(notice.Title);
        title.AddThemeColorOverride("font_color", new Color("#a0432f"));
        column.AddChild(title);

        var text = UiFactory.CreateLabel(notice.Text);
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.AddThemeColorOverride("font_color", new Color("#3a2c22"));
        column.AddChild(text);

        return note;
    }
}
