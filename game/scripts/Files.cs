using System.Collections.Generic;
using Godot;

/// <summary>
/// Loads pictures and sounds, and keeps them until the game closes. Always use this instead of GD.Load.
/// When only C# holds a file, the garbage collector throws it away. If the game asks for it again at that very moment, Godot crashes.
/// It's also faster, because many pictures are needed every time the bench is drawn.
/// </summary>
public static class Files
{
    private static readonly Dictionary<string, Resource> Loaded = new();

    public static T Load<T>(string path) where T : Resource
    {
        if (!Loaded.TryGetValue(path, out var file))
            Loaded[path] = file = GD.Load<T>(path);

        return (T)file;
    }

    /// <summary>The file, or null if it's missing.</summary>
    public static T? Find<T>(string path) where T : Resource =>
        Loaded.ContainsKey(path) || ResourceLoader.Exists(path) ? Load<T>(path) : null;
}
