using RepairGame.Core.Saving;

namespace RepairGame.Core.Town;

/// <param name="Answers">Three answers, shown in this order.</param>
/// <param name="Right">Index of the right answer.</param>
public record QuizQuestion(string Text, IReadOnlyList<string> Answers, int Right);

/// <summary>One evening's quiz: three questions, and prize money for those who know their things.</summary>
public class PubQuiz
{
    public const int QuestionsPerNight = 3;
    public const int FullPrize = 300;
    public const int SmallPrize = 100;

    public static IReadOnlyList<QuizQuestion> AllQuestions { get; } =
    [
        new("What do you always disconnect first in a phone?", ["The camera", "The battery", "The screen"], 1),
        new("How many sides does a hexagon have?", ["Five", "Six", "Eight"], 1),
        new("Which planet is closest to the sun?", ["Mercury", "Venus", "Mars"], 0),
        new("What does a multimeter NOT measure?", ["Voltage", "Resistance", "Weight"], 2),
        new("How many strings does a normal guitar have?", ["Four", "Six", "Seven"], 1),
        new("Which metal is liquid at room temperature?", ["Mercury", "Tin", "Silver"], 0),
        new("What does the W in WWW stand for?", ["Wire", "World", "Window"], 1),
        new("How many legs does a spider have?", ["Six", "Eight", "Ten"], 1),
        new("What softens the glue under a phone screen?", ["Cold", "Water", "Heat"], 2),
        new("Which is the largest ocean?", ["The Pacific", "The Atlantic", "The Indian"], 0),
        new("How many keys does a full piano have?", ["66", "88", "108"], 1),
        new("What is 1024 bytes often called?", ["A megabyte", "A nibble", "A kilobyte"], 2)
    ];

    private int _asked;

    public IReadOnlyList<QuizQuestion> Questions { get; }
    public int RightAnswers { get; private set; }

    public bool IsOver => _asked >= Questions.Count;
    public int QuestionNumber => _asked + 1;
    public QuizQuestion Current => Questions[_asked];

    public int Prize => RightAnswers == Questions.Count ? FullPrize : RightAnswers == Questions.Count - 1 ? SmallPrize : 0;

    /// <summary>New questions every week, and the old ones come back after a month.</summary>
    public PubQuiz(int week)
    {
        var first = week * QuestionsPerNight;
        Questions = Enumerable.Range(first, QuestionsPerNight)
            .Select(i => AllQuestions[i % AllQuestions.Count])
            .ToList();
    }

    internal SavedQuiz Capture() => new(_asked, RightAnswers);

    internal static PubQuiz Restore(int week, SavedQuiz save) =>
        new(week) { _asked = save.Asked, RightAnswers = save.RightAnswers };

    /// <returns>True if the answer was right.</returns>
    internal bool Answer(int index)
    {
        if (IsOver)
            throw new InvalidOperationException("The quiz is over.");

        var isRight = index == Current.Right;
        if (isRight)
            RightAnswers++;

        _asked++;
        return isRight;
    }
}
