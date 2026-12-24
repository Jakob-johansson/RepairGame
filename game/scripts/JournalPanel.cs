using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Repairs;
using RepairGame.Core.Story;

/// <summary>
/// Dad's journal as an open book: his repair tips, one spread per component, and the player's own pages, the diary
/// and the repair log. The bookmarks on the side choose what to read. The clock stands still while you read.
/// </summary>
public partial class JournalPanel : Control
{
    private static readonly Vector2 BookSize = new(620, 400);
    private static readonly Vector2 PageText = new(258, 300);
    private const float BookLeft = 114f;
    private const float TextTop = 58f;
    private const float BookmarkHeight = 25f;
    private const int BookmarkMargin = 6;
    private const float LineHeight = 24f;

    private static readonly Color Ink = new("#3a2a20");
    private static readonly Color RedInk = new("#9a3b2a");

    // Dad's bookmarks and the player's own.
    private static readonly Color Bookmark = new("#c98a4b");
    private static readonly Color OwnBookmark = new("#6f93b8");

    private readonly List<Button> _tabs = new();
    private Label _title = null!;
    private Label _leftPage = null!;
    private Label _rightPage = null!;
    private Label _pageNumber = null!;
    private Button _diaryButton = null!;
    private Button _logButton = null!;
    private Button _backButton = null!;
    private Button _forwardButton = null!;

    /// <summary>What is written on each page. Two of them are open at a time.</summary>
    private List<string> _pages = new();
    private int _spread;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Size = new Vector2(BookLeft + BookSize.X, BookSize.Y);
        Position = new Vector2(Mathf.Floor((1152 - Size.X) / 2), 116);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;

        for (var i = 0; i < Session.Journal.Count; i++)
        {
            var index = i;
            _tabs.Add(AddBookmark(Session.Journal[i].Title, Bookmark, () => ShowPage(index)));
        }

        _diaryButton = AddBookmark("Diary", OwnBookmark, ShowDiary);
        _logButton = AddBookmark("Repairs", OwnBookmark, ShowLog);
        PlaceBookmarks();

        // On top of the bookmarks, so they stick out from under the cover.
        AddChild(DrawBook());

        var left = BookLeft + 34;
        var right = BookLeft + BookSize.X / 2 + 20;
        _title = AddText(new Vector2(left, 22), RedInk);
        _leftPage = AddText(new Vector2(left, TextTop), Ink);
        _rightPage = AddText(new Vector2(right, TextTop), Ink);
        _pageNumber = AddText(new Vector2(right, 22), new Color("#9a8468"));
        _pageNumber.Size = new Vector2(PageText.X, 0);
        _pageNumber.HorizontalAlignment = HorizontalAlignment.Right;

        var closeHint = AddText(new Vector2(left, BookSize.Y - 42), new Color("#9a8468"));
        closeHint.Text = "E / Esc to close";
        _backButton = AddTurnButton("<", new Vector2(right + PageText.X - 76, BookSize.Y - 46), -1);
        _forwardButton = AddTurnButton(">", new Vector2(right + PageText.X - 34, BookSize.Y - 46), 1);

        ShowPage(0);
    }

    public void Open()
    {
        Session.IsClockPaused = true;
        Visible = true;

        // The player's own pages have changed since last time, and the tips depend on how you repair.
        if (_diaryButton.ButtonPressed)
            ShowDiary();
        else if (_logButton.ButtonPressed)
            ShowLog();
        else
            ShowPage(Mathf.Max(0, _tabs.FindIndex(tab => tab.ButtonPressed)));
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

    // --- Building ---

    private static PixelCanvas DrawBook()
    {
        var book = new PixelCanvas { Position = new Vector2(BookLeft, 0) };
        var (width, height) = (BookSize.X, BookSize.Y);
        var middle = width / 2;
        var paper = new Color("#efe2c4");

        // The leather cover, and the edges of all the pages below the open ones.
        book.Box(0, 0, width, height, "#6b3f3a");
        for (var i = 0; i < 3; i++)
            book.Rect(10 + i * 2, 10 + i, width - 20 - i * 4, height - 18 - i * 3, paper.Darkened(0.3f - i * 0.09f));

        book.Rect(16, 12, width - 32, height - 28, paper);

        // Faint lines to write on, and the shadow where the pages meet.
        for (var y = TextTop + LineHeight; y <= TextTop + PageText.Y; y += LineHeight)
        {
            book.Rect(30, y, middle - 50, 2, paper.Darkened(0.07f));
            book.Rect(middle + 20, y, middle - 50, 2, paper.Darkened(0.07f));
        }

        for (var i = 0; i < 6; i++)
        {
            var shadow = paper.Darkened(0.26f - i * 0.04f);
            book.Rect(middle - 2 - i * 2, 12, 2, height - 28, shadow);
            book.Rect(middle + i * 2, 12, 2, height - 28, shadow);
        }

        return book;
    }

    private Label AddText(Vector2 position, Color color)
    {
        var label = UiFactory.CreateLabel();
        label.Position = position;
        label.MouseFilter = MouseFilterEnum.Ignore;
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("line_spacing", 0);
        AddChild(label);
        return label;
    }

    private Button AddBookmark(string text, Color color, System.Action show)
    {
        var button = new Button
        {
            Text = text,
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left,
            ClipText = true
        };
        AddStyles(button, color, BookmarkMargin);
        button.Pressed += () =>
        {
            Session.Sounds.Play("click");
            show();
        };
        AddChild(button);
        return button;
    }

    private Button AddTurnButton(string text, Vector2 position, int step)
    {
        var button = new Button { Text = text, Position = position, Size = new Vector2(34, 28), FocusMode = FocusModeEnum.None };
        AddStyles(button, new Color("#d8c49a"), 10);
        button.Pressed += () =>
        {
            Session.Sounds.Play("click");
            _spread += step;
            ShowSpread();
        };
        AddChild(button);
        return button;
    }

    private static void AddStyles(Button button, Color color, int margin)
    {
        foreach (var (state, fill) in new[]
                 {
                     ("normal", color), ("hover", color.Lightened(0.2f)), ("pressed", color.Lightened(0.35f)),
                     ("hover_pressed", color.Lightened(0.35f)), ("disabled", new Color(color, 0.35f))
                 })
        {
            var box = new StyleBoxFlat { BgColor = fill, BorderColor = color.Darkened(0.5f) };
            box.SetBorderWidthAll(2);
            box.ContentMarginLeft = margin;
            box.ContentMarginRight = margin == BookmarkMargin ? 0 : margin;
            button.AddThemeStyleboxOverride(state, box);
        }

        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
            button.AddThemeColorOverride(state, Ink);
        button.AddThemeColorOverride("font_disabled_color", new Color(Ink, 0.3f));
    }

    /// <summary>The chosen one is pulled out a bit further.</summary>
    private void PlaceBookmarks()
    {
        var top = 14f;
        foreach (var button in _tabs.Append(_diaryButton).Append(_logButton))
        {
            var left = button.ButtonPressed ? 0 : 8;
            button.Position = new Vector2(left, top);
            button.Size = new Vector2(BookLeft + 6 - left, BookmarkHeight);
            top += BookmarkHeight + 1;
        }
    }

    // --- Reading ---

    private void ShowPage(int index)
    {
        if (Session.Journal.Count == 0)
            return;

        Show(Session.Journal[index].Title, Session.Journal[index].TextFor(GameSettings.IsHandsOn), _tabs[index]);
    }

    private void ShowDiary()
    {
        // The newest day first.
        var days = Session.Workshop.Diary.Entries.Reverse()
            .Select(e => $"Day {e.Day}, {Calendar.WeekdayOf(e.Day)}. {e.Text}");
        Show("My diary", string.Join("\n\n", days.DefaultIfEmpty("Nothing yet. It writes itself every night when you go to bed.")), _diaryButton);
    }

    private void ShowLog() =>
        Show("My repairs", string.Join("\n\n", RepairLog.Lines(Session.Workshop).DefaultIfEmpty("Nothing yet. Every part you learn to know ends up here.")), _logButton);

    private void Show(string title, string text, Button tab)
    {
        _title.Text = title;
        _pages = SplitIntoPages(text);
        _spread = 0;
        ShowSpread();

        foreach (var button in _tabs.Append(_diaryButton).Append(_logButton))
            button.SetPressedNoSignal(button == tab);
        PlaceBookmarks();
    }

    private void ShowSpread()
    {
        var count = (_pages.Count + 1) / 2;
        _leftPage.Text = _pages.ElementAtOrDefault(_spread * 2) ?? "";
        _rightPage.Text = _pages.ElementAtOrDefault(_spread * 2 + 1) ?? "";
        _pageNumber.Text = count > 1 ? $"{_spread + 1} / {count}" : "";
        _backButton.Visible = _forwardButton.Visible = count > 1;
        _backButton.Disabled = _spread == 0;
        _forwardButton.Disabled = _spread >= count - 1;
    }

    /// <summary>Breaks the text into lines, and starts a new page when one is full.</summary>
    private List<string> SplitIntoPages(string text)
    {
        var font = _leftPage.GetThemeFont("font");
        var fontSize = _leftPage.GetThemeFontSize("font_size");
        var linesPerPage = (int)(PageText.Y / font.GetHeight(fontSize));
        var pages = new List<string>();
        var page = new List<string>();

        void Finish()
        {
            pages.Add(string.Join("\n", page));
            page.Clear();
        }

        void Write(string line)
        {
            if (page.Count == linesPerPage)
                Finish();
            if (line != "" || page.Count > 0) // no empty line at the top of a page
                page.Add(line);
        }

        foreach (var paragraph in text.Split('\n'))
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in paragraph.Split(' '))
            {
                var longer = line == "" ? word : $"{line} {word}";
                if (line != "" && font.GetStringSize(longer, HorizontalAlignment.Left, -1, fontSize).X > PageText.X)
                {
                    lines.Add(line);
                    longer = word;
                }

                line = longer;
            }

            lines.Add(line);

            // A short paragraph is kept together on the next page.
            if (page.Count + lines.Count > linesPerPage && lines.Count <= linesPerPage / 2)
                Finish();
            lines.ForEach(Write);
        }

        Finish();
        return pages;
    }
}
