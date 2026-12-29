namespace RepairGame.Core.Player;

/// <summary>The colours to choose from. They are the same ones as in the town, so the player fits in.</summary>
public static class Wardrobe
{
    public static IReadOnlyList<string> HairColors { get; } =
        ["#6a4a40", "#2e2630", "#803832", "#b5653a", "#c8a45c", "#e0c484", "#b9b6c4", "#6f528c", "#3f7f7a"];

    public static IReadOnlyList<string> SkinColors { get; } =
        ["#f6c292", "#e6a578", "#d49a70", "#c48c60", "#8a5a40", "#6a4434"];

    public static IReadOnlyList<string> TopColors { get; } =
        ["#46435a", "#3f6a8c", "#4c7454", "#3a8a7a", "#b88a40", "#9c4048", "#a85a8c", "#6f528c", "#a8a4b8"];

    public static IReadOnlyList<string> PantsColors { get; } =
        ["#44568a", "#41425b", "#4a424e", "#6b5a48", "#4f6350", "#7c7a8c"];

    public static IReadOnlyList<string> ShoeColors { get; } =
        ["#dcd8d8", "#5a5058", "#6b4a44", "#9c4048", "#3f6a8c", "#c8a03c"];

    public static IReadOnlyList<string> HatColors { get; } =
        ["#a0432f", "#33323f", "#3f6a8c", "#4c7454", "#b88a40", "#6f528c", "#a8a4b8"];

    /// <summary>The usual figure has been painted again since the first saves. Whoever had its old colours gets the new ones.</summary>
    public static PlayerProfile Renew(PlayerProfile player) =>
        player is { HairColor: "#54362f", SkinColor: "#e6a578", TopColor: "#33323f", PantsColor: "#38498a", ShoeColor: "#bcb8c2" }
            or { HairColor: "#6b423d", SkinColor: "#f8bd9b", TopColor: "#3f384a", PantsColor: "#41425b", ShoeColor: "#ebe1d7" }
            ? player with
            {
                HairColor = HairColors[0], SkinColor = SkinColors[0], TopColor = TopColors[0], PantsColor = PantsColors[0], ShoeColor = ShoeColors[0]
            }
            : player;

    /// <summary>Somebody new, with the same name and gender. A beard is less common, because it's only one of many looks.</summary>
    public static PlayerProfile Surprise(PlayerProfile player, Random random)
    {
        T Any<T>() where T : struct, Enum => Pick(Enum.GetValues<T>());
        T Pick<T>(IReadOnlyList<T> choices) => choices[random.Next(choices.Count)];

        return player with
        {
            Hair = Any<HairStyle>(),
            HairColor = Pick(HairColors),
            SkinColor = Pick(SkinColors),
            FacialHair = player.Gender != Gender.Woman && random.Next(3) == 0 ? Any<FacialHair>() : FacialHair.None,
            HasGlasses = random.Next(3) == 0,
            Clothes = Any<Clothes>(),
            TopColor = Pick(TopColors),
            PantsColor = Pick(PantsColors),
            ShoeColor = Pick(ShoeColors),
            Headwear = random.Next(2) == 0 ? Any<Headwear>() : Headwear.None,
            HatColor = Pick(HatColors),
            Height = Any<Height>()
        };
    }
}
