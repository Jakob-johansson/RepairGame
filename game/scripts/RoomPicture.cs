using Godot;

/// <summary>
/// The picture of a room with a window: one for the day and one for the evening. The view changes with the season,
/// and rain and snow fall outside, behind the frame and what stands on the sill.
/// </summary>
public partial class RoomPicture : Node2D
{
    // In pixels of the picture, like in tools/modern_art/indoors.py.
    private const int GlassTop = 33;
    private static readonly Vector2 GlassSize = new(68, 47);

    private readonly string _picture = "shop_0";
    private readonly string _window = "shop";
    private readonly Vector2 _corner;

    private Node2D _behind = null!;
    private Node2D _inFront = null!;
    private bool _isNight;

    public RoomPicture() { }

    /// <param name="picture">Such as shop_0 in sprites/rooms.</param>
    /// <param name="window">The first word in the names of the pictures of its window.</param>
    /// <param name="glassLeft">Where the glass starts.</param>
    public RoomPicture(string picture, string window, int glassLeft)
    {
        _picture = picture;
        _window = window;
        _corner = new Vector2(glassLeft, GlassTop) * PixelCanvas.Pixel;
    }

    public bool IsNight
    {
        get => _isNight;
        set
        {
            if (_isNight == value)
                return;

            _isNight = value;
            if (IsNodeReady())
                Refresh();
        }
    }

    private string Time => _isNight ? "_evening" : "";

    public override void _Ready()
    {
        AddChild(_behind = new Node2D());
        if (SeasonLook.CreateWeather(new Rect2(_corner, GlassSize * PixelCanvas.Pixel), 0.13f) is { } weather)
            AddChild(weather);
        AddChild(_inFront = new Node2D());
        Refresh();
    }

    private void Refresh()
    {
        UiFactory.Clear(_behind);
        UiFactory.Clear(_inFront);

        ArtStyle.AddRoom(_behind, $"rooms/{_picture}{Time}");
        var view = $"rooms/{_window}_window{Time}";
        if (ArtStyle.Find(SeasonLook.PictureName(view)) is { } season)
            _behind.AddChild(ArtStyle.CreatePicture(season, _corner));
        if (ArtStyle.Find($"rooms/{_window}_front{Time}") is { } front)
            _inFront.AddChild(ArtStyle.CreatePicture(front, _corner));
    }
}
