using System;
using System.Collections.Generic;
using Godot;
using RepairGame.Core.Story;

/// <summary>The end of the first year, a few pages to read. Used under the tree in town, and at the bed for those who stayed in.</summary>
public partial class YearEndPanel : PanelContainer
{
    private Label _title = null!;
    private Label _text = null!;
    private Button _next = null!;
    private IReadOnlyList<YearPage> _pages = [];
    private int _page;
    private Action? _onFinished;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Position = new Vector2(276, 120);
        CustomMinimumSize = new Vector2(600, 0);
        Visible = false;

        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 28);
        AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 16);
        margin.AddChild(content);

        _title = UiFactory.CreateLabel();
        _title.AddThemeColorOverride("font_color", new Color("#ffc870"));
        content.AddChild(_title);

        _text = UiFactory.CreateLabel();
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.CustomMinimumSize = new Vector2(544, 270);
        content.AddChild(_text);

        _next = new Button { FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        _next.Pressed += TurnPage;
        content.AddChild(_next);
    }

    /// <param name="onFinished">Runs after the last page.</param>
    public void Open(Action? onFinished = null)
    {
        _onFinished = onFinished;
        _pages = YearEnd.Pages(Session.Workshop, Session.SeenDialogues);
        _page = 0;
        Visible = true;
        ShowPage();
    }

    // Gets the keys before the room behind it. E turns the page, and Esc puts it away until later.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        if (@event.IsActionPressed("interact"))
            TurnPage();
        else if (@event.IsActionPressed("cancel"))
            Visible = false;
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    private void TurnPage()
    {
        _page++;
        if (_page < _pages.Count)
        {
            ShowPage();
            return;
        }

        Visible = false;
        YearEnd.Finish(Session.Workshop, Session.SeenDialogues);
        Session.Sounds.Play("purr");
        _onFinished?.Invoke();
    }

    private void ShowPage()
    {
        Session.Sounds.Play("talk");
        _title.Text = _pages[_page].Title;
        _text.Text = _pages[_page].Text;
        _next.Text = _page == _pages.Count - 1 ? "Close (E)" : $"Next (E)  {_page + 1}/{_pages.Count}";
    }
}
