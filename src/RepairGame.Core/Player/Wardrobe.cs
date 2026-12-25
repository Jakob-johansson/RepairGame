namespace RepairGame.Core.Player;

/// <summary>The colours to choose from. They are the same ones as in the town, so the player fits in.</summary>
public static class Wardrobe
{
    public static IReadOnlyList<string> HairColors { get; } =
        ["#54362f", "#2e2630", "#803832", "#b5653a", "#c8a45c", "#e0c484", "#b9b6c4", "#6f528c", "#3f7f7a"];

    public static IReadOnlyList<string> SkinColors { get; } =
        ["#f0bf98", "#e6a578", "#d49a70", "#c48c60", "#8a5a40", "#6a4434"];

    public static IReadOnlyList<string> TopColors { get; } =
        ["#33323f", "#3f6a8c", "#4c7454", "#3a8a7a", "#b88a40", "#9c4048", "#a85a8c", "#6f528c", "#a8a4b8"];

    public static IReadOnlyList<string> PantsColors { get; } =
        ["#38498a", "#33344a", "#4a424e", "#6b5a48", "#4f6350", "#7c7a8c"];

    public static IReadOnlyList<string> ShoeColors { get; } =
        ["#bcb8c2", "#5a5058", "#6b4a44", "#9c4048", "#3f6a8c", "#c8a03c"];

    public static IReadOnlyList<string> HatColors { get; } =
        ["#a0432f", "#33323f", "#3f6a8c", "#4c7454", "#b88a40", "#6f528c", "#a8a4b8"];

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
