using RepairGame.Core.Devices;

namespace RepairGame.Core.Refurbishing;

/// <summary>
/// Writes the ads for used devices. Honest sellers say what's wrong, and every scam has a sign in the text.
/// A good price is not a sign: whoever reads the whole ad is never fooled, and whoever only looks at the price may be.
/// </summary>
public class UsedAdGenerator(Random random)
{
    public const int FirstDay = 3;
    public const int AdsPerDay = 4;
    public const double ScamChance = 0.4;
    public const double WorkingChance = 0.15;
    public const double TwoFaultsChance = 0.2;

    private sealed record Scam(AdKind Kind, string Title, string Text, string Sign, string? SellerInfo = null);

    // {m} is the model, {t} is "phone", "tablet" or "laptop".
    private static readonly Scam[] Scams =
    [
        new(AdKind.EmptyBox, "{m}, like new!", "Original box for {m}, with all the papers. Not a scratch on it. It has been on a shelf the whole time, never in a pocket.", "Original box for"),
        new(AdKind.EmptyBox, "{m} with everything", "Everything that came with it: the box, the manual and the bag. Clean and tidy, from a home without pets. The {t} itself is with my son now, and he loves it.", "itself is with my son now"),
        new(AdKind.Picture, "{m}, fantastic price", "Sharp colours, and no scratches at all. 10 x 15 cm, glossy. I send it in an envelope the same day.", "10 x 15 cm, glossy"),
        new(AdKind.Picture, "{m}, what a beauty", "You get exactly what you see in the picture, which is the picture. It has made me happy for two years. Now it can hang on your wall.", "which is the picture"),
        new(AdKind.ShopDummy, "{m} from a shop", "From a shop that closed. Never used and never charged. It has only been in the window, and it weighs almost nothing!", "weighs almost nothing"),
        new(AdKind.ShopDummy, "{m}, mint condition", "Perfect on the outside, not one mark. The screen always shows the same nice picture, so you never have to charge it.", "always shows the same nice picture"),
        new(AdKind.Copy, "{m}, bought abroad", "From a very friendly man on a beach. He said it's just as good as a real {m}. Hardly used, because I can't find the button.", "just as good as a real"),
        new(AdKind.Copy, "{m}, rare edition", "Looks great, and turns heads everywhere. The name on the back has one letter too many, so it must be rare.", "one letter too many"),
        new(AdKind.NeverSent, "{m}, must go TODAY", "Works perfectly, no faults. Pay first, and I'll send it when I get home. No questions, please, I'm very busy.", "No questions, please", "Joined today. Nothing sold yet."),
        new(AdKind.NeverSent, "{m}, half price!!", "Nothing wrong with it. I'm on an oil rig, so nobody can come and look at it. Send the money, and my cousin takes care of the rest.", "nobody can come and look at it", "Joined yesterday. Nothing sold yet.")
    ];

    private static readonly Dictionary<ComponentType, string[]> Faults = new()
    {
        [ComponentType.Battery] = ["Dies at 40 percent, every single time.", "Only lives as long as the cable is in."],
        [ComponentType.Screen] = ["It met my bathroom floor. The glass lost.", "The screen went black, but it still makes sounds."],
        [ComponentType.ChargingPort] = ["You have to hold the cable just right, or it won't charge.", "It stopped charging. New cable, same thing."],
        [ComponentType.Motherboard] = ["Stone dead. My neighbour changed the battery, and it's still dead.", "It turned itself off in March and has not been back since."],
        [ComponentType.Camera] = ["Every photo looks like it's foggy outside.", "The camera shows a black square, and nothing else."],
        [ComponentType.Keyboard] = ["There was an accident with juice. Half the letters are on strike.", "The E, the R and the space bar have given up."],
        [ComponentType.Fan] = ["Sounds like a hair dryer, gets hot and turns itself off.", "It rattles, and then it gets too hot to hold."],
        [ComponentType.Stick] = ["Everybody in the game runs to the left. All the time.", "The stick is worn down. We played a lot that winter."],
        [ComponentType.CartridgeSlot] = ["It can't find the game. The game is right there.", "The slot is loose. You can shake the game in, sometimes."],
        [ComponentType.DiscDrive] = ["It takes the disc, thinks for a while and gives it back.", "The drive has started to growl. At me, I think."],
        [ComponentType.PowerSupply] = ["Lightning, one evening in July. It hasn't said a word since.", "There was a pop, and then a smell. Now there's nothing."],
        [ComponentType.Crown] = ["The wheel on the side turns and turns, and nobody at home notices.", "The little wheel fell off in the garden. I have it in a jar."],
        [ComponentType.Sensor] = ["It can't find my pulse. My doctor can.", "It counts steps when I sit still, and none when I walk."]
    };

    private static readonly string[] HonestTitles = ["{m}, needs repair", "{m} for somebody handy", "{m}, broken", "{m}, sold as it is", "Broken {m}, cheap"];
    private static readonly string[] Endings = ["The rest works, as far as I know.", "Otherwise it has been kind to me.", "I have a new one now, so it only takes up space.", "No idea what a repair costs, so make of it what you can."];
    private static readonly string[] Sellers = ["attic_queen", "Mr Tidy", "garage_dad", "sellsitall", "purple_teapot", "two_left_socks", "bikes_and_bits", "night_shift_77", "the_other_anna", "moving_out_soon"];

    public List<UsedAd> Generate(IReadOnlyList<DeviceModel> models)
    {
        var sellers = Shuffle(Sellers);
        var scams = Shuffle(Scams);
        var ads = new List<UsedAd>();
        for (var i = 0; i < AdsPerDay; i++)
        {
            // There's always something worth buying.
            var isScam = i > 0 && random.NextDouble() < ScamChance;
            var model = models[random.Next(models.Count)];
            ads.Add(isScam ? CreateScam(scams[i], model, sellers[i]) : CreateHonest(model, sellers[i]));
        }

        return Shuffle(ads);
    }

    /// <summary>Somebody who is in a hurry to sell, or in a hurry to fool someone.</summary>
    internal UsedAd GenerateBargain(IReadOnlyList<DeviceModel> models)
    {
        var model = models[random.Next(models.Count)];
        var ad = random.NextDouble() < ScamChance ? CreateScam(Pick(Scams), model, Pick(Sellers)) : CreateBroken(model, Pick(Sellers));
        return ad with { Price = RoundPrice(UsedPhonePrices.Broken(model) * (0.55 + random.NextDouble() * 0.25)) };
    }

    private UsedAd CreateScam(Scam scam, DeviceModel model, string seller) => new(
        model,
        scam.Kind,
        Fill(scam.Title, model),
        Fill(scam.Text, model),
        seller,
        scam.SellerInfo ?? DescribeSeller(),
        RoundPrice(UsedPhonePrices.Broken(model) * (1.1 + random.NextDouble() * 0.7)),
        scam.Sign,
        Device: null);

    private UsedAd CreateHonest(DeviceModel model, string seller)
    {
        if (random.NextDouble() < WorkingChance)
            return new UsedAd(model, AdKind.Honest, Fill("{m}, works fine", model),
                "Nothing wrong with it. I got a new one for my birthday, so this one only lies in a drawer. You can try it before you buy it.",
                seller, DescribeSeller(), RoundPrice(UsedPhonePrices.Working(model) * (0.62 + random.NextDouble() * 0.14)), "", Device.CreateWorking(model));

        return CreateBroken(model, seller);
    }

    private UsedAd CreateBroken(DeviceModel model, string seller)
    {
        var offers = new PhoneOfferGenerator(random);
        var first = offers.PickFault(model.Components);
        ComponentType? second = random.NextDouble() < TwoFaultsChance ? offers.PickFault(model.Components.Where(c => c != first)) : null;
        var device = Device.CreateBroken(model, first, second);

        var text = Pick(Faults[first]) + (second is { } other ? $" And one more thing: {Pick(Faults[other])}" : $" {Pick(Endings)}");
        var price = UsedPhonePrices.Broken(model) * (0.85 + random.NextDouble() * 0.4) * (second is null ? 1 : 0.75);
        return new UsedAd(model, AdKind.Honest, Fill(Pick(HonestTitles), model), text, seller, DescribeSeller(), RoundPrice(price), "", device);
    }

    private string DescribeSeller() => $"Member for {random.Next(2, 9)} years. {random.Next(3, 60)} things sold.";

    private static string Fill(string text, DeviceModel model) =>
        text.Replace("{m}", model.Name).Replace("{t}", model.Category.ToString().ToLowerInvariant());

    private static int RoundPrice(double price) => (int)Math.Round(price / 10) * 10;

    private T Pick<T>(T[] options) => options[random.Next(options.Length)];

    private List<T> Shuffle<T>(IEnumerable<T> items) => items.OrderBy(_ => random.Next()).ToList();
}
