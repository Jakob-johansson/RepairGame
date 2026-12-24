using Godot;
using RepairGame.Core.Devices;

public static class UiFactory
{
    public static VBoxContainer CreatePanelContent(PanelContainer panel, string title, int margin = 16)
    {
        var marginBox = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            marginBox.AddThemeConstantOverride(side, margin);
        panel.AddChild(marginBox);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 12);
        marginBox.AddChild(content);

        content.AddChild(CreateLabel(title, 14));
        content.AddChild(CreateLabel("E / Esc to close", 12));

        return content;
    }

    public static ColorRect CreateRect(Vector2 position, Vector2 size, Color color) => new()
    {
        Position = position,
        Size = size,
        Color = color,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };

    /// <summary>Removes everything from a list before it's filled again.</summary>
    public static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Names that fit where there is little space.</summary>
    public static string ShortName(ComponentType type) => type switch
    {
        ComponentType.ChargingPort => "Port",
        ComponentType.Motherboard => "Board",
        ComponentType.Keyboard => "Keys",
        _ => type.ToString()
    };

    public static int ToPixelFontSize(int requested) => requested >= 24 ? 64 : 32;

    /// <summary>A dark edge around the letters, for text that floats over the world.</summary>
    public static void AddOutline(Label label)
    {
        label.AddThemeColorOverride("font_outline_color", new Color("#261a0e"));
        label.AddThemeConstantOverride("outline_size", 8);
    }

    /// <summary>A wide button for menus.</summary>
    public static Button CreateMenuButton(string text, System.Action run, int width = 0)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(width, 44),
            FocusMode = Control.FocusModeEnum.None
        };
        button.Pressed += run;
        return button;
    }

    public static Label CreateLabel(string text = "", int fontSize = 16)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", ToPixelFontSize(fontSize));
        return label;
    }
}