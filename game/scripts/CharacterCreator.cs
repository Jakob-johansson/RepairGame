using System;
using System.Collections.Generic;
using Godot;
using RepairGame.Core.Player;

/// <summary>
/// Where the player chooses a name, a gender and a look. Used for a new game, and in front of the mirror in the flat.
/// Nothing is changed until the player is done. The look is one of the ready-made figures, see <see cref="PlayerPainter.Figures"/>.
/// </summary>
public partial class CharacterCreator : PanelContainer
{
    private const int FigureScale = 4;
    private const int CardFigureScale = 3;
    private const int PlannedFigures = 4;
    private const float LabelWidth = 108f;
    private const float WordWidth = 124f;
    private const float SecondsPerStep = 0.11f;
    private const float SecondsPerTurn = 2.4f;

    private static readonly Vector2 CardSize = new(136, 232);

    private readonly List<Action> _refreshers = new();
    private readonly Random _random = new();
    private PlayerProfile _player = new();
    private Action<PlayerProfile> _onDone = _ => { };

    private LineEdit _name = null!;
    private TextureRect _figure = null!;
    private TextureRect _portrait = null!;
    private Button _doneButton = null!;
    private float _time;

    public CharacterCreator()
    {
        Visible = false;
        Position = new Vector2(139, 84);
        CustomMinimumSize = new Vector2(874, 0);
    }

    public override void _Ready()
    {
        var content = UiFactory.CreatePanelContent(this, "Who are you?", closesWithE: false);
        var columns = UiFactory.CreateRow(20);
        content.AddChild(columns);
        BuildPreview(columns);
        BuildChoices(columns);
        BuildButtons(content);
    }

    public void Open(PlayerProfile player, string doneText, Action<PlayerProfile> onDone)
    {
        _onDone = onDone;
        _doneButton.Text = doneText;
        _name.Text = player.Name;
        Change(player);
        Visible = true;
    }

    /// <summary>E closes most panels, but here it's a letter in many names, and nobody wants to lose a new look by mistake.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && @event.IsActionPressed("interact"))
            GetViewport().SetInputAsHandled();
    }

    private void Finish()
    {
        Visible = false;
        _onDone(_player with { Name = PlayerProfile.CleanName(_name.Text) });
    }

    private void Change(PlayerProfile player)
    {
        _player = player;
        _portrait.Texture = Portraits.FaceOf(PlayerPainter.Portrait(player));
        foreach (var refresh in _refreshers)
            refresh();
    }

    // --- The figure ---

    /// <summary>Walks on the spot, and turns around now and then so all sides are seen.</summary>
    public override void _Process(double delta)
    {
        if (!Visible)
            return;

        _time += (float)delta;
        var facing = ((int)(_time / SecondsPerTurn) % 4) switch { 0 => Facing.Down, 1 => Facing.Side, 2 => Facing.Up, _ => Facing.Side };
        _figure.Texture = CharacterArt.PlayerFrame(_player, 1 + (int)(_time / SecondsPerStep) % 8, facing);
        _figure.FlipH = (int)(_time / SecondsPerTurn) % 4 == 3;
    }

    private void BuildPreview(Container parent)
    {
        var column = UiFactory.CreateColumn(10);
        parent.AddChild(column);

        var frame = new PanelContainer { CustomMinimumSize = new Vector2(196, 292) };
        frame.AddThemeStyleboxOverride("panel", Skins.CreateInset(10));
        column.AddChild(frame);
        _figure = CreatePicture(new Vector2(40, 66) * FigureScale);
        frame.AddChild(_figure);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddChild(row);
        var small = new PanelContainer();
        small.AddThemeStyleboxOverride("panel", Skins.CreateInset(4));
        row.AddChild(small);
        _portrait = CreatePicture(new Vector2(120, 120));
        small.AddChild(_portrait);
    }

    private static TextureRect CreatePicture(Vector2 size) => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        CustomMinimumSize = size,
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
        SizeFlagsVertical = SizeFlags.ShrinkEnd,
        TextureFilter = TextureFilterEnum.Nearest
    };

    // --- The choices ---

    private void BuildChoices(Container parent)
    {
        var rows = CreateRows();
        parent.AddChild(rows);

        _name = new LineEdit { MaxLength = PlayerProfile.MaxNameLength, CustomMinimumSize = new Vector2(240, 0), PlaceholderText = PlayerProfile.DefaultName };
        _name.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(16));
        _name.TextSubmitted += _ => _name.ReleaseFocus();
        AddRow(rows, "Name").AddChild(_name);

        AddChoice(rows, "Gender", p => p.Gender, (p, value) => p with
        {
            Gender = value,
            FacialHair = value == Gender.Woman ? FacialHair.None : p.FacialHair
        }, value => value == Gender.Neither ? "Neither" : value.ToString());

        if (PlayerPainter.Figures.Count > 0)
            BuildFigures(rows);
        else
            BuildLooks(rows);
    }

    private static VBoxContainer CreateRows()
    {
        var rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride("separation", 6);
        return rows;
    }

    /// <summary>The ready-made figures beside each other. The empty places are for those that aren't drawn yet.</summary>
    private void BuildFigures(Container rows)
    {
        rows.AddChild(Skins.CreateText("Look", Skins.Dim));
        var row = UiFactory.CreateRow(12);
        rows.AddChild(row);

        foreach (var number in PlayerPainter.Figures)
        {
            var card = new Button { CustomMinimumSize = CardSize, FocusMode = FocusModeEnum.None };
            card.Pressed += () => Change(_player with { Figure = number });
            row.AddChild(card);

            var picture = CreatePicture(new Vector2(40, 66) * CardFigureScale);
            picture.MouseFilter = MouseFilterEnum.Ignore;
            picture.Texture = CharacterArt.PlayerFrame(new PlayerProfile(Figure: number), 0, Facing.Down);
            picture.Position = new Vector2((CardSize.X - 40 * CardFigureScale) / 2, CardSize.Y - 66 * CardFigureScale - 12);
            card.AddChild(picture);

            _refreshers.Add(() =>
            {
                var isChosen = _player.FigureOrClosest() == number;
                foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
                    card.AddThemeStyleboxOverride(state, Skins.CreateBox(isChosen ? "#3f5688" : "#1f2440", 4,
                        isChosen ? "#fff4dc" : state == "normal" ? "#1a1e33" : "#ffc870", 3));
            });
        }

        for (var i = PlayerPainter.Figures.Count; i < PlannedFigures; i++)
        {
            var empty = new PanelContainer { CustomMinimumSize = CardSize };
            empty.AddThemeStyleboxOverride("panel", Skins.CreateBox("#1a1e3380", 4, "#1a1e33", 3));
            row.AddChild(empty);
            var text = Skins.CreateText("Coming\nsoon", Skins.Dim);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.VerticalAlignment = VerticalAlignment.Center;
            empty.AddChild(text);
        }
    }

    private void BuildLooks(Container rows)
    {
        var hair = AddChoice(rows, "Hair", p => p.Hair, (p, value) => p with { Hair = value });
        AddColors(hair, Wardrobe.HairColors, p => p.HairColor, (p, color) => p with { HairColor = color });
        AddColors(AddRow(rows, "Skin"), Wardrobe.SkinColors, p => p.SkinColor, (p, color) => p with { SkinColor = color });

        var face = AddChoice(rows, "Face", p => p.FacialHair, (p, value) => p with { FacialHair = value }, value => value == FacialHair.None ? "Smooth" : value.ToString());
        AddToggle(face, "Glasses", p => p.HasGlasses, (p, value) => p with { HasGlasses = value });

        var clothes = AddChoice(rows, "Clothes", p => p.Clothes, (p, value) => p with { Clothes = value });
        AddColors(clothes, Wardrobe.TopColors, p => p.TopColor, (p, color) => p with { TopColor = color });
        AddColors(AddRow(rows, "Trousers"), Wardrobe.PantsColors, p => p.PantsColor, (p, color) => p with { PantsColor = color });
        AddColors(AddRow(rows, "Shoes"), Wardrobe.ShoeColors, p => p.ShoeColor, (p, color) => p with { ShoeColor = color });

        var hat = AddChoice(rows, "Hat", p => p.Headwear, (p, value) => p with { Headwear = value });
        AddColors(hat, Wardrobe.HatColors, p => p.HatColor, (p, color) => p with { HatColor = color });
        AddChoice(rows, "Height", p => p.Height, (p, value) => p with { Height = value });
    }

    private static HBoxContainer AddRow(Container parent, string name)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 34) };
        row.AddThemeConstantOverride("separation", 6);
        parent.AddChild(row);

        var label = Skins.CreateText(name, Skins.Dim);
        label.CustomMinimumSize = new Vector2(LabelWidth, 0);
        row.AddChild(label);
        return row;
    }

    /// <summary>A word with an arrow on each side.</summary>
    private HBoxContainer AddChoice<T>(Container parent, string name, Func<PlayerProfile, T> read, Func<PlayerProfile, T, PlayerProfile> write,
        Func<T, string>? describe = null) where T : struct, Enum
    {
        var row = AddRow(parent, name);
        var values = Enum.GetValues<T>();
        var word = UiFactory.CreateLabel();
        word.CustomMinimumSize = new Vector2(WordWidth, 0);
        word.HorizontalAlignment = HorizontalAlignment.Center;

        row.AddChild(CreateArrow("left", () => Step(-1)));
        row.AddChild(word);
        row.AddChild(CreateArrow("right", () => Step(1)));
        _refreshers.Add(() => word.Text = describe?.Invoke(read(_player)) ?? read(_player).ToString());
        return row;

        void Step(int step)
        {
            var next = (Array.IndexOf(values, read(_player)) + step + values.Length) % values.Length;
            Change(write(_player, values[next]));
        }
    }

    private static Button CreateArrow(string icon, Action run)
    {
        var button = new Button { Icon = UiIcons.Get(icon), CustomMinimumSize = new Vector2(30, 30), FocusMode = FocusModeEnum.None };
        button.Pressed += run;
        return button;
    }

    private void AddToggle(Container row, string text, Func<PlayerProfile, bool> read, Func<PlayerProfile, bool, PlayerProfile> write)
    {
        var button = new Button { FocusMode = FocusModeEnum.None };
        button.Pressed += () => Change(write(_player, !read(_player)));
        row.AddChild(button);
        _refreshers.Add(() => button.Text = $"{text}: {(read(_player) ? "yes" : "no")}");
    }

    private void AddColors(Container row, IReadOnlyList<string> colors, Func<PlayerProfile, string> read, Func<PlayerProfile, string, PlayerProfile> write)
    {
        foreach (var color in colors)
        {
            var button = new Button { CustomMinimumSize = new Vector2(28, 28), SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.None };
            button.Pressed += () => Change(write(_player, color));
            row.AddChild(button);
            _refreshers.Add(() =>
            {
                var isChosen = read(_player) == color;
                foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
                    button.AddThemeStyleboxOverride(state, Skins.CreateBox(color, 4,
                        isChosen ? "#fff4dc" : state == "normal" ? "#1a1e33" : "#ffc870", isChosen ? 3 : 2));
            });
        }
    }

    private void BuildButtons(Container parent)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", 12);
        parent.AddChild(row);
        if (PlayerPainter.Figures.Count == 0)
            row.AddChild(UiFactory.CreateMenuButton("Surprise me", () => Change(Wardrobe.Surprise(_player, _random)), 170));
        _doneButton = UiFactory.CreateMenuButton("", Finish, 220);
        row.AddChild(_doneButton);
    }
}
