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
        isBuyingPhone ? Accessory.ScreenGuard
        : job.FirstFault switch
        {
            ComponentType.Screen => Accessory.ScreenGuard,
            ComponentType.ChargingPort => Accessory.Cable,
            ComponentType.Battery => Accessory.PowerBank,
            _ => Accessory.Case
        };

    public static string HintFor(RepairJob job, bool isBuyingPhone = false) =>
        isBuyingPhone ? "I hope this one stays free from scratches."
        : job.FirstFault switch
        {
            ComponentType.Screen => "It shares a pocket with my keys. Is that bad?",
            ComponentType.ChargingPort => "I have to wiggle the plug at home, too.",
            ComponentType.Battery => "I'm on the bus all day, far from any socket.",
            ComponentType.Camera => "I may have dropped it. Twice. Before lunch.",
            ComponentType.Keyboard or ComponentType.Fan => "It rides around loose in my bag all day.",
            null when job.AppHelp is not null => "It slips out of my hands all the time.",
            _ => "It fell down the stairs. All of them."
        };

    public static double ChanceFor(Accessory suggestion, Accessory best) =>
        suggestion == best ? RightChance : WrongChance;
}
