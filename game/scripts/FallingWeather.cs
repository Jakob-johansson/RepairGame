using Godot;

/// <summary>Something that falls inside a rectangle: the whole street, or the glass of a window. See <see cref="Rain"/> and <see cref="Snow"/>.</summary>
public abstract partial class FallingWeather : Node2D
{
    protected static readonly Rect2 Street = new(0, 80, 1152, 480);

    protected Rect2 Area { get; }

    protected FallingWeather(Rect2 area)
    {
        Area = area;
    }

    public override void _Ready()
    {
        // Cut off at the edges, so nothing ever falls on the wall under a window.
        var sky = new Control
        {
            Position = Area.Position,
            Size = Area.Size,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(sky);
        Fill(sky);
    }

    protected abstract void Fill(Control sky);
}
