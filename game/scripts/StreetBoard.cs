using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Town;

/// <summary>
/// The notice board as it stands in the street. The small talk is a part of the picture, and everything the player can say yes to
/// is a yellow note of its own. The ones that haven't been read flutter, and a bubble above the board says so from far away.
/// </summary>
public partial class StreetBoard : Node2D
{
    private const double SecondsPerFlutter = 0.22;

    // Where the free places are, in pixels from the middle of the bottom of the picture.
    private static readonly Vector2I[] Places = [new(-23, -46), new(-7, -47), new(9, -45), new(-15, -31)];

    private readonly PixelCanvas _notes = new();
    private readonly SpeechBubble _bubble = new() { Position = new Vector2(0, -132) };
    private List<bool> _isUnread = [];
    private double _time;
    private int _step;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        AddChild(TownArt.Create("notice_board", Vector2.Zero));
        AddChild(_notes);
        AddChild(_bubble);
        _bubble.ShowNews();
        Refresh();
    }

    /// <summary>After the player has read the notes, or torn one off.</summary>
    public void Refresh()
    {
        _isUnread = BoardNews.Offers(Session.Day, Session.Workshop, Session.SeenDialogues)
            .Take(Places.Length).Select(o => !Session.Workshop.ReadNotes.Contains(o.Key)).ToList();
        _bubble.Visible = _isUnread.Contains(true);
        DrawNotes();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var step = (int)(_time / SecondsPerFlutter);
        if (step == _step || !_bubble.Visible)
            return;

        _step = step;
        DrawNotes();
    }

    private void DrawNotes()
    {
        _notes.Clear();
        for (var i = 0; i < _isUnread.Count; i++)
        {
            // A gust of wind now and then: the lower corner lifts for a moment.
            var lift = _isUnread[i] ? ((_step + i * 3) % 9) switch { 0 or 3 => 1, 1 or 2 => 2, _ => 0 } : 0;
            DrawNote(Places[i], lift, _isUnread[i] ? "#ffe27a" : "#ecdca8");
        }
    }

    private void DrawNote(Vector2I corner, int lift, string color)
    {
        const int width = 13, height = 13;
        Fill(1, 1, width, height - lift, "#5a3f38"); // the shadow on the board
        Fill(0, 0, width, height - lift, color);
        for (var line = 0; line < 3; line++)
            Fill(2, 4 + line * 3, line == 2 ? 5 : 9, 1, "#8a6a48");
        if (lift > 0)
            Fill(width - 2 - lift, height - lift - 2, 2 + lift, 2, "#c8a850");
        Fill(6, -1, 2, 2, "#c8483e");

        void Fill(int x, int y, int w, int h, string tone) => _notes.Rect(
            (corner.X + x) * PixelCanvas.Pixel, (corner.Y + y) * PixelCanvas.Pixel, w * PixelCanvas.Pixel, h * PixelCanvas.Pixel, tone);
    }
}
