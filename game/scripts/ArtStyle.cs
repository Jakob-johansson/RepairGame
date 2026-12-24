using System.Collections.Generic;
using Godot;

/// <summary>Finds the pictures in assets/sprites, and gives the menus their look.</summary>
public static class ArtStyle
{
    private const string Folder = "res://assets/sprites/";

    // For pictures that are missing.
    private const string Placeholder = "#4d4468";

    // The menus: dark blue in a brass frame.
    private static readonly Dictionary<(string Name, string Type), StyleBox> Frames = CreateFrames();

    private static Dictionary<(string, string), StyleBox> CreateFrames()
    {
        var gold = new Color("#f0c078");
        var off = PixelFrame.CreateButton(new Color("#282c42"), new Color("#383e58"));
        var frames = new Dictionary<(string, string), StyleBox> { [("panel", "PanelContainer")] = PixelFrame.CreatePanel(new Color("#23283f")) };
        AddButton("Button", new Color("#34507a"), new Color("#5f86b8"));
        AddButton(UiFactory.DangerButton, new Color("#7a3040"), new Color("#b05a62"));
        return frames;

        void AddButton(string type, Color fill, Color edge)
        {
            frames[("normal", type)] = PixelFrame.CreateButton(fill, edge);
            frames[("hover", type)] = PixelFrame.CreateButton(fill.Lightened(0.1f), gold);
            frames[("pressed", type)] = frames[("hover_pressed", type)] = PixelFrame.CreateButton(fill.Darkened(0.25f), gold, isPressed: true);
            frames[("disabled", type)] = off;
        }
    }

    /// <summary>A picture from assets/sprites, such as "town/cafe", or null if the file is missing.</summary>
    public static Texture2D? Find(string name)
    {
        var path = $"{Folder}{name}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    /// <summary>A picture in the scale of the game, with <paramref name="position"/> as the top left corner.</summary>
    public static Sprite2D CreatePicture(Texture2D texture, Vector2 position) => new()
    {
        Texture = texture,
        Position = position,
        Centered = false,
        Scale = Vector2.One * PixelCanvas.Pixel,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest
    };

    /// <summary>Adds a picture. If the file is missing there is a plain box of the given size instead.</summary>
    public static void AddPicture(Node parent, string name, Rect2 place)
    {
        if (Find(name) is { } texture)
            parent.AddChild(CreatePicture(texture, place.Position));
        else
            parent.AddChild(new PixelCanvas().Box(place.Position.X, place.Position.Y, place.Size.X, place.Size.Y, Placeholder));
    }

    /// <summary>A picture of a whole room, below the bar at the top.</summary>
    public static void AddRoom(Node parent, string name) => AddPicture(parent, name, new Rect2(0, 80, 1152, 568));

    /// <summary>The frames are made in code, so they are put into the theme when the game starts.</summary>
    public static void ApplyTheme()
    {
        if (ThemeDB.GetProjectTheme() is not { } theme)
            return;

        // The red buttons only need to say what differs from other buttons.
        theme.SetTypeVariation(UiFactory.DangerButton, "Button");
        foreach (var ((name, type), frame) in Frames)
            theme.SetStylebox(name, type, frame);
    }
}
