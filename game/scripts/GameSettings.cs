using Godot;

/// <summary>What the player has chosen in the settings. Kept apart from the save, so a new game doesn't reset it.</summary>
public static class GameSettings
{
    public const int MaxVolume = 10;

    private const string Path = "user://settings.cfg";
    private const string Section = "game";

    private static readonly ConfigFile File = new();

    public static bool IsModernLook { get; private set; } = true;

    /// <summary>0 to 10.</summary>
    public static int Volume { get; private set; } = 7;

    public static bool IsMuted { get; private set; }

    public static bool IsFullscreen { get; private set; }

    public static void Load()
    {
        if (File.Load(Path) == Error.Ok)
        {
            // The look had a section of its own before there were other settings.
            IsModernLook = File.GetValue("look", "modern", true).AsBool();
            Volume = Mathf.Clamp(File.GetValue(Section, "volume", Volume).AsInt32(), 0, MaxVolume);
            IsMuted = File.GetValue(Section, "muted", false).AsBool();
            IsFullscreen = File.GetValue(Section, "fullscreen", false).AsBool();
        }

        ApplySound();
        if (IsFullscreen)
            ApplyWindow();
    }

    public static void SetModernLook(bool isModern)
    {
        IsModernLook = isModern;
        Save("look", "modern", isModern);
    }

    public static void SetVolume(int volume)
    {
        Volume = Mathf.Clamp(volume, 0, MaxVolume);
        Save(Section, "volume", Volume);
        ApplySound();
    }

    public static void SetMuted(bool isMuted)
    {
        IsMuted = isMuted;
        Save(Section, "muted", isMuted);
        ApplySound();
    }

    public static void SetFullscreen(bool isFullscreen)
    {
        IsFullscreen = isFullscreen;
        Save(Section, "fullscreen", isFullscreen);
        ApplyWindow();
    }

    private static void Save(string section, string key, Variant value)
    {
        File.SetValue(section, key, value);
        File.Save(Path);
    }

    // Every sound in the game goes through bus 0, called Master. 7 is the volume the sounds were made for.
    private static void ApplySound()
    {
        AudioServer.SetBusMute(0, IsMuted || Volume == 0);
        if (Volume > 0)
            AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Volume / 7f));
    }

    private static void ApplyWindow() => DisplayServer.WindowSetMode(
        IsFullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
}
