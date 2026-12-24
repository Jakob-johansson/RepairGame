using Godot;
using RepairGame.Core.Town;

/// <summary>The notes on the notice board in town.</summary>
public partial class NoticePanel : PanelContainer
{
    private VBoxContainer _notes = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(600, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, "Notice board");
        _notes = new VBoxContainer();
        _notes.AddThemeConstantOverride("separation", 12);
        content.AddChild(_notes);
    }

    public void Open(int dayNumber)
    {
        foreach (var child in _notes.GetChildren())
        {
            _notes.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var notice in NoticeBoard.ForDay(dayNumber))
            _notes.AddChild(CreateNote(notice));

        Visible = true;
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
