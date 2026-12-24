using System.Collections.Generic;
using Godot;

/// <summary>
/// The game has two looks: the evening style with ready-made pictures from assets/sprites/modern, and the classic one
/// that is drawn in code. F2 switches between them. When a modern picture is missing, the classic drawing is used.
/// </summary>
public static class ArtStyle
{
    private const string SpriteFolder = "res://assets/sprites/";
    private const string Folder = "res://assets/sprites/modern/";
    private const string SettingsPath = "user://settings.cfg";

    private static readonly Dictionary<string, StyleBox> ClassicBoxes = new();
    private static readonly Dictionary<string, Color> ClassicColors = new();

    // Theme items as "name/type", with the colours of the evening style.
    private static readonly (string Name, string Type, string Fill, string Border, int Width)[] ModernBoxes =
    [
        ("panel", "PanelContainer", "#25213af5", "#6a5f96", 2),
        ("normal", "Button", "#4a4372", "#6a5f96", 1),
        ("hover", "Button", "#5f5690", "#a596d8", 1),
        ("pressed", "Button", "#7a5ab0", "#c8b0f0", 1),
        ("hover_pressed", "Button", "#7a5ab0", "#c8b0f0", 1),
        ("disabled", "Button", "#2e2a46", "#3c3658", 1),
        ("background", "ProgressBar", "#15122a", "#6a5f96", 1),
        ("fill", "ProgressBar", "#8f7ad0", "#8f7ad0", 0)
    ];

    private static readonly (string Name, string Type, string Color)[] ModernColors =
    [
        ("font_color", "Label", "#eeeaf8"),
        ("font_color", "Button", "#eeeaf8"),
        ("font_hover_color", "Button", "#ffffff"),
        ("font_disabled_color", "Button", "#7c7696")
    ];

    public static bool IsModern { get; private set; } = true;

    /// <summary>Picks a colour, or anything else that differs between the two looks.</summary>
    public static T Pick<T>(T classic, T modern) => IsModern ? modern : classic;

    /// <summary>A picture for the evening style, or null in the classic style or if the file is missing.</summary>
    public static Texture2D? Find(string name) => IsModern ? FindInAnyStyle(name) : null;

    /// <summary>For places that only exist in the evening style.</summary>
    public static Texture2D? FindInAnyStyle(string name)
    {
        var path = $"{Folder}{name}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    /// <summary>The modern version of a sprite in assets/sprites, or the same path if there is none.</summary>
    public static string PathFor(string spritePath)
    {
        var path = spritePath.Replace(SpriteFolder, Folder);
        return IsModern && ResourceLoader.Exists(path) ? path : spritePath;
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

    /// <summary>Adds the picture if the evening style is on. False means the caller should draw the classic version.</summary>
    public static bool TryAddPicture(Node parent, string name, Vector2 position)
    {
        if (Find(name) is not { } texture)
            return false;

        parent.AddChild(CreatePicture(texture, position));
        return true;
    }

    /// <summary>Reads the player's choice from last time.</summary>
    public static void Load()
    {
        var settings = new ConfigFile();
        if (settings.Load(SettingsPath) == Error.Ok)
            IsModern = settings.GetValue("look", "modern", true).AsBool();

        ApplyTheme();
    }

    public static void Toggle()
    {
        IsModern = !IsModern;
        ApplyTheme();

        var settings = new ConfigFile();
        settings.Load(SettingsPath);
        settings.SetValue("look", "modern", IsModern);
        settings.Save(SettingsPath);
    }

    // Changes the project theme in memory. The file ui/theme.tres still holds the classic look.
    private static void ApplyTheme()
    {
        RenderingServer.SetDefaultClearColor(new Color(Pick("#2a1f1a", "#1a1730")));

        if (ThemeDB.GetProjectTheme() is not { } theme)
            return;

        foreach (var (name, type, fill, border, width) in ModernBoxes)
        {
            var key = $"{type}/{name}";
            ClassicBoxes.TryAdd(key, theme.GetStylebox(name, type));

            if (!IsModern)
            {
                theme.SetStylebox(name, type, ClassicBoxes[key]);
                continue;
            }

            // A copy keeps the margins and the round corners.
            var box = (StyleBoxFlat)ClassicBoxes[key].Duplicate();
            box.BgColor = new Color(fill);
            box.BorderColor = new Color(border);
            box.SetBorderWidthAll(width);
            theme.SetStylebox(name, type, box);
        }

        foreach (var (name, type, color) in ModernColors)
        {
            var key = $"{type}/{name}";
            ClassicColors.TryAdd(key, theme.GetColor(name, type));
            theme.SetColor(name, type, IsModern ? new Color(color) : ClassicColors[key]);
        }
    }
}
