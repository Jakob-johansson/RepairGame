using System;
using Godot;

/// <summary>Letters to click on, for somebody who writes a name with a gamepad.</summary>
public partial class LetterBoard : PanelContainer
{
    private static readonly string[] Rows = ["1234567890", "QWERTYUIOPÅ", "ASDFGHJKLÖÄ", "ZXCVBNM.-!?"];

    private bool _isBig = true;

    public event Action<char>? Written;
    public event Action? Erased;
    public event Action? Finished;

    public override void _Ready()
    {
        Visible = false;
        var margin = UiFactory.CreateMargin(10);
        AddChild(margin);
        var rows = UiFactory.CreateColumn(4);
        margin.AddChild(rows);

        foreach (var letters in Rows)
        {
            var row = AddRow(rows);
            foreach (var letter in letters)
                AddButton(row, letter.ToString(), 44, () => Written?.Invoke(_isBig ? letter : char.ToLowerInvariant(letter)));
        }

        var bottom = AddRow(rows);
        AddButton(bottom, "Aa", 70, () => _isBig = !_isBig);
        AddButton(bottom, "Space", 200, () => Written?.Invoke(' '));
        AddButton(bottom, "Erase", 100, () => Erased?.Invoke());
        AddButton(bottom, "Done", 100, () => Finished?.Invoke());
    }

    /// <summary>In the half of the window where the field isn't.</summary>
    public void ShowFor(Control field)
    {
        _isBig = true;
        Visible = true;
        ResetSize();
        var isLow = field.GetGlobalRect().GetCenter().Y > 324;
        Position = new Vector2((1152 - Size.X) / 2, isLow ? 20 : 628 - Size.Y);
    }

    /// <summary>A name starts with a capital, and goes on with small letters.</summary>
    public void UseSmallLetters() => _isBig = false;

    private static HBoxContainer AddRow(Container rows)
    {
        var row = UiFactory.CreateRow(4);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        rows.AddChild(row);
        return row;
    }

    private static void AddButton(Container row, string text, float width, Action run)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(width, 40) };
        button.Pressed += run;
        row.AddChild(button);
    }
}
