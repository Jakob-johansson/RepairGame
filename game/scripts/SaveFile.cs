using System.IO;
using Godot;
using RepairGame.Core.Saving;

/// <summary>Reads and writes the save in Godot's user folder. The format itself lives in Core.</summary>
public static class SaveFile
{
    // user:// is a folder per game outside the project, on Windows %APPDATA%\Godot\app_userdata\RepairGame.
    private static string SavePath => ProjectSettings.GlobalizePath("user://save.json");
    private static string TempPath => SavePath + ".tmp";
    private static string BrokenPath => SavePath + ".broken";
    private static string OldPath => SavePath + ".old";

    public static bool Exists => File.Exists(SavePath);

    public static void Write(SaveGame save)
    {
        // Write to a temp file first, so a crash halfway through never ruins the old save.
        File.WriteAllText(TempPath, SaveGameSerializer.ToJson(save));
        File.Move(TempPath, SavePath, overwrite: true);
    }

    public static SaveGame Read() => SaveGameSerializer.FromJson(File.ReadAllText(SavePath));

    /// <summary>Moves an unreadable save out of the way, so the next autosave doesn't overwrite it.</summary>
    public static void SetAsideBroken() => File.Move(SavePath, BrokenPath, overwrite: true);

    /// <summary>Keeps one copy of the old game when the player starts over.</summary>
    public static void SetAsideOld()
    {
        if (Exists)
            File.Move(SavePath, OldPath, overwrite: true);
    }
}
