using Godot;

/// <summary>
/// Looks for things that aren't part of the game's own menus: a website, an app or a sheet of paper.
/// Set one as the Theme of a control, and everything inside it follows. What a skin doesn't say comes from the normal theme.
/// </summary>
public static class Skins
{
    public static readonly Color Ink = new("#2b2a3a");
    public static readonly Color FadedInk = new("#77748c");
    public static readonly Color PaperInk = new("#3a2c22");
    public static readonly Color PaperRed = new("#a0432f");
    public static readonly Color Bright = new("#f2eefc");
    public static readonly Color Dim = new("#a9a3c4");
    public static readonly Color Gold = new("#ffc870");

    /// <summary>A website, with buttons in its own colour.</summary>
    public static Theme Website(string accent) => Create(Ink, "#ffffff", "#d8d4e4", accent, "#ffffff", "#e4e1ec", "#9a97aa");

    /// <summary>An app on the player's own phone.</summary>
    public static Theme App { get; } = Create(Bright, "#363158", "#363158", "#4f4880", "#f2eefc", "#2f2b4a", "#6f6a8c");

    /// <summary>Something written or printed on paper.</summary>
    public static Theme Paper { get; } = Create(PaperInk, "#f0e2c2", "#b79a68", "#7a5236", "#fff4dc", "#dccba6", "#a08f70");

    private static Theme Create(Color ink, string box, string edge, string button, string buttonText, string disabled, string disabledText)
    {
        var theme = new Theme();
        theme.SetColor("font_color", "Label", ink);
        theme.SetStylebox("panel", "PanelContainer", CreateBox(box, 4, edge, 2, 10));

        var fill = new Color(button);
        theme.SetStylebox("normal", "Button", CreateButtonBox(fill));
        theme.SetStylebox("hover", "Button", CreateButtonBox(fill.Lightened(0.15f)));
        theme.SetStylebox("pressed", "Button", CreateButtonBox(fill.Darkened(0.3f)));
        theme.SetStylebox("hover_pressed", "Button", CreateButtonBox(fill.Darkened(0.25f)));
        theme.SetStylebox("disabled", "Button", CreateButtonBox(new Color(disabled)));
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
            theme.SetColor(state, "Button", new Color(buttonText));
        theme.SetColor("font_disabled_color", "Button", new Color(disabledText));
        return theme;
    }

    private static StyleBoxFlat CreateButtonBox(Color fill)
    {
        var box = CreateBox(fill.ToHtml(), 4);
        box.ContentMarginLeft = box.ContentMarginRight = 8;
        box.ContentMarginTop = box.ContentMarginBottom = 3;
        box.BorderWidthBottom = 2;
        box.BorderColor = fill.Darkened(0.25f);
        return box;
    }

    /// <summary>Something sunk into a panel, like a portrait or a number.</summary>
    public static StyleBoxFlat CreateInset(int margin) =>
        CreateBox("#1a1e33", 3, "#46527a", 2, margin);

    /// <summary>A flat box with pixel corners.</summary>
    public static StyleBoxFlat CreateBox(string color, int corner, string? border = null, int borderWidth = 0, int margin = 0)
    {
        var box = new StyleBoxFlat { BgColor = new Color(color), AntiAliasing = false };
        box.SetCornerRadiusAll(corner);
        box.SetContentMarginAll(margin);
        if (border is not null)
        {
            box.BorderColor = new Color(border);
            box.SetBorderWidthAll(borderWidth);
        }
        return box;
    }

    /// <summary>Makes a panel into a sheet of paper.</summary>
    public static void MakePaper(PanelContainer panel)
    {
        panel.Theme = Paper;
        var sheet = CreateBox("#efe2c4", 3, "#8a6a44", 2);
        sheet.ShadowColor = new Color(0, 0, 0, 0.35f);
        sheet.ShadowSize = 6;
        panel.AddThemeStyleboxOverride("panel", sheet);
    }

    public static Label CreateText(string text, Color color, bool wraps = false)
    {
        var label = UiFactory.CreateLabel(text);
        label.AddThemeColorOverride("font_color", color);
        if (wraps)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        return label;
    }
}
