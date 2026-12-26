using System;
using Godot;

/// <summary>What the volumes in the settings are for. Everything except All is a bus of its own, that ends up in All.</summary>
public enum SoundChannel { All, Music, Effects, Steps, Weather }

/// <summary>What the player has chosen in the settings. Kept apart from the save, so a new game doesn't reset it.</summary>
public static class GameSettings
{
    public const int MaxVolume = 10;

    /// <summary>The volume the sounds were made for.</summary>
    public const int NormalVolume = 7;

    /// <summary>The window can be this many times as big as the game is made for.</summary>
    public static readonly float[] WindowSizes = [1, 1.25f, 1.5f, 2];

    public static readonly float[] TextSpeeds = [25, 45, 90, 100000];
    public static readonly float[] ReadingTimes = [0.7f, 1, 1.8f];
    public static readonly float[] DayPaces = [1, 0.7f];
    public static readonly float[] PointerSpeeds = [0.6f, 1, 1.5f];

    private const string Path = "user://settings.cfg";
    private const string Section = "game";

    private static readonly ConfigFile File = new();
    private static readonly int[] Volumes = new int[Enum.GetValues<SoundChannel>().Length];

    public static bool IsMuted { get; private set; }

    /// <summary>No sound while the player is in another program.</summary>
    public static bool IsQuietWhenAway { get; private set; }

    public static bool IsFullscreen { get; private set; }

    /// <summary>A place in <see cref="WindowSizes"/>.</summary>
    public static int WindowSize { get; private set; }

    public static bool HasVSync { get; private set; }

    /// <summary>Opens the menu when the player goes to another program while the shop is open.</summary>
    public static bool PausesWhenAway { get; private set; }

    /// <summary>The tips about what can be done in a room. The goals of the first days are always shown.</summary>
    public static bool ShowsTips { get; private set; }

    /// <summary>A place in <see cref="TextSpeeds"/>.</summary>
    public static int TextSpeed { get; private set; }

    /// <summary>A place in <see cref="ReadingTimes"/>.</summary>
    public static int ReadingTime { get; private set; }

    /// <summary>A place in <see cref="DayPaces"/>.</summary>
    public static int DayPace { get; private set; }

    /// <summary>A place in <see cref="PointerSpeeds"/>, for the gamepad.</summary>
    public static int PointerSpeed { get; private set; }

    /// <summary>A place in <see cref="Language.Names"/>.</summary>
    public static int LanguageNumber { get; private set; }

    public static float LettersPerSecond => TextSpeeds[TextSpeed];

    /// <summary>How long notices and captions stay, compared with the usual time.</summary>
    public static float ReadingFactor => ReadingTimes[ReadingTime];

    /// <summary>How fast the clock goes, compared with the usual pace.</summary>
    public static float DayFactor => DayPaces[DayPace];

    /// <summary>The bus of a sound, for the Bus of an AudioStreamPlayer.</summary>
    public static string BusOf(SoundChannel channel) => channel == SoundChannel.All ? "Master" : channel.ToString();

    public static void Load()
    {
        foreach (var channel in Enum.GetValues<SoundChannel>())
        {
            if (AudioServer.GetBusIndex(BusOf(channel)) >= 0)
                continue;

            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, BusOf(channel));
        }

        // A missing file is an empty one, and then everything gets the usual value.
        File.Load(Path);
        ReadAll();
        Language.Choose(LanguageNumber);
        Keys.Load(File);
        ApplySound();
        ApplyVSync();
        if (IsFullscreen || WindowSize > 0)
            ApplyWindow();
    }

    private static void ReadAll()
    {
        foreach (var channel in Enum.GetValues<SoundChannel>())
            Volumes[(int)channel] = Read(NameOf(channel), NormalVolume, MaxVolume);

        IsMuted = Read("muted", false);
        IsQuietWhenAway = Read("quiet_when_away", false);
        IsFullscreen = Read("fullscreen", false);
        WindowSize = Read("window_size", 0, WindowSizes.Length - 1);
        HasVSync = Read("vsync", true);
        PausesWhenAway = Read("pause_when_away", true);
        ShowsTips = Read("tips", true);
        TextSpeed = Read("text_speed", 1, TextSpeeds.Length - 1);
        ReadingTime = Read("reading_time", 1, ReadingTimes.Length - 1);
        LanguageNumber = Read("language", 0, Language.Names.Length - 1);
        PointerSpeed = Read("pointer_speed", 1, PointerSpeeds.Length - 1);
        DayPace = Read("day_pace", 0, DayPaces.Length - 1);
    }

    public static int GetVolume(SoundChannel channel) => Volumes[(int)channel];

    public static void SetVolume(SoundChannel channel, int volume)
    {
        Volumes[(int)channel] = Mathf.Clamp(volume, 0, MaxVolume);
        Save(NameOf(channel), GetVolume(channel));
        ApplySound();
    }

    public static void SetMuted(bool isMuted)
    {
        Save("muted", IsMuted = isMuted);
        ApplySound();
    }

    public static void SetQuietWhenAway(bool isQuiet) => Save("quiet_when_away", IsQuietWhenAway = isQuiet);

    public static void SetFullscreen(bool isFullscreen)
    {
        Save("fullscreen", IsFullscreen = isFullscreen);
        ApplyWindow();
    }

    /// <summary>Also leaves the full screen, because otherwise nothing would happen.</summary>
    public static void SetWindowSize(int size)
    {
        Save("window_size", WindowSize = size);
        SetFullscreen(false);
    }

    public static void SetVSync(bool isOn)
    {
        Save("vsync", HasVSync = isOn);
        ApplyVSync();
    }

    public static void SetPausesWhenAway(bool pauses) => Save("pause_when_away", PausesWhenAway = pauses);
    public static void SetShowsTips(bool shows) => Save("tips", ShowsTips = shows);
    public static void SetTextSpeed(int speed) => Save("text_speed", TextSpeed = speed);
    public static void SetReadingTime(int time) => Save("reading_time", ReadingTime = time);
    public static void SetLanguage(int number)
    {
        Save("language", LanguageNumber = number);
        Language.Choose(number);
    }

    public static void SetPointerSpeed(int speed) => Save("pointer_speed", PointerSpeed = speed);
    public static void SetDayPace(int pace) => Save("day_pace", DayPace = pace);

    /// <summary>The player went to another program, or came back.</summary>
    public static void SetAway(bool isAway)
    {
        AudioServer.SetBusMute(0, isAway && IsQuietWhenAway || IsSilent(SoundChannel.All));
    }

    /// <summary>The biggest window that fits on the player's screen.</summary>
    public static int BiggestWindow
    {
        get
        {
            var screen = DisplayServer.ScreenGetUsableRect().Size;
            var biggest = 0;
            for (var i = 1; i < WindowSizes.Length; i++)
                if (SizeOf(i) is var size && size.X <= screen.X && size.Y <= screen.Y)
                    biggest = i;
            return biggest;
        }
    }

    public static Vector2I SizeOf(int window) => (Vector2I)(new Vector2(1152, 648) * WindowSizes[window]);

    internal static void Save(string key, Variant value)
    {
        File.SetValue(Section, key, value);
        File.Save(Path);
    }

    private static bool Read(string key, bool usual) => File.GetValue(Section, key, usual).AsBool();

    private static int Read(string key, int usual, int max) => Mathf.Clamp(File.GetValue(Section, key, usual).AsInt32(), 0, max);

    // The first version only had one volume, so that one keeps its name.
    private static string NameOf(SoundChannel channel) =>
        channel == SoundChannel.All ? "volume" : $"volume_{channel.ToString().ToLowerInvariant()}";

    private static bool IsSilent(SoundChannel channel) => GetVolume(channel) == 0 || channel == SoundChannel.All && IsMuted;

    private static void ApplySound()
    {
        foreach (var channel in Enum.GetValues<SoundChannel>())
        {
            var bus = AudioServer.GetBusIndex(BusOf(channel));
            AudioServer.SetBusMute(bus, IsSilent(channel));
            if (GetVolume(channel) > 0)
                AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb((float)GetVolume(channel) / NormalVolume));
        }
    }

    private static void ApplyVSync() =>
        DisplayServer.WindowSetVsyncMode(HasVSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);

    private static void ApplyWindow()
    {
        DisplayServer.WindowSetMode(IsFullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        if (IsFullscreen)
            return;

        // In the middle of the screen the window is on.
        var size = SizeOf(Mathf.Min(WindowSize, BiggestWindow));
        var screen = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        DisplayServer.WindowSetSize(size);
        DisplayServer.WindowSetPosition(screen.Position + (screen.Size - size) / 2);
    }
}
