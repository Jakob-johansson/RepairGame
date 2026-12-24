namespace RepairGame.Core.Apps;

/// <summary>An app on a customer's phone. What it can do and when it was opened are the clues.</summary>
/// <param name="Maker">Ads tell who sent them, and that is the maker of the app behind them.</param>
/// <param name="Load">How much of the phone it uses right now, in percent.</param>
public record PhoneApp(
    string Name,
    string About,
    string Maker,
    double SizeGb,
    int DaysSinceOpened,
    int DaysSinceInstalled,
    string CanDo,
    int Load,
    bool IsShady = false)
{
    public const int UnusedAfterDays = 60;

    /// <summary>The customer would miss it.</summary>
    public bool IsMissed => !IsShady && DaysSinceOpened < UnusedAfterDays;
}
