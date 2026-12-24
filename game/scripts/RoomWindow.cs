using Godot;
using RepairGame.Core.Town;

/// <summary>A window towards the street, with a sky that follows the time of day.</summary>
public partial class RoomWindow : Node2D
{
    private Vector2 _size = new(200, 128);
    private bool _isNight;

    // Kept in a field, because a drawn texture has to stay in memory for as long as it's shown.
    private Texture2D? _picture;

    public RoomWindow() { }

    public RoomWindow(Vector2 position, Vector2 size)
    {
        Position = position;
        _size = size;
    }

    public bool IsNight
    {
        get => _isNight;
        set
        {
            if (_isNight == value)
                return;

            _isNight = value;
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        if (Weather.IsRainy(GameSession.Instance.DayNumber))
            AddChild(new Rain(new Rect2(Vector2.Zero, _size), 30));
    }

    public override void _Draw()
    {
        if (ArtStyle.Find(_isNight ? "rooms/window_night" : "rooms/window_day") is { } picture)
        {
            _picture = picture;

            // The glass starts 24 pixels in from the corner of the picture.
            TextureFilter = TextureFilterEnum.Nearest;
            DrawTextureRect(picture, new Rect2((_size.X - 180) / 2 - 24, -24, picture.GetSize() * PixelCanvas.Pixel), false);
            return;
        }

        var wood = new Color("#875535");
        var sky = new Color(_isNight ? "#232a4a" : "#9cc7dc");

        DrawRect(new Rect2(-14, -14, _size.X + 28, _size.Y + 28), wood.Darkened(0.62f));
        DrawRect(new Rect2(-12, -12, _size.X + 24, _size.Y + 24), wood);
        DrawRect(new Rect2(-12, -12, _size.X + 24, 2), wood.Lightened(0.3f));
        DrawRect(new Rect2(-2, -2, _size.X + 4, _size.Y + 4), wood.Darkened(0.62f));
        DrawRect(new Rect2(Vector2.Zero, _size), sky);
        DrawRect(new Rect2(0, _size.Y * 0.4f, _size.X, _size.Y * 0.6f), sky.Lightened(0.12f));

        if (_isNight)
        {
            DrawRect(new Rect2(_size.X - 48, 16, 20, 20), new Color("#f4ecc8"));
            foreach (var star in new[] { new Vector2(24, 20), new Vector2(68, 36), new Vector2(116, 16) })
                DrawRect(new Rect2(star, new Vector2(4, 4)), new Color("#e8e4f0"));
        }
        else
        {
            DrawRect(new Rect2(28, 24, 48, 12), new Color("#eef6f8"));
            DrawRect(new Rect2(40, 16, 24, 8), new Color("#eef6f8"));
        }

        // Rooftops on the other side of the street.
        var roof = new Color(_isNight ? "#1b1f36" : "#8a7a80");
        for (var i = 0; i * 48 < _size.X; i++)
        {
            var height = 28 + i * 20 % 32;
            var width = Mathf.Min(44, _size.X - i * 48);
            DrawRect(new Rect2(i * 48, _size.Y - height, width, height), roof);

            if (width > 24)
                DrawRect(new Rect2(i * 48 + 12, _size.Y - height + 10, 8, 8), new Color(_isNight ? "#ffd37a" : "#6d6067"));
        }

        DrawBar(new Rect2(_size.X / 2 - 5, 0, 10, _size.Y), wood);
        DrawBar(new Rect2(0, _size.Y / 2 - 5, _size.X, 10), wood);
        DrawBar(new Rect2(-22, _size.Y + 8, _size.X + 44, 14), new Color("#a66e43"));

        // Curtains.
        var cloth = new Color("#a62907").Lightened(0.12f);
        foreach (var x in new[] { -20f, _size.X - 10 })
        {
            DrawBar(new Rect2(x, -12, 30, _size.Y + 14), cloth);
            for (var fold = 8; fold < 28; fold += 8)
            {
                DrawRect(new Rect2(x + fold, -8, 2, _size.Y + 6), cloth.Darkened(0.3f));
                DrawRect(new Rect2(x + fold + 2, -8, 2, _size.Y + 2), cloth.Lightened(0.14f));
            }
        }

        DrawBar(new Rect2(-34, -20, _size.X + 68, 8), new Color("#5d5d5d"));
    }

    // A bar with a dark outline and a light top edge.
    private void DrawBar(Rect2 bar, Color color)
    {
        DrawRect(bar, color.Darkened(0.62f));
        DrawRect(bar.Grow(-2), color);
        DrawRect(new Rect2(bar.Position + new Vector2(2, 2), new Vector2(bar.Size.X - 4, 2)), color.Lightened(0.28f));
    }
}
