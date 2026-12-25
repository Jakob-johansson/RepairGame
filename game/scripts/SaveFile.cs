using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using RepairGame.Core.Saving;

/// <summary>
/// Reads and writes the saves in Godot's user folder. The format itself lives in Core.
/// There is one file for each game, and the first one has the name it had when there was only one.
/// </summary>
public static class SaveFile
{
    // user:// is a folder per game outside the project, on Windows %APPDATA%\Godot\app_userdata\RepairGame.
    private static string PathOf(int slot) =>
        ProjectSettings.GlobalizePath(slot == 1 ? "user://save.json" : $"user://save_{slot}.json");

    private static IEnumerable<int> Slots => Enumerable.Range(1, SaveSummary.MaxGames);

    public static bool Exists(int slot) => File.Exists(PathOf(slot));

    /// <summary>The games that are saved, with the last one that was played first.</summary>
    public static IReadOnlyList<int> NewestFirst() =>
        Slots.Where(Exists).OrderByDescending(slot => File.GetLastWriteTimeUtc(PathOf(slot))).ToList();

    public static int? FirstEmpty() => Slots.Where(slot => !Exists(slot)).Select(slot => (int?)slot).FirstOrDefault();

    public static void Write(int slot, SaveGame save)
    {
        // Write to a temp file first, so a crash halfway through never ruins the old save.
        var temp = PathOf(slot) + ".tmp";
        File.WriteAllText(temp, SaveGameSerializer.ToJson(save));
        File.Move(temp, PathOf(slot), overwrite: true);
    }

    public static SaveGame Read(int slot) => SaveGameSerializer.FromJson(File.ReadAllText(PathOf(slot)));

    /// <summary>What to show about a game, or null if the file is broken.</summary>
    public static SaveSummary? Peek(int slot)
    {
        try
        {
            return SaveSummary.Of(Read(slot));
        }
        catch (Exception e)
        {
            GD.PushWarning($"Could not read {PathOf(slot)}: {e.Message}");
            return null;
        }
    }

    /// <summary>Moves an unreadable save out of the way, and returns the new name of the file.</summary>
    public static string SetAsideBroken(int slot) => Rename(slot, ".broken");

    /// <summary>Takes a game away from the list. The file itself is kept until the next one is deleted from the same place.</summary>
    public static void Delete(int slot) => Rename(slot, ".old");

    private static string Rename(int slot, string ending)
    {
        var path = PathOf(slot) + ending;
        File.Move(PathOf(slot), path, overwrite: true);
        return Path.GetFileName(path);
    }
}
