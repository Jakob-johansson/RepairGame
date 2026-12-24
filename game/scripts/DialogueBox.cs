using System;
using Godot;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Story;

/// <summary>
/// The box where people talk. E shows the whole line and then the next one,
/// Esc skips ahead to the next question or the end. Questions are answered with 1-3 or the mouse. The clock stands still while it is open.
/// </summary>
public partial class DialogueBox : PanelContainer
{
    private const float LettersPerSecond = 45f;
    private static readonly Vector2 PortraitSize = new(96, 96);

    /// <summary>In the rooms people stand at the bottom, so there the box is at the top.</summary>
    public bool AtTop { get; init; }

    private DialogueRunner? _runner;
    private Action? _onFinished;
    private float _lettersShown;

    private TextureRect _portrait = null!;
    private ColorRect _portraitPlaceholder = null!;
    private Label _portraitInitial = null!;
    private Label _nameLabel = null!;
    private Label _promptLabel = null!;
    private Label _textLabel = null!;
    private Label _relationLabel = null!;
    private VBoxContainer _choices = null!;

    private static GameSession Session => GameSession.Instance;

    private bool IsTyping => _textLabel.VisibleCharacters >= 0;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(800, 0);

        // One edge stays put, so the box grows towards the middle when there are answers to pick from.
        var edge = AtTop ? 88 : 639;
        OffsetLeft = 176;
        OffsetTop = edge;
        OffsetBottom = edge;
        GrowVertical = AtTop ? GrowDirection.End : GrowDirection.Begin;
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
        _nameLabel.AddThemeColorOverride("font_color", new Color(ArtStyle.Pick("#e0a458", "#ffffff")));
        header.AddThemeConstantOverride("separation", 16);
        header.AddChild(_nameLabel);

        _relationLabel = UiFactory.CreateLabel();
        _relationLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _relationLabel.Modulate = new Color(1, 1, 1, 0.6f);
        header.AddChild(_relationLabel);

        _promptLabel = UiFactory.CreateLabel();
        _promptLabel.Modulate = new Color(1, 1, 1, 0.6f);
        header.AddChild(_promptLabel);

        _textLabel = UiFactory.CreateLabel();
        _textLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _textLabel.CustomMinimumSize = new Vector2(0, 81);

        // In the evening style the name is a purple tag, and the text is dark on light paper.
        if (ArtStyle.IsModern)
        {
            _nameLabel.AddThemeStyleboxOverride("normal", CreatePaper("#6b3fa0", 10, 0));
            _textLabel.AddThemeStyleboxOverride("normal", CreatePaper("#e9e0f2", 14, 8));
            _textLabel.AddThemeColorOverride("font_color", new Color("#2a2440"));
            _textLabel.CustomMinimumSize = new Vector2(0, 97);
        }

        // Line breaks are decided from the full text, so words don't jump down while they are typed out.
        _textLabel.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
        column.AddChild(_textLabel);

        _choices = new VBoxContainer { Visible = false };
        _choices.AddThemeConstantOverride("separation", 6);
        column.AddChild(_choices);
    }

    private static StyleBoxFlat CreatePaper(string color, int marginX, int marginY)
    {
        var paper = new StyleBoxFlat { BgColor = new Color(color), ContentMarginLeft = marginX, ContentMarginRight = marginX };
        paper.ContentMarginTop = paper.ContentMarginBottom = marginY;
        paper.SetCornerRadiusAll(4);
        return paper;
    }

    /// <summary>Starts a conversation. <paramref name="onFinished"/> runs when it ends or is skipped.</summary>
    public void Open(Dialogue dialogue, Action? onFinished = null)
    {
        _runner = new DialogueRunner(dialogue);
        _onFinished = onFinished;
        Session.IsClockPaused = true;
        Session.TalkingTo = dialogue.Customer;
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
            Skip();
        else if (_choices.Visible
            && @event is InputEventKey { Pressed: true, Echo: false, Keycode: >= Key.Key1 and <= Key.Key3 } key
            && key.Keycode - Key.Key1 < _runner!.CurrentLine.Choices!.Count)
            Choose((int)(key.Keycode - Key.Key1));
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    public override void _ExitTree()
    {
        if (!Visible)
            return;

        Session.IsClockPaused = false;
        Session.TalkingTo = null;
    }

    private void Continue()
    {
        if (IsTyping)
        {
            ShowWholeLine();
            return;
        }

        // A question has to be answered before the conversation goes on.
        if (_runner!.IsWaitingForChoice)
            return;

        _runner.Advance();
        ShowLineOrFinish();
    }

    private void Skip()
    {
        if (_runner!.IsWaitingForChoice)
        {
            ShowWholeLine();
            return;
        }

        _runner.Skip();
        ShowLineOrFinish();
    }

    private void Choose(int index)
    {
        var choice = _runner!.Choose(index);

        if (_runner.Dialogue.Customer is { } person)
            Session.Workshop.Relationships.ChangeFriendship(person, choice.Friendship);

        ShowLine();
    }

    private void ShowLineOrFinish()
    {
        if (_runner!.IsFinished)
            Finish();
        else
            ShowLine();
    }

    private void Finish()
    {
        Visible = false;
        Session.IsClockPaused = false;
        Session.TalkingTo = null;

        var dialogue = _runner!.Dialogue;
        if (!dialogue.Repeat)
            Session.SeenDialogues.Add(dialogue.Id);
        if (dialogue.Note is { } note)
            Session.Message = note;
        else if (dialogue.When == DialogueMoment.Special && dialogue.Id == LongTable.InviteDialogue(dialogue.Customer!))
            Session.Message = DescribeGuests(dialogue.Customer!);

        _onFinished?.Invoke();
    }

    private static string DescribeGuests(string person)
    {
        var count = LongTable.Guests(Session.SeenDialogues).Count;
        return count < LongTable.EnoughGuests ? $"{person} is coming to the long table! {count} of {LongTable.EnoughGuests} so far."
            : $"{person} is coming to the long table! That makes {count}. You can put up the note on the board.";
    }

    private void ShowLine()
    {
        Session.Sounds.Play("talk");
        var line = _runner!.CurrentLine;

        _nameLabel.Text = line.Speaker;
        _relationLabel.Text = _runner.Dialogue.Customer is { } person
            ? Session.Workshop.Relationships.Describe(person)
            : "";
        _promptLabel.Text = _runner.IsWaitingForChoice ? "" : _runner.IsLastLine ? "[E] Close" : "[E] Next";
        _choices.Visible = false;
        _textLabel.Text = line.Text;
        _textLabel.VisibleCharacters = 0;
        _lettersShown = 0;

        _portrait.Texture = Portraits.Find(line.Speaker);
        _portraitPlaceholder.Visible = _portrait.Texture is null;
        _portraitInitial.Text = line.Speaker.Length > 0 ? line.Speaker[..1] : "?";
    }

    private void ShowWholeLine()
    {
        // -1 is Godot's value for "show everything".
        _textLabel.VisibleCharacters = -1;

        // The answers appear once the question has been asked.
        if (_runner!.IsWaitingForChoice && !_choices.Visible)
            ShowChoices();
    }

    private void ShowChoices()
    {
        foreach (var child in _choices.GetChildren())
        {
            // QueueFree waits until the end of the frame, so take the old buttons out right away.
            _choices.RemoveChild(child);
            child.QueueFree();
        }

        var choices = _runner!.CurrentLine.Choices!;
        for (var i = 0; i < choices.Count; i++)
        {
            var index = i;
            var button = new Button
            {
                Text = $"{i + 1}. {choices[i].Text}",
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.None
            };
            button.Pressed += () => Choose(index);
            _choices.AddChild(button);
        }

        _choices.Visible = true;
    }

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
