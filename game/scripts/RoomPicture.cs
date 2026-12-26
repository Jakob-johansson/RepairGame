using Godot;

/// <summary>
/// The picture of a room with a window: one for the day and one for the evening. The view changes with the season,
/// and rain and snow fall outside, behind the frame and what stands on the sill.
/// </summary>
public partial class RoomPicture : Node2D
{
    // In pixels of the picture, like in tools/modern_art/indoors.py.
    private const int GlassTop = 33;
    private static readonly Vector2 UsualGlass = new(68, 47);

    private readonly string _picture = "shop_0";
    private readonly string _window = "shop";
    private readonly Rect2 _glass;

    private Node2D _behind = null!;
    private Node2D _inFront = null!;
    private bool _isNight;

    public RoomPicture() { }

    /// <param name="picture">Such as shop_0 in sprites/rooms.</param>
    /// <param name="window">The first word in the names of the pictures of its window.</param>
    /// <param name="glassLeft">Where the glass starts.</param>
    /// <param name="glassSize">Only when it's another window than the usual one.</param>
    public RoomPicture(string picture, string window, int glassLeft, Vector2? glassSize = null)
    {
        _picture = picture;
        _window = window;
        _glass = new Rect2(new Vector2(glassLeft, GlassTop) * PixelCanvas.Pixel, (glassSize ?? UsualGlass) * PixelCanvas.Pixel);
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

    /// <summary>The end of the file names.</summary>
    protected string Time => _isNight ? "_evening" : "";

    public override void _Ready()
    {
        AddChild(_behind = new Node2D());
        if (SeasonLook.CreateWeather(_glass, 0.13f) is { } weather)
            AddChild(weather);
        AddChild(_inFront = new Node2D());
        Refresh();
    }

    protected void Refresh()
    {
        UiFactory.Clear(_behind);
        UiFactory.Clear(_inFront);

        DrawRoom(_behind);
        var view = $"rooms/{_window}_window{Time}";
        if (ArtStyle.Find(SeasonLook.PictureName(view)) is { } season)
            _behind.AddChild(ArtStyle.CreatePicture(season, _glass.Position));
        if (ArtStyle.Find($"rooms/{_window}_front{Time}") is { } front)
            _inFront.AddChild(ArtStyle.CreatePicture(front, _glass.Position));
    }

    protected virtual void DrawRoom(Node2D parent) => ArtStyle.AddRoom(parent, $"rooms/{_picture}{Time}");
}
