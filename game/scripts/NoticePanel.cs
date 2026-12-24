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

        var board = new HBoxContainer();
        board.AddThemeConstantOverride("separation", 20);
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

        var notices = NoticeBoard.ForDay(dayNumber).ToList();

        // The big order needs a lot of space, so two of the others have to go.
        if (CreateOrder(dayNumber) is { } order)
        {
            Pin(order);
            notices.RemoveRange(0, Mathf.Min(2, notices.Count));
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

        foreach (var notice in notices)
            Pin(CreateNote(notice));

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
        var guests = LongTable.Guests(session.SeenDialogues);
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
            session.Announce("\"The long table. After closing. Bring something broken.\" There. Now it's real.");
            Open(dayNumber);
        };
        note.GetChild<VBoxContainer>(0).AddChild(button);
        return note;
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
