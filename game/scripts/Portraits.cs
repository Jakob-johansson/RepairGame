using Godot;
using RepairGame.Core.Refurbishing;

/// <summary>Finds portraits by name: "Grandma Inga" uses assets/sprites/portraits/grandma_inga.png.</summary>
public static class Portraits
{
    // Where the face is in a portrait of 60x78 pixels.
    private static readonly Rect2 Face = new(0, 10, 60, 60);
    private static readonly Rect2 CloseFace = new(8, 17, 44, 44);

    /// <summary>The portrait, or null if it hasn't been drawn yet.</summary>
    public static Texture2D? Find(string name) =>
        name == OwnPhone.OwnerName ? PlayerPainter.Portrait(GameSession.Instance.Workshop.Player)
        : ArtStyle.Find($"portraits/{name.ToLowerInvariant().Replace(' ', '_').Replace("'", "")}");

    /// <summary>The same portrait without the shoulders, for places with less room.</summary>
    /// <param name="isClose">Only the face, for the smallest places.</param>
    public static Texture2D? FindFace(string name, bool isClose = false)
    {
        var portrait = Find(name);
        if (portrait is null || portrait.GetHeight() <= portrait.GetWidth())
            return portrait;

        return new AtlasTexture { Atlas = portrait, Region = isClose ? CloseFace : Face };
    }
}
