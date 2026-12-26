using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;

public static class UiFactory
{
    public static VBoxContainer CreatePanelContent(PanelContainer panel, string title, int margin = 16, bool closesWithE = true)
    {
        var marginBox = CreateMargin(margin);
        panel.AddChild(marginBox);

        var content = CreateColumn(10);
        marginBox.AddChild(content);

        var header = CreateRow(8);
        content.AddChild(header);
        var heading = CreateLabel(title.ToUpperInvariant());
        heading.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(heading);
        header.AddChild(CreateKeyCap(closesWithE ? "{interact} / {cancel}" : "{cancel}"));

        var close = new Button
        {
            Icon = UiIcons.Get("cross"),
            ThemeTypeVariation = DangerButton,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(34, 0)
        };
        close.Pressed += () => panel.Visible = false;
        header.AddChild(close);
        content.AddChild(CreateDivider());

        return content;
    }

    /// <summary>Things under each other, with <paramref name="gap"/> pixels between them.</summary>
    public static VBoxContainer CreateColumn(int gap)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", gap);
        return column;
    }

    /// <summary>Things next to each other, with <paramref name="gap"/> pixels between them.</summary>
    public static HBoxContainer CreateRow(int gap)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", gap);
        return row;
    }

    /// <summary>The same empty space on all four sides of what is put inside.</summary>
    public static MarginContainer CreateMargin(int space)
    {
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, space);
        return margin;
    }

    /// <summary>Everything that opens on top of a room is in this group, so texts on the screen can stay out of its way.</summary>
    public const string PanelGroup = "panels";

    /// <summary>
    /// The places covered by open panels. Only a PanelContainer is as big as it looks, the others draw what they like
    /// (the computer, a customer's phone) and count as the whole window.
    /// </summary>
    public static IEnumerable<Rect2> FindOpenPanels(Node node) => node.GetTree().GetNodesInGroup(PanelGroup)
        .OfType<Control>()
        .Where(panel => panel.IsVisibleInTree())
        .Select(panel => panel is PanelContainer ? panel.GetGlobalRect() : panel.GetViewportRect());

    /// <summary>The name of the red buttons in the theme, for things that can't be undone or that say no.</summary>
    public const string DangerButton = "DangerButton";

    /// <summary>
    /// Shows a panel at its smallest size. Texts that wrap don't know how high they are until they have got their width,
    /// so the panel stays invisible for the two frames that takes.
    /// </summary>
    public static async void ShowSnug(Control panel)
    {
        panel.Modulate = Colors.Transparent;
        panel.Visible = true;
        for (var i = 0; i < 2; i++)
            await panel.ToSignal(panel.GetTree(), SceneTree.SignalName.ProcessFrame);

        // The room can be gone by now.
        if (!GodotObject.IsInstanceValid(panel))
            return;

        panel.ResetSize();
        panel.Modulate = Colors.White;
    }

    public static ColorRect CreateDivider() => new()
    {
        Color = new Color("#46527a"),
        CustomMinimumSize = new Vector2(0, 2),
        MouseFilter = Control.MouseFilterEnum.Ignore
    };

    /// <summary>A key on the keyboard, drawn as a key.</summary>
    /// <param name="key">What is on it, or an action like "{interact}".</param>
    public static PanelContainer CreateKeyCap(string key)
    {
        var cap = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var box = Skins.CreateBox("#e8e2f0", 4);
        box.ContentMarginLeft = box.ContentMarginRight = 8;
        box.BorderWidthBottom = 3;
        box.BorderColor = new Color("#8f88a8");
        cap.AddThemeStyleboxOverride("panel", box);
        var label = Skins.CreateText("", Skins.Ink);
        Keys.Write(label, key);
        cap.AddChild(label);
        return cap;
    }

    /// <summary>A small sign with a word or two, like NEXT IN LINE. Its text is in the label inside.</summary>
    public static PanelContainer CreateSign(string text)
    {
        var sign = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        var box = Skins.CreateBox("#3a3550", 3);
        box.ContentMarginLeft = box.ContentMarginRight = 8;
        sign.AddThemeStyleboxOverride("panel", box);
        sign.AddChild(Skins.CreateText(text, new Color("#f0c890")));
        return sign;
    }

    /// <summary>Text that wraps, and gets a scroll bar when it's longer than <paramref name="height"/>.</summary>
    public static ScrollContainer CreateScrollText(float width, float height, out Label label)
    {
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(width, height),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        label = CreateLabel();
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(label);
        return scroll;
    }

    public static ColorRect CreateRect(Vector2 position, Vector2 size, Color color) => new()
    {
        Position = position,
        Size = size,
        Color = color,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };

    /// <summary>Darkens the whole window behind a menu, and takes the clicks that miss it.</summary>
    public static ColorRect CreateShade(float darkness)
    {
        var shade = new ColorRect { Color = new Color(0, 0, 0, darkness) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return shade;
    }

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
        ComponentType.CartridgeSlot => "Slot",
        ComponentType.DiscDrive => "Drive",
        ComponentType.PowerSupply => "Power",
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

    /// <summary>Warm light from a lamp. Light can't make a picture brighter than it is, so a little warmth is added on top instead.</summary>
    public static Sprite2D CreateGlow(Vector2 position, Vector2 scale, float strength)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, Colors.Black);

        return new Sprite2D
        {
            Position = position,
            Scale = scale,
            Modulate = new Color("#ffb060", strength),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Texture = new GradientTexture2D
            {
                Gradient = gradient,
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(1f, 0.5f),
                Width = 256,
                Height = 256
            }
        };
    }
}
