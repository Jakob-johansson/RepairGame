using System.Linq;
using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>The notes on the notice board in town.</summary>
public partial class NoticePanel : PanelContainer
{
    private VBoxContainer _notes = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(700, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, "Notice board");
        _notes = new VBoxContainer();
        _notes.AddThemeConstantOverride("separation", 12);
        content.AddChild(_notes);
    }

    public void Open(int dayNumber)
    {
        UiFactory.Clear(_notes);

        var notices = NoticeBoard.ForDay(dayNumber).ToList();

        if (Errands.Current(GameSession.Instance.Workshop, dayNumber) is { } errand)
        {
            _notes.AddChild(CreateErrand(errand, dayNumber));

            // There is only room for so many notes.
            notices.RemoveAt(notices.Count - 1);
        }

        if (LongTable.IsAskingAround(GameSession.Instance.Workshop, GameSession.Instance.SeenDialogues))
        {
            _notes.AddChild(CreateLongTableNote(dayNumber));
            notices.RemoveAt(notices.Count - 1);
        }

        foreach (var notice in notices)
            _notes.AddChild(CreateNote(notice));

        Visible = true;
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
            session.Message = "\"The long table. After closing. Bring something broken.\" There. Now it's real.";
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
