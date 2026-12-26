namespace RepairGame.Core.Apps;

public enum AppProblem
{
    Slow,
    StrangeAds,
    HardToRead
}

/// <param name="IsMistake">The customer lost something they wanted to keep.</param>
public record AppResult(string Message, bool IsMistake = false);

/// <summary>
/// A customer whose phone, tablet or laptop isn't broken, only confusing. The player looks around in it, finds the cause and asks
/// the customer if it's better. The problem says what bothers them, never what causes it.
/// </summary>
public class AppHelp
{
    public const double StorageGb = 64;
    public const double PhotosGb = 21;

    /// <summary>A phone with less free space than this is slow.</summary>
    public const double FreeGbNeeded = 6;

    /// <summary>An app that uses more than this makes everything else slow.</summary>
    public const int HighLoad = 60;

    public const int MaxTextSize = 4;
    public const int MaxBrightness = 5;
    public const int BrightEnough = 3;

    public const int DamagePerApp = 3;

    /// <summary>More than it costs to send somebody home. Photos can't be downloaded again.</summary>
    public const int DamageForPhotos = 6;

    private readonly List<PhoneApp> _apps;
    private readonly HashSet<PhoneApp> _stopped = new();
    private readonly double _systemGb;

    public AppProblem Problem { get; }
    public IReadOnlyList<PhoneApp> Apps => _apps;
    public double TrashGb { get; private set; }

    /// <summary>False when they have been moved or deleted.</summary>
    public bool HasPhotos { get; private set; } = true;

    public bool ArePhotosOnStick { get; private set; }

    /// <summary>Some want to keep every photo, and others never look at them. What they say about it is <see cref="PhotoOpinion"/>.</summary>
    public bool LovesPhotos { get; }

    /// <summary>The answer when the player asks if the photos can go.</summary>
    public string PhotoOpinion { get; }

    /// <summary>1 is tiny, <see cref="MaxTextSize"/> is one word at a time.</summary>
    public int TextSize { get; private set; }

    public int WantedTextSize { get; }
    public int Brightness { get; private set; }

    /// <summary>How much reputation the mistakes will cost.</summary>
    public int Damage { get; private set; }

    /// <summary>The customer has looked at the phone and is happy with it.</summary>
    public bool IsApproved { get; private set; }

    internal AppHelp(
        AppProblem problem, IEnumerable<PhoneApp> apps, double freeGb, double trashGb = 1.2,
        int textSize = 2, int wantedTextSize = 2, int brightness = 4, bool lovesPhotos = true, string photoOpinion = "")
    {
        Problem = problem;
        _apps = apps.ToList();
        TrashGb = trashGb;
        TextSize = textSize;
        WantedTextSize = wantedTextSize;
        Brightness = brightness;
        LovesPhotos = lovesPhotos;
        PhotoOpinion = photoOpinion;
        _systemGb = StorageGb - freeGb - trashGb - PhotosGb - _apps.Sum(a => a.SizeGb);
    }

    public double FreeGb => StorageGb - _systemGb - TrashGb - (HasPhotos ? PhotosGb : 0) - _apps.Sum(a => a.SizeGb);

    /// <summary>Who sends the ads, or null when there are none.</summary>
    public string? AdSender => _apps.FirstOrDefault(a => a.IsShady)?.Maker;

    public bool IsSlow => FreeGb < FreeGbNeeded || _apps.Any(a => LoadOf(a) > HighLoad);

    public bool IsSolved => !IsSlow && AdSender is null && TextSize == WantedTextSize && Brightness >= BrightEnough;

    public int LoadOf(PhoneApp app) => _stopped.Contains(app) ? 0 : app.Load;

    /// <summary>Something a person with experience would look at twice. Photos and settings are never pointed out.</summary>
    public bool IsSuspect(PhoneApp app) =>
        app.IsShady || LoadOf(app) > HighLoad || (FreeGb < FreeGbNeeded && !app.IsMissed);

    // --- What the player can do ---

    public AppResult Uninstall(PhoneApp app)
    {
        if (!_apps.Remove(app))
            throw new InvalidOperationException($"{app.Name} is not on the phone.");

        if (!app.IsMissed)
            return new AppResult(app.IsShady ? $"{app.Name} is gone. It asked if you were really sure. Twice." : $"{app.Name} is gone. Nobody will notice.");

        Damage += DamagePerApp;
        return new AppResult($"\"Wait, where did {app.Name} go? I use that!\"", IsMistake: true);
    }

    public AppResult Stop(PhoneApp app)
    {
        if (!_apps.Contains(app))
            throw new InvalidOperationException($"{app.Name} is not on the phone.");

        var wasHeavy = LoadOf(app) > HighLoad;
        _stopped.Add(app);
        return new AppResult(wasHeavy ? $"{app.Name} was stuck. Everything takes a deep breath." : $"{app.Name} is stopped. No big difference.");
    }

    public AppResult EmptyTrash()
    {
        TrashGb = 0;
        return new AppResult("The photo trash is empty. They were thrown away already.");
    }

    /// <summary>The customer keeps every photo, but it takes a while. See <see cref="Days.WorkDay.MovePhotos"/>.</summary>
    internal AppResult MovePhotos()
    {
        TakePhotos();
        ArePhotosOnStick = true;
        return new AppResult("\"All of them? Even the blurry ones? Oh, thank you!\"");
    }

    /// <summary>Quick and free. Whether it's a mistake depends on whose photos they are.</summary>
    public AppResult DeletePhotos()
    {
        TakePhotos();
        if (!LovesPhotos)
            return new AppResult("\"Oh, that's better. I won't miss a single one.\"");

        Damage += DamageForPhotos;
        return new AppResult("\"All of them? But I told you what was in there...\"", IsMistake: true);
    }

    private void TakePhotos()
    {
        if (!HasPhotos)
            throw new InvalidOperationException("The photos are already gone from here.");

        HasPhotos = false;
    }

    public void SetTextSize(int size) => TextSize = Math.Clamp(size, 1, MaxTextSize);

    public void SetBrightness(int brightness) => Brightness = Math.Clamp(brightness, 1, MaxBrightness);

    /// <summary>"Is it better now?" The answer is a clue when it isn't.</summary>
    internal string Ask()
    {
        IsApproved = IsSolved;
        if (IsApproved)
            return Problem switch
            {
                AppProblem.Slow => "Oh! It answers before I'm done asking.",
                AppProblem.StrangeAds => "It's so quiet. I almost miss the toaster.",
                _ => "There it is! I can read again."
            };

        return AdSender is not null ? "There it was again! Another ad."
            : IsSlow ? "Hm. It's still thinking about it."
            : Brightness < BrightEnough ? "Is it night in there? I see almost nothing."
            : TextSize < WantedTextSize ? "The letters look like ants."
            : "Now I see one word at a time.";
    }
}
