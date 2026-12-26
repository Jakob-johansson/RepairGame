using Godot;

/// <summary>
/// As high as what is in it, up to a limit. After that it gets a scroll bar, so a long list never ends up outside the window.
/// A normal ScrollContainer has no height of its own at all.
/// </summary>
public partial class SnugScroll : ScrollContainer
{
    private readonly float _maxHeight = 400;
    private readonly Control _content = new();

    public SnugScroll() { }

    public SnugScroll(Control content, float maxHeight)
    {
        _content = content;
        _maxHeight = maxHeight;
        HorizontalScrollMode = ScrollMode.Disabled;
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(content);

        // Texts that wrap get higher when they know their width, and then the content says so.
        content.MinimumSizeChanged += Fit;
    }

    private void Fit() => CustomMinimumSize = new Vector2(0, Mathf.Min(_content.GetCombinedMinimumSize().Y, _maxHeight));
}
