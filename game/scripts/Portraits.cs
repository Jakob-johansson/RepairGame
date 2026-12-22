using Godot;

/// <summary>Finds portraits by name: "Grandma Inga" uses assets/sprites/portraits/grandma_inga.png.</summary>
public static class Portraits
{
    private const string Folder = "res://assets/sprites/portraits/";

    /// <summary>The portrait, or null if it hasn't been drawn yet.</summary>
    public static Texture2D? Find(string name)
    {
        var path = $"{Folder}{name.ToLowerInvariant().Replace(' ', '_').Replace("'", "")}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
