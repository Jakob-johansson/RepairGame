using System.Linq;
using Godot;
using RepairGame.Core.Accessories;

/// <summary>The shelf behind the counter with everything extra that is for sale. It shows what is really there, so an empty spot means it's time to order.</summary>
public partial class ExtrasShelf : Node2D
{
    private const int PerRow = 4;
    private const int MostShown = 2;
    private const float Left = 398, FirstShelf = 130, ShelfGap = 38, SpotWidth = 21;

    private PixelCanvas _canvas = null!;
    private string? _shown;

    public override void _Ready()
    {
        // The same dusk as the shelf itself.
        _canvas = new PixelCanvas { Modulate = new Color("#e6d2d4") };
        AddChild(_canvas);
        Refresh();
    }

    public override void _Process(double delta) => Refresh();

    private void Refresh()
    {
        var stock = GameSession.Instance.Workshop.Accessories;
        var shown = string.Join(",", AccessoryCatalog.OnTheShelf.Select(a => stock.GetCount(a.Type)));
        if (shown == _shown)
            return;

        _shown = shown;
        _canvas.Clear();
        for (var i = 0; i < AccessoryCatalog.OnTheShelf.Count; i++)
        {
            var type = AccessoryCatalog.OnTheShelf[i].Type;
            var x = Left + i % PerRow * SpotWidth;
            var y = FirstShelf + i / PerRow * ShelfGap;
            var count = stock.GetCount(type);

            // The one in front is drawn last, the others look out behind it.
            for (var place = Mathf.Min(count, MostShown) - 1; place >= 0; place--)
                AccessoryArt.DrawSmall(_canvas, type, x + place * 4, y);

            _canvas.Rect(x + 2, y + 2, 14, 4, count > 0 ? "#f3e8d6" : "#d8604c");
            if (count > 0)
                _canvas.Rect(x + 4, y + 4, 8, 2, "#a08878");
        }
    }
}
