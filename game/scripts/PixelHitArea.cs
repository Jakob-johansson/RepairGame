using Godot;

/// <summary>
/// A clickable rectangle that can ignore clicks on transparent pixels.
/// Set a HitMask (made from a sprite's alpha) to get pixel-perfect clicks.
/// </summary>
public partial class PixelHitArea : ColorRect
{
    /// <summary>Opaque pixels of the sprite. Null means the whole rectangle is clickable.</summary>
    public Bitmap? HitMask { get; set; }

    /// <summary>Where the mask's top-left corner sits, in this control's local coordinates.</summary>
    public Vector2 MaskOffset { get; set; }

    /// <summary>How many screen pixels one mask pixel covers.</summary>
    public float MaskScale { get; set; } = 1f;

    public override bool _HasPoint(Vector2 point)
    {
        if (!new Rect2(Vector2.Zero, Size).HasPoint(point))
            return false;

        if (HitMask is null)
            return true;

        var maskPoint = (point - MaskOffset) / MaskScale;
        var x = (int)maskPoint.X;
        var y = (int)maskPoint.Y;
        var size = HitMask.GetSize();

        return x >= 0 && y >= 0 && x < size.X && y < size.Y && HitMask.GetBit(x, y);
    }
}