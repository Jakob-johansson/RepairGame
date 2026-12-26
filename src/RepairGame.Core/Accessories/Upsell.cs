using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;

namespace RepairGame.Core.Accessories;

/// <summary>
/// What a customer says while paying, and which accessory suits them. The hint follows from the repair,
/// so the player who listens sells more than the one who guesses.
/// </summary>
public static class Upsell
{
    public const double RightChance = 0.75;
    public const double WrongChance = 0.1;

    public static Accessory BestFor(RepairJob job, bool isBuyingPhone = false) =>
        AccessoryCatalog.IsLaptop(job.Device.Model) ? BestForLaptop(job, isBuyingPhone)
        : AccessoryCatalog.NeedsTv(job.Device.Model) ? !isBuyingPhone && job.FirstFault == ComponentType.PowerSupply ? Accessory.Cable : Accessory.Controller
        : job.Device.Model.IsWatch ? !isBuyingPhone && job.FirstFault == ComponentType.Battery ? Accessory.PowerBank : Accessory.Strap
        : isBuyingPhone ? Accessory.ScreenGuard
        : job.FirstFault switch
        {
            ComponentType.Screen => Accessory.ScreenGuard,
            ComponentType.ChargingPort => Accessory.Cable,
            ComponentType.Battery => Accessory.PowerBank,
            _ => Accessory.Case
        };

    private static Accessory BestForLaptop(RepairJob job, bool isBuying) => job.FirstFault switch
    {
        _ when isBuying => Accessory.Sleeve,
        ComponentType.ChargingPort => Accessory.Cable,
        ComponentType.Battery => Accessory.PowerBank,
        null when job.AppHelp is not null => Accessory.Mouse,
        _ => Accessory.Sleeve
    };

    public static string HintFor(RepairJob job, bool isBuyingPhone = false) =>
        AccessoryCatalog.NeedsTv(job.Device.Model) ? HintForTvConsole(job, isBuyingPhone)
        : job.Device.Model.IsWatch && (isBuyingPhone || job.FirstFault != ComponentType.Battery) ? HintForWatch(isBuyingPhone)
        : isBuyingPhone ? "I hope this one stays free from scratches."
        : job.FirstFault switch
        {
            ComponentType.Screen when AccessoryCatalog.IsLaptop(job.Device.Model) => "It shares a bag with my lunch box. Is that bad?",
            null when job.AppHelp is not null && AccessoryCatalog.IsLaptop(job.Device.Model) => "The touchpad and I are not on speaking terms.",
            ComponentType.Screen => "It shares a pocket with my keys. Is that bad?",
            ComponentType.ChargingPort => "I have to wiggle the plug at home, too.",
            ComponentType.Battery => "I'm on the bus all day, far from any socket.",
            ComponentType.Camera => "I may have dropped it. Twice. Before lunch.",
            ComponentType.Keyboard or ComponentType.Fan => "It rides around loose in my bag all day.",
            ComponentType.Stick => "I may have thrown it. The boss was cheating.",
            ComponentType.CartridgeSlot => "It lives at the bottom of my school bag.",
            null when job.AppHelp is not null => "It slips out of my hands all the time.",
            _ => "It fell down the stairs. All of them."
        };

    private static string HintForTvConsole(RepairJob job, bool isBuying) =>
        isBuying ? "There are two of us at home. We take turns, and we both hate it."
        : job.FirstFault == ComponentType.PowerSupply ? "The old cable went with a bang too."
        : "My sister wants to play as well. We only have the one.";

    private static string HintForWatch(bool isBuying) =>
        isBuying ? "Is this the only colour it comes in? The strap, I mean." : "The strap smells like a gym bag. It is a gym bag, nearly.";

    public static double ChanceFor(Accessory suggestion, Accessory best) =>
        suggestion == best ? RightChance : WrongChance;
}
