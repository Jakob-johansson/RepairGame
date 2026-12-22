using System.Collections.Generic;
using Godot;
using RepairGame.Core.Story;

/// <summary>Dad's repair tips, one page per component. The clock stands still while you read.</summary>
public partial class JournalPanel : PanelContainer
{
    private readonly List<Button> _tabs = new();
    private Label _title = null!;
    private Label _text = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Position = new Vector2(176, 70);
        CustomMinimumSize = new Vector2(800, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, "DAD'S JOURNAL");

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 24);
        content.AddChild(row);

        var tabColumn = new VBoxContainer { CustomMinimumSize = new Vector2(130, 0) };
        tabColumn.AddThemeConstantOverride("separation", 6);
        row.AddChild(tabColumn);

        for (var i = 0; i < Session.Journal.Count; i++)
        {
            var index = i;
            var tab = new Button
            {
                Text = Session.Journal[i].Title,
                ToggleMode = true,
                FocusMode = FocusModeEnum.None
            };
            tab.Pressed += () => ShowPage(index);
            tabColumn.AddChild(tab);
            _tabs.Add(tab);
        }

        var page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", 12);
        row.AddChild(page);

        _title = UiFactory.CreateLabel();
        _title.AddThemeColorOverride("font_color", new Color("#e0a458"));
        page.AddChild(_title);

        // Tall enough for the longest page, so the panel doesn't change size between tabs.
        _text = UiFactory.CreateLabel();
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.CustomMinimumSize = new Vector2(0, 300);
        page.AddChild(_text);

        ShowPage(0);
    }

    public void Open()
    {
        Session.IsClockPaused = true;
        Visible = true;
    }

    public void Close()
    {
        if (!Visible)
            return;

        Session.IsClockPaused = false;
        Visible = false;
    }

    // Gets the keys before the room behind it, just like DialogueBox.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        if (@event.IsActionPressed("interact") || @event.IsActionPressed("cancel"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _ExitTree() => Close();

    private void ShowPage(int index)
    {
        if (Session.Journal.Count == 0)
            return;

        _title.Text = Session.Journal[index].Title;
        _text.Text = Session.Journal[index].Text;

        for (var i = 0; i < _tabs.Count; i++)
            _tabs[i].SetPressedNoSignal(i == index);
    }
}
