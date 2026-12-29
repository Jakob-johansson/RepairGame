using System;
using System.Linq;
using Godot;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Story;

/// <summary>
/// The box where people talk. E shows the whole line and then the next one,
/// Esc skips ahead to the next question or the end. Questions are answered with 1-3 or the mouse. The clock stands still while it is open.
/// </summary>
public partial class DialogueBox : PanelContainer
{
    private static readonly Vector2 PortraitSize = new(120, 156);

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

    /// <summary>Everyone of them is in this group.</summary>
    public const string Group = "dialogue_boxes";

    /// <summary>The next step is to choose something to say.</summary>
    public bool IsWaitingForAnswer => _choices.Visible;

    private bool IsTyping => _textLabel.VisibleCharacters >= 0;

    public override void _Ready()
    {
        AddToGroup(Group);
        CustomMinimumSize = new Vector2(800, 0);

        // One edge stays put, so the box grows towards the middle when there are answers to pick from.
        var edge = AtTop ? 88 : 639;
        OffsetLeft = 176;
        OffsetTop = edge;
        OffsetBottom = edge;
        GrowVertical = AtTop ? GrowDirection.End : GrowDirection.Begin;
        Visible = false;

        var margin = UiFactory.CreateMargin(16);
        AddChild(margin);

        var row = UiFactory.CreateRow(16);
        margin.AddChild(row);

        BuildPortrait(row);

        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 4);
        row.AddChild(column);

        var header = new HBoxContainer();
        column.AddChild(header);

        _nameLabel = UiFactory.CreateLabel();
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

        // The name is a small sign, and the words are sunk into the panel.
        var sign = Skins.CreateBox("#3a3550", 3);
        sign.ContentMarginLeft = sign.ContentMarginRight = 10;
        _nameLabel.AddThemeStyleboxOverride("normal", sign);
        _nameLabel.AddThemeColorOverride("font_color", new Color("#f0c890"));

        var words = Skins.CreateInset(8);
        words.ContentMarginLeft = words.ContentMarginRight = 14;
        _textLabel.AddThemeStyleboxOverride("normal", words);
        _textLabel.CustomMinimumSize = new Vector2(0, 97);

        // Line breaks are decided from the full text, so words don't jump down while they are typed out.
        _textLabel.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
        column.AddChild(_textLabel);

        _choices = new VBoxContainer { Visible = false };
        _choices.AddThemeConstantOverride("separation", 6);
        column.AddChild(_choices);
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

        _lettersShown += (float)delta * GameSettings.LettersPerSecond;
        _textLabel.VisibleCharacters = (int)_lettersShown;

        if (_textLabel.VisibleCharacters >= Language.Of(_textLabel.Text).Length)
            ShowWholeLine();
    }

    // Children get unhandled input before their parents, so the room behind never sees these key presses.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        // First the numbers, in case the player uses one of them to talk.
        if (_choices.Visible
            && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: >= Key.Key1 and <= Key.Key3 } key
            && key.PhysicalKeycode - Key.Key1 < _runner!.CurrentLine.Choices!.Count)
            Choose((int)(key.PhysicalKeycode - Key.Key1));
        else if (@event.IsActionPressed("interact"))
            Continue();
        else if (@event.IsActionPressed("cancel"))
            Skip();
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    public override void _ExitTree()
    {
        if (!Visible)
            return;

        Session.IsClockPaused = false;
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

        var dialogue = _runner!.Dialogue;
        if (!dialogue.Repeat)
            Session.SeenDialogues.Add(dialogue.Id);
        if (dialogue.Note is { } note)
            Session.Announce(note);
        else if (dialogue.When == DialogueMoment.Special && dialogue.Id == LongTable.InviteDialogue(dialogue.Customer!))
            Session.Announce(DescribeGuests(dialogue.Customer!));
        else if (dialogue.When == DialogueMoment.Special && dialogue.Id == RadioStory.HelpDialogue(dialogue.Customer!))
            Session.Announce(DescribeStation(dialogue.Customer!));
        else if (dialogue.When == DialogueMoment.Return)
            GiveBack(dialogue.Customer!);

        _onFinished?.Invoke();
    }

    private static void GiveBack(string person)
    {
        ForgottenBox.GiveBack(Session.Workshop, person);
        Session.Sounds.Play("right");
        Session.Announce(ForgottenBox.IsNewlyEmpty(Session.SeenDialogues)
            ? $"{person} has their phone back. That was the last one! Have a look in the box in the storage room."
            : $"{person} has their phone back. There are more in the box in the storage room.");
    }

    private static string DescribeGuests(string person)
    {
        var count = LongTable.SaidYes(Session.SeenDialogues).Count;
        return count < LongTable.EnoughGuests ? $"{person} is coming to the long table! {count} of {LongTable.EnoughGuests} so far."
            : $"{person} is coming to the long table! That makes {count}. You can put up the note on the board.";
    }

    private static string DescribeStation(string person)
    {
        var count = RadioStory.Found(Session.SeenDialogues).Count;
        return count < RadioStory.EnoughHelpers ? $"{person} is in! {count} of {RadioStory.EnoughHelpers} for Radio Main Street."
            : count > RadioStory.EnoughHelpers ? $"{person} is in, too! It's getting crowded up there."
            : $"{person} is in! Now the station has everything, except a mast. There is a jar for it on the notice board.";
    }

    /// <summary>Everybody has a voice of their own, that follows from the letters in the name.</summary>
    private static float VoiceOf(string speaker) => 0.75f + speaker.Sum(letter => letter) % 13 * 0.05f;

    private void ShowLine()
    {
        var line = _runner!.CurrentLine;
        Session.Sounds.Play("talk", pitch: VoiceOf(line.Speaker));

        _nameLabel.Text = line.Speaker;
        _relationLabel.Text = _runner.Dialogue.Customer is { } person and not SundayCalls.Caller
            ? Session.Workshop.Relationships.Describe(person)
            : "";
        _promptLabel.Text = _runner.IsWaitingForChoice ? "" : Keys.Fill(_runner.IsLastLine ? "[{interact}] Close" : "[{interact}] Next");
        _choices.Visible = false;
        _textLabel.Text = Keys.Fill(Session.Workshop.Player.FillIn(line.Text));
        _textLabel.VisibleCharacters = 0;
        _lettersShown = 0;

        _portrait.Texture = Portraits.FindTalking(line.Speaker);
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
