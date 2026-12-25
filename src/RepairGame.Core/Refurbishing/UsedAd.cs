using RepairGame.Core.Devices;

namespace RepairGame.Core.Refurbishing;

/// <summary>What really comes in the mail when somebody answers an ad.</summary>
public enum AdKind
{
    Honest,
    EmptyBox,
    Picture,
    ShopDummy,
    Copy,
    NeverSent
}

/// <summary>An ad for a used device on the computer.</summary>
/// <param name="Sign">The words in the ad that give a scam away, or an empty text when it's honest. They can always be read before buying.</param>
/// <param name="Device">What is sent, or null when it's a scam.</param>
public record UsedAd(
    DeviceModel Model, AdKind Kind, string Title, string Text, string Seller, string SellerInfo, int Price, string Sign, Device? Device)
{
    public const int Shipping = 29;

    public int Cost => Price + Shipping;
    public bool IsScam => Kind != AdKind.Honest;

    /// <summary>What the player finds in the mailbox the morning after.</summary>
    public string Arrival => Kind switch
    {
        AdKind.EmptyBox => $"The box for a {Model.Name} came in the mail. There's nothing in it.",
        AdKind.Picture => $"An envelope came, with a glossy picture of a {Model.Name}.",
        AdKind.ShopDummy => $"The {Model.Name} came in the mail. It's plastic all the way through, made for a shop window.",
        AdKind.Copy => $"The {Model.Name} came in the mail. The buttons are painted on, and the name is spelled wrong.",
        AdKind.NeverSent => $"No {Model.Name} in the mail. {Seller} doesn't exist anymore.",
        _ => $"The {Model.Name} from {Seller} came in the mail. It's waiting at your bench."
    };
}
