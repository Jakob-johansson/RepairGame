using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Story;

/// <summary>What the player wakes up to, on the paper beside the bed. It only comes on mornings when something has happened.</summary>
public partial class MorningPanel : PanelContainer
{
    private VBoxContainer _news = null!;
    private Label _date = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Position = new Vector2(226, 84);
        CustomMinimumSize = new Vector2(660, 0);
        Skins.MakePaper(this);
        var content = UiFactory.CreatePanelContent(this, "Good morning");
        _date = Skins.CreateText("", new Color("#8a7458"));
        content.AddChild(_date);
        _news = new VBoxContainer();
        _news.AddThemeConstantOverride("separation", 12);
        content.AddChild(new SnugScroll(_news, 440));
        Visible = false;
    }

    public void Open(IReadOnlyList<NewsItem> news)
    {
        var day = Session.DayNumber;
        _date.Text = $"{Calendar.WeekdayOf(day)}, day {day}";
        UiFactory.Clear(_news);

        // What went wrong is red and comes first, and new things are gold brown.
        var owesRent = Session.Workshop.RentDebt > 0;
        foreach (var item in news.OrderByDescending(n => n.Kind == NewsKind.Rent && owesRent))
        {
            var (icon, color) = item.Kind switch
            {
                NewsKind.Rent => ("coin", owesRent ? Skins.PaperRed : Skins.PaperInk),
                NewsKind.Order => ("no", Skins.PaperRed),
                NewsKind.NewModel => ("star", new Color("#a8691c")),
                NewsKind.Surprise => ("star", Skins.PaperInk),
                NewsKind.Mail => ("mail", Skins.PaperInk),
                NewsKind.Delivery => ("box", Skins.PaperInk),
                NewsKind.Booking => ("clock", Skins.PaperInk),
                NewsKind.Town => ("sun", new Color("#2f6f9f")),
                NewsKind.Upgrade => ("wrench", new Color("#a8691c")),
                NewsKind.Radio => ("radio", new Color("#2f6f9f")),
                NewsKind.Scanner => ("scan", new Color("#a8691c")),
                _ => ("sun", Skins.PaperInk)
            };

            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 12);
            _news.AddChild(row);
            row.AddChild(UiIcons.Create(UiIcons.Get(icon), color));

            if (item.Kind == NewsKind.NewModel && Session.Day.NewModel is { } model)
            {
                var picture = new Control { CustomMinimumSize = new Vector2(52, 60) };
                var canvas = new PixelCanvas();
                picture.AddChild(canvas);
                DeviceIcons.AddTo(canvas, model, new Rect2(4, 2, 44, 56));
                row.AddChild(picture);
            }

            row.AddChild(Skins.CreateText(item.Text, color, wraps: true));
        }

        UiFactory.ShowSnug(this);
    }
}
