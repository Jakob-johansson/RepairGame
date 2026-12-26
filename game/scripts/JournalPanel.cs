using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Repairs;

/// <summary>
/// Dad's journal as an open book: his repair tips, one spread per component, and the player's own pages, the diary
/// and the repair log. The bookmarks on both sides choose what to read. The clock stands still while you read.
/// At the bench it's folded to one small page, which can lie next to the device while the player works. Both can be dragged around.
/// </summary>
public partial class JournalPanel : Control
{
    private static readonly Vector2 BookSize = new(620, 400);
    private static readonly Vector2 PageText = new(258, 300);
    private static readonly Vector2 FoldedSize = new(302, 348);
    private const float FoldedTextHeight = 240;
    private static readonly Rect2 Desk = new(0, 64, 1152, 584);
    private const float BookLeft = 142f;
    private const float TextTop = 58f;
    private const float BookmarkHeight = 24f;
    private const int BookmarksPerSide = 15;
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

    // Where the player left it, and what was on it. Kept when they walk away from the bench and come back.
    private static bool _wantsFolded = true;
    private static Vector2 _foldedAt = new(6, 112);
    private static Vector2? _openAt;
    private static int _lastTopic;

    private PixelCanvas _book = null!;
    private Label _closeHint = null!;
    private Button _foldButton = null!;
    private Button _closeButton = null!;
    private Vector2? _grabbedAt;
    private bool _isReading;

    /// <summary>True at the bench, where the book can be folded and the player can work next to it.</summary>
    public bool IsAtBench { get; init; }

    private bool IsFolded => IsAtBench && _wantsFolded;
    private int PagesShown => IsFolded ? 1 : 2;
    private Rect2 Book => IsFolded ? new Rect2(Vector2.Zero, FoldedSize) : new Rect2(new Vector2(BookLeft, 0), BookSize);
    private IEnumerable<Button> Bookmarks => _tabs.Append(_diaryButton).Append(_logButton);

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.Move;
        Visible = false;

        for (var i = 0; i < Session.Journal.Count; i++)
        {
            var index = i;
            _tabs.Add(AddBookmark(Session.Journal[i].Title, Bookmark, () => ShowTopic(index)));
        }

        _diaryButton = AddBookmark("Diary", OwnBookmark, ShowDiary);
        _logButton = AddBookmark("Repairs", OwnBookmark, ShowLog);

        // On top of the bookmarks, so they stick out from under the cover.
        AddChild(_book = new PixelCanvas());

        _title = AddText(RedInk);
        _leftPage = Language.KeepAsWritten(AddText(Ink)); // already in the right language
        _rightPage = Language.KeepAsWritten(AddText(Ink));
        _pageNumber = AddText(new Color("#9a8468"));
        _pageNumber.Size = new Vector2(PageText.X, 0);
        _pageNumber.HorizontalAlignment = HorizontalAlignment.Right;

        _closeHint = AddText(new Color("#9a8468"));
        Keys.Write(_closeHint, "{interact} / {cancel} to close");
        _backButton = AddPaperButton("<", () => Turn(-1));
        _forwardButton = AddPaperButton(">", () => Turn(1));
        _foldButton = AddPaperButton("", Fold);
        _closeButton = AddPaperButton("x", Close);

        LayOut();
        ShowTopic(Mathf.Clamp(_lastTopic, 0, Mathf.Max(0, _tabs.Count - 1)));
    }

    /// <summary>Everything has one place in the open book, and another on the folded page.</summary>
    private void LayOut()
    {
        Size = IsFolded ? FoldedSize : new Vector2(BookLeft * 2 + BookSize.X, BookSize.Y);
        MoveTo(IsFolded ? _foldedAt : _openAt ?? new Vector2(Mathf.Floor((1152 - Size.X) / 2), 116));

        _book.Clear();
        _book.Position = Book.Position;
        if (IsFolded)
            DrawFolded(_book);
        else
            DrawBook(_book);

        var left = IsFolded ? 24 : BookLeft + 34;
        var right = BookLeft + BookSize.X / 2 + 20;
        var bottom = Size.Y - 46;
        _title.Position = new Vector2(left, IsFolded ? 18 : 22);
        _leftPage.Position = new Vector2(left, TextTop);
        _rightPage.Position = new Vector2(right, TextTop);
        _pageNumber.Position = IsFolded ? new Vector2(left - 40, 18) : new Vector2(right, 22);
        _closeHint.Position = new Vector2(left, bottom + 4);

        _foldButton.Text = IsFolded ? "Whole book" : "Fold it";
        _foldButton.Position = new Vector2(IsFolded ? left - 4 : right, bottom);
        _foldButton.Size = new Vector2(IsFolded ? 150 : 110, 28);
        _backButton.Position = new Vector2(IsFolded ? left + 176 : right + PageText.X - 76, bottom);
        _forwardButton.Position = _backButton.Position + new Vector2(42, 0);
        _closeButton.Position = new Vector2(Size.X - 48, 14);

        _foldButton.Visible = IsAtBench;
        _closeButton.Visible = IsFolded;
        _closeHint.Visible = _rightPage.Visible = !IsFolded;
        foreach (var bookmark in Bookmarks)
            bookmark.Visible = !IsFolded;
        PlaceBookmarks();
    }

    private void Fold()
    {
        _wantsFolded = !_wantsFolded;
        Session.Sounds.Play("page");
        LayOut();
        ShowAgain();
    }

    public void Open()
    {
        Session.IsClockPaused = _isReading = true;
        Visible = true;
        ShowAgain();
    }

    /// <summary>Straight to one of Dad's pages.</summary>
    public void OpenAt(string title)
    {
        Open();
        if (Session.Journal.ToList().FindIndex(page => page.Title == title) is >= 0 and var topic)
            ShowTopic(topic);
    }

    // The player's own pages have changed since last time, and the tips depend on how you repair.
    private void ShowAgain()
    {
        if (_diaryButton.ButtonPressed)
            ShowDiary();
        else if (_logButton.ButtonPressed)
            ShowLog();
        else
            ShowTopic(Topic);
    }

    public void Close()
    {
        if (!Visible)
            return;

        StopReading();
        _grabbedAt = null;
        Visible = false;
    }

    private void StopReading()
    {
        if (_isReading)
            Session.IsClockPaused = _isReading = false;
    }

    // --- Next to the work ---

    // The clock stands still as long as the player only reads. Whoever touches something on the bench is working again.
    public override void _Input(InputEvent @event)
    {
        if (!Visible || !IsAtBench || !_isReading)
            return;

        if (Keys.FindTool(@event) is not null || @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click && !IsOnBook(click.GlobalPosition))
            StopReading();
    }

    private bool IsOnBook(Vector2 at) =>
        Book.HasPoint(at - GlobalPosition) || Bookmarks.Any(b => b.Visible && b.GetGlobalRect().HasPoint(at));

    // The empty corners below the bookmarks are not a part of the book.
    public override bool _HasPoint(Vector2 point) => Book.HasPoint(point);

    // Takes hold of the paper anywhere, and pulls it over the desk.
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _grabbedAt = button.Pressed ? button.Position : null;
            AcceptEvent();
        }
        else if (@event is InputEventMouseMotion motion && _grabbedAt is { } grabbed)
        {
            MoveTo(Position + motion.Position - grabbed);
            AcceptEvent();
        }
    }

    private void MoveTo(Vector2 corner)
    {
        Position = corner.Clamp(Desk.Position, Desk.End - Size).Round();
        if (IsFolded)
            _foldedAt = Position;
        else if (IsAtBench)
            _openAt = Position;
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

    private static readonly Color Paper = new("#efe2c4");

    /// <summary>One page, with the rest of the book folded in behind it.</summary>
    private static void DrawFolded(PixelCanvas book)
    {
        var (width, height) = (FoldedSize.X, FoldedSize.Y);
        book.Rect(6, 6, width, height, new Color(0, 0, 0, 0.3f)).Box(0, 0, width, height, "#6b3f3a");
        book.Rect(8, 8, width - 14, height - 14, Paper.Darkened(0.24f)).Rect(8, 8, width - 18, height - 18, Paper);
        for (var y = TextTop + LineHeight; y <= TextTop + FoldedTextHeight; y += LineHeight)
            book.Rect(20, y, width - 44, 2, Paper.Darkened(0.07f));
        for (var i = 0; i < 5; i++)
            book.Rect(8 + i * 2, 8, 2, height - 18, Paper.Darkened(0.24f - i * 0.045f));
    }

    private static void DrawBook(PixelCanvas book)
    {
        var (width, height) = (BookSize.X, BookSize.Y);
        var middle = width / 2;
        var paper = Paper;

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
    }

    private Label AddText(Color color)
    {
        var label = UiFactory.CreateLabel();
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
            ClipText = true
        };
        AddStyles(button, color, BookmarkMargin);
        button.Pressed += () =>
        {
            Session.Sounds.Play("page");
            show();
        };
        AddChild(button);
        return button;
    }

    private Button AddPaperButton(string text, System.Action onPressed)
    {
        var button = new Button { Text = text, Size = new Vector2(34, 28), FocusMode = FocusModeEnum.None };
        AddStyles(button, new Color("#d8c49a"), 10);
        button.Pressed += onPressed;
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
        foreach (var (i, button) in Bookmarks.Index())
        {
            var isLeft = i < BookmarksPerSide;
            var hidden = button.ButtonPressed ? 0 : 8;
            var width = BookLeft + 6 - hidden;
            button.Size = new Vector2(width, BookmarkHeight);
            button.Position = new Vector2(isLeft ? hidden : BookLeft + BookSize.X - 6, 12 + i % BookmarksPerSide * (BookmarkHeight + 1));
        }
    }

    // --- Reading ---

    /// <summary>Which of Dad's bookmarks is pulled out. The first one if it's one of the player's own.</summary>
    private int Topic => Mathf.Max(0, _tabs.FindIndex(tab => tab.ButtonPressed));

    /// <summary>The folded page has no bookmarks, so after the last page of a topic comes the next one.</summary>
    private void Turn(int step)
    {
        Session.Sounds.Play("page");
        _spread += step;
        if (IsFolded && (_spread < 0 || _spread >= _pages.Count))
        {
            ShowTopic(Mathf.PosMod(Topic + step, _tabs.Count));
            if (step < 0)
                _spread = _pages.Count - 1;
        }

        ShowSpread();
    }

    private void ShowTopic(int index)
    {
        if (Session.Journal.Count == 0)
            return;

        _lastTopic = index;

        Show(Session.Journal[index].Title, Keys.Fill(Session.Journal[index].Text), _tabs[index]);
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
        _pages = SplitIntoPages(Language.Of(text));
        _spread = 0;
        ShowSpread();

        foreach (var button in Bookmarks)
            button.SetPressedNoSignal(button == tab);
        PlaceBookmarks();
    }

    private void ShowSpread()
    {
        var count = (_pages.Count + PagesShown - 1) / PagesShown;
        _leftPage.Text = _pages.ElementAtOrDefault(_spread * PagesShown) ?? "";
        _rightPage.Text = _pages.ElementAtOrDefault(_spread * PagesShown + 1) ?? "";
        _pageNumber.Text = count > 1 ? $"{_spread + 1} / {count}" : "";
        _backButton.Visible = _forwardButton.Visible = IsFolded || count > 1;
        _backButton.Disabled = !IsFolded && _spread == 0;
        _forwardButton.Disabled = !IsFolded && _spread >= count - 1;
    }

    /// <summary>Breaks the text into lines, and starts a new page when one is full.</summary>
    private List<string> SplitIntoPages(string text)
    {
        var font = _leftPage.GetThemeFont("font");
        var fontSize = _leftPage.GetThemeFontSize("font_size");
        var linesPerPage = (int)((IsFolded ? FoldedTextHeight : PageText.Y) / font.GetHeight(fontSize));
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
