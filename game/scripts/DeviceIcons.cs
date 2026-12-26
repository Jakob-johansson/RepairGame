using Godot;
using RepairGame.Core.Devices;

/// <summary>Devices for sale, small enough for a window sill. Every model has its own picture: phones/&lt;model id&gt;/icon.png.</summary>
public static class DeviceIcons
{
    /// <summary>A small picture for a list. The device stands in <paramref name="place"/> inside of it.</summary>
    public static Control Create(DeviceModel model, Vector2 size, Rect2 place, float zoom = 1)
    {
        var picture = new Control { CustomMinimumSize = size };
        var canvas = new PixelCanvas { Scale = Vector2.One * zoom };
        picture.AddChild(canvas);
        AddTo(canvas, model, place);
        return picture;
    }

    /// <summary>Draws the device standing in the given rectangle. Without a picture it's the same simple phone for all.</summary>
    public static void AddTo(PixelCanvas canvas, DeviceModel model, Rect2 place)
    {
        if (ArtStyle.Find($"phones/{model.Id}/icon") is not { } icon)
        {
            canvas.Phone(place.Position.X, place.Position.Y, place.Size.X, place.Size.Y, "#373636", "#6296c4");
            return;
        }

        var size = icon.GetSize() * PixelCanvas.Pixel;
        var corner = new Vector2(place.GetCenter().X - size.X / 2, place.End.Y - size.Y);

        // Whole art pixels, so it lines up with the room around it.
        canvas.AddChild(ArtStyle.CreatePicture(icon, corner.Snapped(Vector2.One * PixelCanvas.Pixel)));
    }
}
