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
public record PlayerProfile(
    string Name = PlayerProfile.DefaultName,
    Gender Gender = Gender.Neither,
    HairStyle Hair = HairStyle.Messy,
    string HairColor = "#54362f",
    string SkinColor = "#e6a578",
    FacialHair FacialHair = FacialHair.None,
    bool HasGlasses = false,
    Clothes Clothes = Clothes.Hoodie,
    string TopColor = "#33323f",
    string PantsColor = "#38498a",
    string ShoeColor = "#bcb8c2",
    Headwear Headwear = Headwear.None,
    string HatColor = "#a0432f",
    Height Height = Height.Tall)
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
