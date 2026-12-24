using System;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

/// <summary>
/// The player's notes, behind N. Lives in <see cref="GameSession"/> so it works everywhere, and pauses the game like the menu does.
/// </summary>
public partial class NotesPanel : CanvasLayer
{
    /// <summary>Something may have been added or crossed off.</summary>
    public event Action? Closed;

    private Label _cost = null!;
    private VBoxContainer _parts = null!;
    private HBoxContainer _models = null!;
    private HFlowContainer _addButtons = null!;
    private Button _missingButton = null!;
    private VBoxContainer _texts = null!;
    private LineEdit _input = null!;
    private DeviceModel _model = DeviceCatalog.All[0];

    private static GameSession Session => GameSession.Instance;
    private static ShopNotes Notes => Session.Workshop.Notes;

    public override void _Ready()
    {
        Layer = 80;
        Visible = false;
        ProcessMode = ProcessModeEnum.Always;

        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var panel = new PanelContainer { Position = new Vector2(96, 60), CustomMinimumSize = new Vector2(960, 0) };
        AddChild(panel);

        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 16);
        panel.AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 12);
        margin.AddChild(content);
        content.AddChild(UiFactory.CreateLabel("NOTES   (N / Esc to close)"));

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 32);
        content.AddChild(columns);

        BuildParts(CreateColumn(columns, 500));
        BuildTexts(CreateColumn(columns, 390));
    }

    private static VBoxContainer CreateColumn(Container parent, int width)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        column.AddThemeConstantOverride("separation", 8);
        parent.AddChild(column);
        return column;
    }

    private void BuildParts(VBoxContainer column)
    {
        column.AddChild(UiFactory.CreateLabel("Parts to order"));

        // The list scrolls, so the buttons below always stay in the same place.
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(500, 220),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        column.AddChild(scroll);
        _parts = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _parts.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_parts);

        _cost = UiFactory.CreateLabel();
        column.AddChild(_cost);
        _missingButton = CreateButton("", AddMissing);
        column.AddChild(_missingButton);

        column.AddChild(new HSeparator());
        _models = new HBoxContainer();
        _models.AddThemeConstantOverride("separation", 6);
        column.AddChild(_models);
        _addButtons = new HFlowContainer();
        _addButtons.AddThemeConstantOverride("h_separation", 6);
        _addButtons.AddThemeConstantOverride("v_separation", 6);
        column.AddChild(_addButtons);
    }

    private void BuildTexts(VBoxContainer column)
    {
        column.AddChild(UiFactory.CreateLabel("Remember"));

        _input = new LineEdit
        {
            PlaceholderText = "Write something, then Enter",
            MaxLength = ShopNotes.MaxTextLength,
            KeepEditingOnTextSubmit = true
        };
        _input.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(16));
        _input.TextSubmitted += AddText;
        column.AddChild(_input);

        _texts = new VBoxContainer();
        _texts.AddThemeConstantOverride("separation", 6);
        column.AddChild(_texts);
    }

    private static Button CreateButton(string text, Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin
        };
        button.Pressed += onPressed;
        return button;
    }

    // --- Opening and closing ---

    /// <param name="model">The model the player is most likely to need a part for, or null.</param>
    public void Open(DeviceModel? model)
    {
        _model = model ?? _model;
        if (!RepairServices.OfferedModels(Session.Workshop).Contains(_model))
            _model = DeviceCatalog.All[0];

        _input.Clear();
        Visible = true;
        GetTree().Paused = true;
        Session.Sounds.Play("click");
        Refresh();
    }

    // The game is paused, so this is the only place that hears the keys. A text field that is being typed in takes them first.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        if (@event.IsActionPressed("cancel") || @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.N })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Close()
    {
        _input.ReleaseFocus();
        Visible = false;
        GetTree().Paused = false;
        Closed?.Invoke();
    }

    // --- Content ---

    private void Refresh()
    {
        UiFactory.Clear(_parts);
        foreach (var (part, quantity) in Notes.Parts.OrderBy(p => p.Key.DisplayName))
            _parts.AddChild(CreatePartRow(part, quantity));
        if (Notes.Parts.Count == 0)
            _parts.AddChild(UiFactory.CreateLabel("Nothing yet. Add parts below."));

        _cost.Text = Notes.Parts.Count == 0 ? "Order them all at any computer."
            : $"{Session.Day.NotedPartsCost} kr. Order them all at any computer.";

        var missing = Session.Day.PartsToNote.Values.Sum();
        _missingButton.Text = missing > 0 ? $"Add {missing} broken part(s) from the bench" : "No broken parts to add";
        _missingButton.Disabled = missing == 0;

        UiFactory.Clear(_models);
        foreach (var model in RepairServices.OfferedModels(Session.Workshop))
        {
            var tab = CreateButton(ShortModelName(model), () => SelectModel(model));
            tab.ToggleMode = true;
            tab.ButtonPressed = model == _model;
            _models.AddChild(tab);
        }

        UiFactory.Clear(_addButtons);
        foreach (var type in _model.Components)
            _addButtons.AddChild(CreateButton($"+ {UiFactory.ShortName(type)}", () => AddPart(PartKey.For(_model, type))));

        UiFactory.Clear(_texts);
        for (var i = 0; i < Notes.Texts.Count; i++)
            _texts.AddChild(CreateTextRow(i));
        _input.Editable = Notes.Texts.Count < ShopNotes.MaxTexts;
    }

    private static string ShortModelName(DeviceModel model) => model.Name.Replace("Pomelo", "P.").Replace("Qelvo", "Q.").Replace("Lumo", "L.");

    private HBoxContainer CreatePartRow(PartKey part, int quantity)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);

        var name = UiFactory.CreateLabel($"{quantity}x {part.Model.Name} {UiFactory.ShortName(part.Component)}");
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(name);
        row.AddChild(CreateButton(" - ", () => RemovePart(part, 1)));
        row.AddChild(CreateButton(" + ", () => AddPart(part)));
        row.AddChild(CreateButton(" x ", () => RemovePart(part, quantity)));
        return row;
    }

    private HBoxContainer CreateTextRow(int index)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);

        var text = UiFactory.CreateLabel(Notes.Texts[index]);
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(text);

        var done = CreateButton(" x ", () => { Notes.RemoveText(index); Refresh(); });
        done.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        row.AddChild(done);
        return row;
    }

    private void SelectModel(DeviceModel model)
    {
        _model = model;
        Refresh();
    }

    private void AddPart(PartKey part)
    {
        Notes.AddPart(part);
        Refresh();
    }

    private void RemovePart(PartKey part, int quantity)
    {
        Notes.RemovePart(part, quantity);
        Refresh();
    }

    private void AddMissing()
    {
        Session.Day.NoteMissingParts();
        Refresh();
    }

    private void AddText(string text)
    {
        if (!Notes.CanAddText(text))
            return;

        Notes.AddText(text);
        _input.Clear();
        Refresh();
    }
}
