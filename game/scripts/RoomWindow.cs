using Godot;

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
        if (SeasonLook.CreateWeather(new Rect2(Vector2.Zero, _size), 0.13f) is { } weather)
            AddChild(weather);
    }

    public override void _Draw()
    {
        _picture = ArtStyle.Find(_isNight ? "rooms/window_night" : "rooms/window_day");
        if (_picture is null)
        {
            DrawRect(new Rect2(Vector2.Zero, _size), new Color(_isNight ? "#232a4a" : "#9cc7dc"));
            return;
        }

        // The glass starts 24 pixels in from the corner of the picture.
        TextureFilter = TextureFilterEnum.Nearest;
        DrawTextureRect(_picture, new Rect2((_size.X - 180) / 2 - 24, -24, _picture.GetSize() * PixelCanvas.Pixel), false);
    }
}
