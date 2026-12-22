namespace RepairGame.Core.Dialogues;

/// <summary>Steps through a dialogue one line at a time.</summary>
public class DialogueRunner
{
    private readonly Dialogue _dialogue;
    private int _index;

    public string DialogueId => _dialogue.Id;
    public bool IsFinished => _index >= _dialogue.Lines.Count;
    public bool IsLastLine => _index == _dialogue.Lines.Count - 1;

    public DialogueLine CurrentLine => IsFinished
        ? throw new InvalidOperationException("The dialogue is finished.")
        : _dialogue.Lines[_index];

    public DialogueRunner(Dialogue dialogue)
    {
        _dialogue = dialogue;
    }

    public void Advance()
    {
        if (IsFinished)
            throw new InvalidOperationException("The dialogue is finished.");

        _index++;
    }
}
