using Godot;
using RepairGame.Core.Town;

/// <summary>Ralf's quiz. Closing the panel keeps your place, so a question can be thought about for a while.</summary>
public partial class QuizPanel : PanelContainer
{
    private PubQuiz _quiz = null!;
    private Label _question = null!;
    private Label _verdict = null!;
    private VBoxContainer _answers = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(680, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, "Friday quiz");
        _verdict = UiFactory.CreateLabel();
        _verdict.AddThemeColorOverride("font_color", new Color("#ffc070"));
        content.AddChild(_verdict);

        _question = UiFactory.CreateLabel();
        _question.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        content.AddChild(_question);

        _answers = new VBoxContainer();
        _answers.AddThemeConstantOverride("separation", 8);
        content.AddChild(_answers);
    }

    public void Open(PubQuiz quiz)
    {
        _quiz = quiz;
        _verdict.Text = $"Three right wins {PubQuiz.FullPrize} kr, two right wins {PubQuiz.SmallPrize} kr.";
        Refresh();
        Visible = true;
    }

    private void Refresh()
    {
        UiFactory.Clear(_answers);

        if (_quiz.IsOver)
        {
            _question.Text = $"{_quiz.RightAnswers} of {_quiz.Questions.Count} right. " + _quiz.Prize switch
            {
                PubQuiz.FullPrize => $"The whole bar claps, all four of them. You win {PubQuiz.FullPrize} kr!",
                > 0 => $"Second place, and {PubQuiz.SmallPrize} kr.",
                _ => "\"Same time next week,\" says Ralf kindly."
            };
            return;
        }

        _question.Text = $"Question {_quiz.QuestionNumber}: {_quiz.Current.Text}";
        for (var i = 0; i < _quiz.Current.Answers.Count; i++)
        {
            var index = i;
            var button = new Button
            {
                Text = _quiz.Current.Answers[i],
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.None
            };
            button.Pressed += () => Answer(index);
            _answers.AddChild(button);
        }
    }

    private void Answer(int index)
    {
        var question = _quiz.Current;
        var isRight = Session.Day.AnswerQuiz(index);

        Session.Sounds.Play(isRight ? "right" : "nope");
        _verdict.Text = isRight ? "Right!" : $"No! It was: {question.Answers[question.Right]}.";
        Refresh();
    }
}
