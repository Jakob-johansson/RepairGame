using System;
using Godot;
using RepairGame.Core.Dialogues;

/// <summary>
/// The box at the bottom of the screen where people talk. E shows the whole line and then the next one,
/// Esc skips the conversation. The clock stands still while it is open.
/// </summary>
public partial class DialogueBox : PanelContainer
{
    private const float LettersPerSecond = 45f;
    private static readonly Vector2 PortraitSize = new(96, 96);

    private DialogueRunner? _runner;
    private Action? _onFinished;
    private float _lettersShown;

    private TextureRect _portrait = null!;
    private ColorRect _portraitPlaceholder = null!;
    private Label _portraitInitial = null!;
    private Label _nameLabel = null!;
    private Label _promptLabel = null!;
    private Label _textLabel = null!;

    private static GameSession Session => GameSession.Instance;

    private bool IsTyping => _textLabel.VisibleCharacters >= 0;

    public override void _Ready()
    {
        Position = new Vector2(176, 494);
        CustomMinimumSize = new Vector2(800, 0);
        Visible = false;

        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 16);
        AddChild(margin);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        margin.AddChild(row);

        BuildPortrait(row);

        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 4);
        row.AddChild(column);

        var header = new HBoxContainer();
        column.AddChild(header);

        _nameLabel = UiFactory.CreateLabel();
        _nameLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _nameLabel.AddThemeColorOverride("font_color", new Color("#e0a458"));
        header.AddChild(_nameLabel);

        _promptLabel = UiFactory.CreateLabel();
        _promptLabel.Modulate = new Color(1, 1, 1, 0.6f);
        header.AddChild(_promptLabel);

        _textLabel = UiFactory.CreateLabel();
        _textLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _textLabel.CustomMinimumSize = new Vector2(0, 81);

        // Line breaks are decided from the full text, so words don't jump down while they are typed out.
        _textLabel.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
        column.AddChild(_textLabel);
    }

    /// <summary>Starts a conversation. <paramref name="onFinished"/> runs when it ends or is skipped.</summary>
    public void Open(Dialogue dialogue, Action? onFinished = null)
    {
        _runner = new DialogueRunner(dialogue);
        _onFinished = onFinished;
        Session.IsClockPaused = true;
        Visible = true;
        ShowLine();
    }

    public override void _Process(double delta)
    {
        if (!Visible || !IsTyping)
            return;

        _lettersShown += (float)delta * LettersPerSecond;
        _textLabel.VisibleCharacters = (int)_lettersShown;

        if (_textLabel.VisibleCharacters >= _textLabel.Text.Length)
            ShowWholeLine();
    }

    // Children get unhandled input before their parents, so the room behind never sees these key presses.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        if (@event.IsActionPressed("interact"))
            Continue();
        else if (@event.IsActionPressed("cancel"))
            Finish();
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    public override void _ExitTree()
    {
        if (Visible)
            Session.IsClockPaused = false;
    }

    private void Continue()
    {
        if (IsTyping)
        {
            ShowWholeLine();
            return;
        }

        _runner!.Advance();

        if (_runner.IsFinished)
            Finish();
        else
            ShowLine();
    }

    private void Finish()
    {
        Visible = false;
        Session.IsClockPaused = false;
        Session.SeenDialogues.Add(_runner!.DialogueId);
        _onFinished?.Invoke();
    }

    private void ShowLine()
    {
        var line = _runner!.CurrentLine;

        _nameLabel.Text = line.Speaker;
        _promptLabel.Text = _runner.IsLastLine ? "[E] Close" : "[E] Next";
        _textLabel.Text = line.Text;
        _textLabel.VisibleCharacters = 0;
        _lettersShown = 0;

        _portrait.Texture = Portraits.Find(line.Speaker);
        _portraitPlaceholder.Visible = _portrait.Texture is null;
        _portraitInitial.Text = line.Speaker.Length > 0 ? line.Speaker[..1] : "?";
    }

    // -1 is Godot's value for "show everything".
    private void ShowWholeLine() => _textLabel.VisibleCharacters = -1;

    private void BuildPortrait(Container parent)
    {
        var frame = new Control
        {
            CustomMinimumSize = PortraitSize,
            SizeFlagsVertical = SizeFlags.ShrinkCenter
        };
        parent.AddChild(frame);

        _portraitPlaceholder = UiFactory.CreateRect(Vector2.Zero, PortraitSize, new Color("#d8cbb5"));
        frame.AddChild(_portraitPlaceholder);

        _portraitInitial = UiFactory.CreateLabel(fontSize: 24);
        _portraitInitial.AddThemeColorOverride("font_color", new Color("#3a2c22"));
        _portraitInitial.Size = PortraitSize;
        _portraitInitial.HorizontalAlignment = HorizontalAlignment.Center;
        _portraitInitial.VerticalAlignment = VerticalAlignment.Center;
        _portraitPlaceholder.AddChild(_portraitInitial);

        _portrait = new TextureRect
        {
            Size = PortraitSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore
        };
        frame.AddChild(_portrait);
    }
}
