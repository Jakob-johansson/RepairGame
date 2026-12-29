using Godot;
using RepairGame.Core.Refurbishing;

/// <summary>
/// Finds portraits by name: "Grandma Inga" uses assets/sprites/portraits/grandma_inga.png, and talking/grandma_inga.png in the dialogue box.
/// All of them are made from the figures by tools/modern_art/townsfolk.py.
/// </summary>
public static class Portraits
{
    // Where the face is in a portrait of 60x78 pixels. Show them at 1x or 2x, so every pixel stays the same size.
    private static readonly Rect2 Face = new(0, 2, 60, 60);
    private static readonly Rect2 CloseFace = new(8, 6, 44, 52);

    /// <summary>The size of a close face. It has room for the ears and the chin of everybody.</summary>
    public static Vector2 CloseFaceSize => CloseFace.Size;

    /// <summary>The portrait, or null if it hasn't been drawn yet.</summary>
    public static Texture2D? Find(string name) =>
        name == OwnPhone.OwnerName ? PlayerPainter.Portrait(GameSession.Instance.Workshop.Player)
        : ArtStyle.Find($"portraits/{FileOf(name)}");

    /// <summary>For the dialogue box: finer pixels, and light from a lamp. Phones and other things only have the ordinary one.</summary>
    public static Texture2D? FindTalking(string name) => ArtStyle.Find($"portraits/talking/{FileOf(name)}") ?? Find(name);

    private static string FileOf(string name) => name.ToLowerInvariant().Replace(' ', '_').Replace("'", "");

    /// <summary>The same portrait without the shoulders, for places with less room.</summary>
    /// <param name="isClose">Only the face, for the smallest places.</param>
    public static Texture2D? FindFace(string name, bool isClose = false) => FaceOf(Find(name), isClose);

    /// <summary>The face in a portrait that is already found, like the player's in a saved game.</summary>
    public static Texture2D? FaceOf(Texture2D? portrait, bool isClose = false)
    {
        if (portrait is null || portrait.GetHeight() <= portrait.GetWidth())
            return portrait;

        return new AtlasTexture { Atlas = portrait, Region = isClose ? CloseFace : Face };
    }
}
