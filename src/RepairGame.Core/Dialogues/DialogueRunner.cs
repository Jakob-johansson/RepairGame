namespace RepairGame.Core.Dialogues;

/// <summary>Steps through a dialogue one line at a time, and waits when the player has to answer.</summary>
public class DialogueRunner
{
    private int _index;
    private DialogueLine? _reply;

    public Dialogue Dialogue { get; }
    public bool IsFinished => _index >= Dialogue.Lines.Count;
    public bool IsWaitingForChoice => !IsFinished && CurrentLine.Choices is { Count: > 0 };
    public bool IsLastLine => _index == Dialogue.Lines.Count - 1 && !IsWaitingForChoice;

    public DialogueLine CurrentLine => IsFinished
        ? throw new InvalidOperationException("The dialogue is finished.")
        : _reply ?? Dialogue.Lines[_index];

    public DialogueRunner(Dialogue dialogue)
    {
        Dialogue = dialogue;
    }

    public void Advance()
    {
        if (IsFinished)
            throw new InvalidOperationException("The dialogue is finished.");

        if (IsWaitingForChoice)
            throw new InvalidOperationException("The player has to answer first.");

        _reply = null;
        _index++;
    }

    /// <summary>Answers the current line. The speaker's reply becomes the new current line.</summary>
    public DialogueChoice Choose(int index)
    {
        if (!IsWaitingForChoice)
            throw new InvalidOperationException("There is nothing to answer.");

        var choice = CurrentLine.Choices![index];
        _reply = new DialogueLine(CurrentLine.Speaker, choice.Reply);
        return choice;
    }

    /// <summary>Skips ahead to the next question, or to the end.</summary>
    public void Skip()
    {
        while (!IsFinished && !IsWaitingForChoice)
            Advance();
    }
}
