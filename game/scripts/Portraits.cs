using Godot;

/// <summary>Finds portraits by name: "Grandma Inga" uses assets/sprites/portraits/grandma_inga.png.</summary>
public static class Portraits
{
    /// <summary>The portrait, or null if it hasn't been drawn yet.</summary>
    public static Texture2D? Find(string name) =>
        ArtStyle.Find($"portraits/{name.ToLowerInvariant().Replace(' ', '_').Replace("'", "")}");
}
