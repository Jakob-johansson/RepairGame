namespace RepairGame.Core.Player;

public enum Gender { Man, Woman, Neither }

public enum HairStyle { Messy, Short, Long, Bun }

public enum FacialHair { None, Beard, Mustache }

public enum Clothes { Hoodie, Sweater, Stripes, Coat, Apron, Dungarees, Dress }

public enum Headwear { None, Cap, Beanie }

public enum Height { Tall, Medium, Short }

/// <summary>
/// Who the player is, and what they look like. The colours are hex codes from <see cref="Wardrobe"/>.
/// Without any choices it's the person the game had before there was a character creator.
/// </summary>
/// <param name="Figure">Which of the ready-made figures it is, counted from 1, or 0 if nobody has chosen yet (see <see cref="FigureOrClosest"/>).
/// As long as there are such figures, the choices of hair and clothes aren't used.</param>
public record PlayerProfile(
    string Name = PlayerProfile.DefaultName,
    Gender Gender = Gender.Neither,
    HairStyle Hair = HairStyle.Messy,
    string HairColor = "#6a4a40",
    string SkinColor = "#f6c292",
    FacialHair FacialHair = FacialHair.None,
    bool HasGlasses = false,
    Clothes Clothes = Clothes.Hoodie,
    string TopColor = "#46435a",
    string PantsColor = "#44568a",
    string ShoeColor = "#dcd8d8",
    Headwear Headwear = Headwear.None,
    string HatColor = "#a0432f",
    Height Height = Height.Tall,
    int Figure = 0)
{
    public const string DefaultName = "Alex";
    public const int MaxNameLength = 12;

    /// <summary>Without spaces around it, and never empty or too long for the screen.</summary>
    public static string CleanName(string? name)
    {
        var words = (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var clean = string.Join(' ', words);
        if (clean.Length > MaxNameLength)
            clean = clean[..MaxNameLength].TrimEnd();

        return clean == "" ? DefaultName : clean;
    }

    /// <summary>The chosen figure, or the one that is most like what was chosen before there were any: a player from an old save should still look like themselves.</summary>
    public int FigureOrClosest() => this switch
    {
        { Figure: > 0 } => Figure,
        { FacialHair: not FacialHair.None } => 2,
        { Hair: HairStyle.Long } or { Gender: Gender.Woman, Clothes: Clothes.Dungarees } => 4,
        { Hair: HairStyle.Bun } or { Gender: Gender.Woman } => 3,
        _ => 1
    };

    /// <summary>What somebody calls Dad's child.</summary>
    public string Child => Gender switch
    {
        Gender.Man => "son",
        Gender.Woman => "daughter",
        _ => "kid"
    };

    /// <summary>Puts the player into a text: {name} and {child}.</summary>
    public string FillIn(string text) => text.Replace("{name}", Name).Replace("{child}", Child);
}
