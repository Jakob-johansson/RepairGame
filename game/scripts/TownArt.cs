using Godot;

/// <summary>The loose things in town, such as lamps and stalls: assets/sprites/town/&lt;name&gt;.png.</summary>
public static class TownArt
{
    /// <summary>Creates the sprite, or a plain box if the file is missing. <paramref name="position"/> is the bottom centre.</summary>
    public static Node2D Create(string name, Vector2 position)
    {
        if (ArtStyle.Find($"town/{name}") is not { } texture)
            return new PixelCanvas { Position = position }.Box(-30, -60, 60, 60, "#4d4468");

        return new Sprite2D
        {
            Texture = texture,
            Position = position,
            Centered = false,
            Offset = new Vector2(-(int)(texture.GetWidth() / 2), -texture.GetHeight()),
            Scale = Vector2.One * PixelCanvas.Pixel,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
    }
}
