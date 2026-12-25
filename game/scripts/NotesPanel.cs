using System;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

/// <summary>
/// The player's notes, an app on the phone that N opens directly. Lives in <see cref="GameSession"/> so it works everywhere, and pauses the game like the menu does.
/// </summary>
public partial class NotesPanel : CanvasLayer
{
    /// <summary>Something may have been added or crossed off.</summary>
    public event Action? Closed;

    private PhoneCase _case = null!;
    private VBoxContainer _partsPage = null!;
    private VBoxContainer _textsPage = null!;
    private Button _partsTab = null!;
    private Button _textsTab = null!;
    private Label _cost = null!;
    private VBoxContainer _parts = null!;
    private HFlowContainer _modelKinds = null!;
    private HFlowContainer _models = null!;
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

        _case = new PhoneCase();
        _case.HomePressed += () =>
        {
            Close();
            Session.OpenPhone();
        };
        AddChild(_case);

        var bar = PhoneCase.CreateAppBar("Notes");
        _case.Content.AddChild(bar);
        bar.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _partsTab = CreateButton("Parts", () => ShowTab(texts: false));
        _textsTab = CreateButton("Remember", () => ShowTab(texts: true));
        _partsTab.ToggleMode = _textsTab.ToggleMode = true;
        bar.AddChild(_partsTab);
        bar.AddChild(_textsTab);

        BuildParts(_partsPage = CreatePage());
        BuildTexts(_textsPage = CreatePage());

        var keys = Skins.CreateText("N / Esc to close", Skins.Dim);
        keys.HorizontalAlignment = HorizontalAlignment.Center;
        _case.Content.AddChild(keys);
    }

    private VBoxContainer CreatePage()
    {
        var page = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", 8);
        _case.Content.AddChild(page);
        return page;
    }

    private void ShowTab(bool texts)
    {
        _textsPage.Visible = texts;
        _partsPage.Visible = !texts;
        _textsTab.SetPressedNoSignal(texts);
        _partsTab.SetPressedNoSignal(!texts);
    }

    private void BuildParts(VBoxContainer column)
    {
        // The list scrolls, so the buttons below always stay in the same place.
        _parts = AddScrollList(column);

        _cost = Skins.CreateText("", Skins.Dim);
        column.AddChild(_cost);
        _missingButton = CreateButton("", AddMissing);
        column.AddChild(_missingButton);

        _modelKinds = CreateFlow();
        column.AddChild(_modelKinds);
        _models = CreateFlow();
        column.AddChild(_models);
        _addButtons = CreateFlow();
        column.AddChild(_addButtons);
    }

    private void BuildTexts(VBoxContainer column)
    {
        _input = new LineEdit
        {
            PlaceholderText = "Write something, then Enter",
            MaxLength = ShopNotes.MaxTextLength,
            KeepEditingOnTextSubmit = true
        };
        _input.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(16));
        _input.TextSubmitted += AddText;
        column.AddChild(_input);

        _texts = AddScrollList(column);
    }

    private static VBoxContainer AddScrollList(Container parent)
    {
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        parent.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(list);
        return list;
    }

    // Starts a new line when the buttons don't fit.
    private static HFlowContainer CreateFlow()
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 6);
        flow.AddThemeConstantOverride("v_separation", 6);
        return flow;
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
        _case.ShowTime();
        ShowTab(texts: false);
        Refresh();
        _case.SlideIn();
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
            _parts.AddChild(UiFactory.CreateLabel("Nothing yet. Add below."));

        _cost.Text = Notes.Parts.Count == 0 ? "Order them at any computer."
            : $"{Session.Day.NotedPartsCost} kr, at any computer.";

        var missing = Session.Day.PartsToNote.Values.Sum();
        _missingButton.Text = missing > 0 ? $"Add {missing} broken part(s)" : "No broken parts to add";
        _missingButton.Disabled = missing == 0;

        UiFactory.Clear(_models);
        var offered = RepairServices.OfferedModels(Session.Workshop);
        UiFactory.Clear(_modelKinds);
        foreach (var kind in offered.Select(m => m.Category).Distinct())
        {
            var first = offered.First(m => m.Category == kind);
            var button = CreateButton("", () => SelectModel(first));
            button.Icon = UiIcons.For(first);
            button.TooltipText = $"{kind}s";
            button.ToggleMode = true;
            button.ButtonPressed = kind == _model.Category;
            _modelKinds.AddChild(button);
        }

        foreach (var model in offered.Where(m => m.Category == _model.Category))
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

        var name = UiFactory.CreateLabel($"{quantity}x {ShortModelName(part.Model)} {UiFactory.ShortName(part.Component)}");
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
