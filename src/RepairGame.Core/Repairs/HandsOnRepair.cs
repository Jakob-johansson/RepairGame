using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Town;

namespace RepairGame.Core.Repairs;

/// <summary>
/// A repair, step by step: heat, pry, unscrew, and then the parts are moved by hand. Laptops only have screws.
/// Cables come along with the part, and new parts are taken straight from the drawer.
/// Then it goes together again: shield, glue and screen, or the cover and its screws.
/// </summary>
public class HandsOnRepair(RepairJob job, Workshop workshop, Random random)
{
    /// <summary>The risk of frying the motherboard when a part is taken out with the battery still in.</summary>
    public const double ShortCircuitChance = 0.3;

    public RepairJob Job => job;
    private Device Device => job.Device;
    private DeviceAssembly Assembly => Device.Assembly;

    /// <summary>How many new parts of this kind there are in the drawer.</summary>
    public int GetUsedStock(ComponentType type) => workshop.Inventory.GetUsedCount(PartKey.For(Device.Model, type));
    public int GetStock(ComponentType type) => workshop.Inventory.GetCount(PartKey.For(Device.Model, type));

    /// <summary>The part that is folded or put back last, on top of all the others.</summary>
    public static ComponentType CoverOf(DeviceModel model) => model switch
    {
        { Category: DeviceCategory.Laptop } => ComponentType.Keyboard,
        { IsWatch: true } => ComponentType.Sensor, // it sits in the back
        { HasPaste: true } => ComponentType.DiscDrive, // it hangs below the lid
        _ => ComponentType.Screen
    };

    /// <summary>What gets full of lint or dust, and can be brushed clean from the outside.</summary>
    public static ComponentType DustyPartOf(DeviceModel model) =>
        model.IsWatch ? ComponentType.Crown : model.IsHandheld ? ComponentType.CartridgeSlot : model.IsScrewed ? ComponentType.Fan : ComponentType.ChargingPort;

    /// <summary>Lifts the cover of a laptop or a console or a watch, when all the screws are out.</summary>
    public RepairResult RemoveCover()
    {
        if (!Device.Model.IsScrewed || Assembly.IsOpen)
            return NotPossible("There are no screws to take out.");

        Assembly.Open();
        if (Device.Model.IsWatch)
            return OpenWatch();

        return FindTrace() ?? Done("The last screw is out, and the cover comes off.");
    }

    public RepairResult Heat()
    {
        if (Assembly.IsOpen)
            return NotPossible("It's already open.");
        if (Device.Model.IsScrewed)
            return NotPossible("There's no glue here, only screws.");

        Assembly.Heat();
        return Done("The glue is soft all the way around.");
    }

    public RepairResult Open()
    {
        if (Assembly.IsOpen)
            return NotPossible("It's already open.");
        if (Device.Model.IsScrewed)
            return NotPossible("There's no glue here, only screws.");
        if (!Assembly.IsHeated)
            return NotPossible("The glue is too cold. Warm the edges first.");

        Assembly.Open();
        return Done("Pop! The glue lets go. The screen still hangs in its cable.");
    }

    public RepairResult RemoveShield()
    {
        if (Assembly.IsClosed || !Assembly.IsShieldOn)
            return NotPossible("There are no screws to take out.");

        Assembly.RemoveShield();
        return FindTrace() ?? Done("Four screws, and the shield is off.");
    }

    /// <summary>The first look inside, for a customer who hasn't been quite honest. Null when there is nothing to see.</summary>
    private RepairResult? FindTrace()
    {
        if (job.Lie is null || job.IsLieFound)
            return null;

        job.IsLieFound = true;
        return Done(job.Lie.Trace);
    }

    public RepairResult Clean(ComponentType type)
    {
        var part = Device.GetComponent(type);
        if (part.IsCorroded && CanReach(out _))
        {
            part.CleanContacts();
            workshop.RecordCleaned(type);
            return Done($"The green crust comes off. Now the contacts on the {type.Name()} shine.");
        }

        if (!part.IsDirty)
            return NotPossible("It's already clean in there.");

        part.Clean();
        return Done(type == ComponentType.Fan
            ? "A cloud of dust flies out of the fan. Much quieter."
            : type == ComponentType.CartridgeSlot ? "Crumbs, sand and half a biscuit. Now a game fits again."
            : type == ComponentType.Crown ? "Flour, sand and hand cream. Now the wheel turns again."
            : "Out comes a whole pocket of lint. Much better.");
    }

    /// <summary>Shows a number. Only somebody who knows the part by heart is told what it means.</summary>
    public RepairResult Measure(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;
        if (!Assembly.IsInstalled(type))
            return NotPossible("There's nothing to measure there.");

        var part = Device.GetComponent(type);
        part.IsMeasured = true;
        var reading = Diagnosis.Measure(job, type);

        if (!part.IsTested && !Diagnosis.CanRead(workshop, type))
            return Done($"The {type.Name()} shows {reading}. Is that normal? See Dad's journal.");

        return Done(part.Test()
            ? $"{reading}. The {type.Name()} is fine."
            : part.IsCorroded ? $"{reading}. A bit low. The {type.Name()} has green crust from water. Brush it off!"
            : $"{reading}. That's too low. The {type.Name()} is broken!");
    }

    /// <summary>What a spark hits. The back of a watch lies beside it already, so nothing can touch anything there.</summary>
    public ComponentType PartThatFries => Device.Model.IsWatch ? ComponentType.Sensor : ComponentType.Motherboard;

    /// <summary>True when there is still power in the device, so that taking this part out can make sparks.</summary>
    public bool IsRisky(ComponentType type) =>
        type != Device.Model.PowerPart && type != PartThatFries && Assembly.IsInstalled(type) && Assembly.IsConnected(Device.Model.PowerPart);

    public RepairResult TakeOut(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;
        if (!Assembly.IsInstalled(type))
            return NotPossible($"The {type.Name()} is already out.");

        if (Device.Model.HasPaste && type == ComponentType.Motherboard && Assembly.IsInstalled(ComponentType.Fan))
            return NotPossible("The fan sits on top of it. Take the fan out first.");

        if (FindProblemAbove(type) is { } layer)
            return layer;

        var power = Device.Model.PowerPart;
        var victim = PartThatFries;
        var isRisky = IsRisky(type);
        var sparks = isRisky && random.NextDouble() < ShortCircuitChance;

        Assembly.Disconnect(type);
        Assembly.Remove(type);
        if (Device.Model.HasPaste && type == ComponentType.Fan)
            Assembly.Paste = PasteState.Old;

        if (sparks)
        {
            job.Break(victim);
            Device.GetComponent(victim).Test(); // nobody needs a meter after that
            return new RepairResult(RepairOutcome.Damaged, $"Sparks! The {power.Name()} was still in, and the {victim.Name()} is fried.");
        }

        return Done(isRisky
            ? $"The {type.Name()} is out. Phew. The {power.Name()} first next time!"
            : Device.Model.HasPaste && type == ComponentType.Fan ? "The fan is out. Old paste never sticks twice: wipe it off ({tool_6})."
            : $"The {type.Name()} is out.");
    }

    /// <summary>Puts the same part back.</summary>
    public RepairResult PutBack(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;
        if (FindPasteProblem(type) is { } paste)
            return paste;
        if (FindProblemBelow(type) is { } layer)
            return layer;

        Install(type);
        return Done(Device.GetComponent(type).IsUsed ? $"The used {type.Name()} is back in."
            : Device.GetComponent(type).IsMended ? $"The mended {type.Name()} is back in."
            : Device.GetComponent(type).IsReplaced ? $"The new {type.Name()} is back in." : $"The old {type.Name()} is back in.");
    }

    /// <summary>
    /// Takes a new part from the drawer and puts it in. Nothing stops the player from swapping a part that works,
    /// so a wrong guess costs a part.
    /// </summary>
    /// <param name="isUsed">From the box of used parts. Some of them don't work, and only the meter knows which.</param>
    public RepairResult Fit(ComponentType type, bool isUsed = false)
    {
        if (!CanReach(out var problem))
            return problem;
        if (Assembly.IsInstalled(type))
            return NotPossible($"Take the old {type.Name()} out first.");
        if (Device.GetComponent(type).IsReplaced)
            return NotPossible($"You already have a new {type.Name()} on the mat.");
        if ((isUsed ? GetUsedStock(type) : GetStock(type)) == 0)
            return NotPossible($"There's no {type.Name()} for this one in the drawer.");

        if (Device.GetComponent(type).Need == FaultType.StuckDisc)
            return NotPossible("Somebody's disc is still in there. Close it, and fish the disc out ({tool_2}).");
        if (FindPasteProblem(type) is { } paste)
            return paste;
        if (FindProblemBelow(type) is { } layer)
            return layer;

        var oldPart = workshop.ReplaceComponent(job, type, isUsed, isUsed && random.NextDouble() < PartsDealer.DeadShare);
        Install(type);
        if (Device.Model.HasPaste && type == ComponentType.Motherboard)
            Assembly.Paste = PasteState.Wiped; // nobody has put any on a new board yet
        if (isUsed)
            return Done($"The used {type.Name()} sits. Does it work? Ask the meter ({{tool_4}}).");
        return Done($"Click! The new {type.Name()} sits." + oldPart switch
        {
            OldPart.Kept => " The old one is kept, a new chip can mend it.",
            OldPart.Spare => " Nothing was wrong with the old one, so it's in the drawer.",
            _ => ""
        });
    }

    /// <summary>True when no part is missing, so it can be put together again.</summary>
    public bool HasEveryPart => Device.Model.Components.All(Assembly.IsInstalled);

    public RepairResult AttachShield()
    {
        if (Device.Model.IsScrewed || Assembly.IsClosed || Assembly.IsShieldOn)
            return NotPossible("There's no shield to put back.");
        if (FindHole() is { } hole)
            return hole;

        Assembly.AttachShield();
        return Done("Four screws, and the shield is back on.");
    }

    public RepairResult Glue()
    {
        if (Device.Model.IsScrewed)
            return NotPossible(Device.Model.IsWatch ? "No glue here. The seal keeps the water out." : "No glue here. It only has screws.");
        if (Assembly.IsClosed)
            return NotPossible("It's already closed.");
        if (FindHole() is { } hole)
            return hole;
        if (!Assembly.IsShieldOn)
            return NotPossible("The shield goes on first. Screw it back ({tool_3}).");

        Assembly.Glue();
        return Done("A thin line of glue, all the way around.");
    }

    /// <summary>Lays the cover in its place. The screws are what closes it.</summary>
    public RepairResult PutCoverOn()
    {
        if (!Device.Model.IsScrewed || Assembly.IsClosed)
            return NotPossible("There's no cover to put back.");
        if (FindHole() is { } hole)
            return hole;
        if (Device.Model.IsWatch && Assembly.Seal is SealState.Old or SealState.Gone)
            return NotPossible(Assembly.Seal == SealState.Old ? "The old seal is worn flat. Lift it out with the pick ({tool_2})." : "Without a seal it's a very small bucket. Put a new one in the groove.");

        Assembly.PutCoverOn();
        return Done("The cover is in place. Now the screws.");
    }

    public RepairResult LiftCover()
    {
        if (!Assembly.IsCoverOn)
            return NotPossible("The cover isn't on.");

        Assembly.LiftCover();
        return Done("You lift the cover off again.");
    }

    /// <summary>The last step. Everything that isn't tested is found out now: either it starts or it doesn't.</summary>
    public RepairResult Close()
    {
        if (Assembly.IsClosed)
            return NotPossible("It's already closed.");
        if (FindHole() is { } hole)
            return hole;
        if (Device.Model.IsScrewed && !Assembly.IsCoverOn)
            return NotPossible("The cover goes on first.");
        if (!Device.Model.IsScrewed && !Assembly.IsShieldOn)
            return NotPossible("The shield goes on first. Screw it back ({tool_3}).");
        if (!Device.Model.IsScrewed && !Assembly.IsGlued)
            return NotPossible("It won't stick. The edge needs new glue ({tool_5}).");

        // Saves from older versions can have parts that are in place but not plugged in.
        foreach (var type in Device.Model.Components)
            Assembly.Connect(type);
        Assembly.Close();
        if (Device.Model.IsWatch)
        {
            Seal.Need = Assembly.Seal == SealState.Pressed ? FaultType.NotDipped : FaultType.Leaking;
            return Done("It's shut. But is it tight? Dip it in the glass of water.");
        }

        if (Device.Components.Any(c => c.Need == FaultType.OffCentre) && Device.Components.All(c => !c.IsFaulty && !c.IsDirty))
            return Done("It starts! But the stick pulls to one side. Drag it, and find the middle.");

        return Done(Device.IsWorking
            ? Device.Model.HasPaste ? "The light comes on, and the fan is quiet. It works!" : "The logo lights up. It works!"
            : "You press the button. Something is still wrong with it.");
    }

    // --- Only on consoles ---

    /// <summary>How much paste is right, where 1 is all over the board.</summary>
    public const double LeastPaste = 0.45;
    public const double MostPaste = 0.75;

    public RepairResult WipePaste()
    {
        if (!CanReach(out var problem))
            return problem;
        if (FindPastePlaceProblem() is { } wrong)
            return wrong;
        if (Assembly.Paste != PasteState.Old)
            return NotPossible("It's already clean. Now a drop of new paste ({tool_5}).");

        Assembly.Paste = PasteState.Wiped;
        return Done(Device.GetComponent(ComponentType.Fan).Need == FaultType.DryPaste
            ? "Dry as an old biscuit! No wonder it got hot. Now new paste ({tool_5})."
            : "The chip shines like a mirror. Now new paste ({tool_5}).");
    }

    /// <param name="amount">From 0 to 1. A pea is right, a pancake is not.</param>
    public RepairResult SpreadPaste(double amount)
    {
        if (!CanReach(out var problem))
            return problem;
        if (FindPastePlaceProblem() is { } wrong)
            return wrong;
        if (Assembly.Paste == PasteState.Old)
            return NotPossible("Wipe off the old paste first, with the brush ({tool_6}).");
        if (Assembly.Paste == PasteState.Fresh)
            return NotPossible("There's already a good drop on it. Put the fan back.");

        if (amount < LeastPaste)
            return NotPossible("Too little. It has to be a drop the size of a pea.");
        if (amount > MostPaste)
        {
            Assembly.Paste = PasteState.Old;
            return NotPossible("Oops, a pancake. Wipe it off ({tool_6}) and try again.");
        }

        Assembly.Paste = PasteState.Fresh;
        return Done("A perfect little pea. The fan presses it flat.");
    }

    /// <summary>The player has held the dot of the stick still in the middle.</summary>
    public RepairResult CentreStick()
    {
        if (!Device.Model.IsHandheld)
            return NotPossible("There's no stick on this one.");
        if (!Assembly.IsClosed)
            return NotPossible("Put it together first. It has to be on.");

        var stick = Device.GetComponent(ComponentType.Stick);
        if (stick.IsFaulty)
            return NotPossible("The dot never stands still. This stick is worn out, and needs a new one.");
        if (stick.Need is null)
            return NotPossible("The stick already knows where the middle is.");

        stick.Need = null;
        return Done(Device.IsWorking ? "Right in the middle! The hero stands still. It works!" : "The stick is fine now. Something else is still wrong.");
    }

    /// <summary>A disc that has been stuck is pulled out of a closed console with the pick.</summary>
    public RepairResult PullOutDisc()
    {
        var drive = Device.Components.FirstOrDefault(c => c.Need == FaultType.StuckDisc);
        if (drive is null)
            return NotPossible("There's no disc in there.");
        if (!Assembly.IsClosed)
            return NotPossible("The slot is in the lid. Close it first.");

        drive.Need = null;
        return Done(Device.IsWorking ? "Out it comes! \"Frog Racer 2\". Not even a scratch." : "The disc is out. Something else is still wrong.");
    }

    // --- Only on watches ---

    /// <summary>The seal is not a part of its own. It belongs to the back, and so does what is wrong with it.</summary>
    private Component Seal => Device.GetComponent(ComponentType.Sensor);

    /// <summary>However good the seal was, it isn't after this.</summary>
    private RepairResult OpenWatch()
    {
        var wasLeaking = Seal.Need == FaultType.Leaking;
        Seal.Need = FaultType.Leaking;
        return FindTrace() ?? Done(wasLeaking ? "The back comes off, and out runs a small lake." : "Four screws like grains of sand, and the back comes off.");
    }

    public RepairResult LiftSeal()
    {
        if (FindSealProblem() is { } problem)
            return problem;
        if (Assembly.Seal != SealState.Old)
            return NotPossible("The groove is empty and clean.");

        Assembly.Seal = SealState.Gone;
        return Done("Out it comes, flat and tired. A new one goes in before you close it.");
    }

    public RepairResult LaySeal()
    {
        if (FindSealProblem() is { } problem)
            return problem;
        if (Assembly.Seal != SealState.Gone)
            return NotPossible(Assembly.Seal == SealState.Old ? "The old seal is still in the groove. Lift it out with the pick ({tool_2})." : "There's already a new seal in the groove.");

        Assembly.Seal = SealState.Loose;
        return Done("It lies in the groove. Now press it down, all the way around.");
    }

    /// <summary>The player has gone all the way around with a finger.</summary>
    public RepairResult PressSeal()
    {
        if (FindSealProblem() is { } problem)
            return problem;
        if (Assembly.Seal != SealState.Loose)
            return NotPossible(Assembly.Seal == SealState.Pressed ? "It sits as tight as it can." : "There's no new seal to press down.");

        Assembly.Seal = SealState.Pressed;
        return Done("Not a gap anywhere. That one is going to be tight.");
    }

    /// <summary>The last thing that is done with a watch: bubbles, or no bubbles.</summary>
    public RepairResult Dip()
    {
        if (!Device.Model.IsWatch)
            return NotPossible("Please don't.");
        if (!Assembly.IsClosed)
            return NotPossible("Not while it's open! It would never forgive you.");
        if (Seal.Need == FaultType.Leaking)
            return NotPossible("Bubbles! Water gets in along the edge. Open it, and give it a new seal.");

        Seal.Need = null;
        return Done(Device.IsWorking ? "Not a single bubble. It works!" : "Not a single bubble. But something else is still wrong with it.");
    }

    private RepairResult? FindSealProblem() =>
        !Device.Model.IsWatch ? NotPossible("There's no seal in this one.")
        : Assembly.IsClosed || Assembly.IsCoverOn ? NotPossible("The seal is below the back. Open it first.")
        : null;

    // In a watch the battery lies on top of the screen, so one goes out first and in last.
    private RepairResult? FindProblemAbove(ComponentType type) =>
        Device.Model.IsWatch && type == ComponentType.Screen && Assembly.IsInstalled(ComponentType.Battery)
            ? NotPossible("The battery lies on top of it. Take the battery out first.") : null;

    private RepairResult? FindProblemBelow(ComponentType type) =>
        Device.Model.IsWatch && type == ComponentType.Battery && !Assembly.IsInstalled(ComponentType.Screen)
            ? NotPossible("The screen goes below the battery. Put the screen in first.") : null;

    private RepairResult? FindPastePlaceProblem() =>
        !Device.Model.HasPaste ? NotPossible("There's no paste in this one.")
        : Assembly.IsInstalled(ComponentType.Fan) ? NotPossible("The paste is below the fan. Take the fan out first.")
        : !Assembly.IsInstalled(ComponentType.Motherboard) ? NotPossible("The motherboard goes in first.")
        : null;

    /// <summary>The fan can only be put on a board that is there, with new paste on its chip.</summary>
    private RepairResult? FindPasteProblem(ComponentType type) =>
        !Device.Model.HasPaste || type != ComponentType.Fan ? null
        : FindPastePlaceProblem() ?? Assembly.Paste switch
        {
            PasteState.Old => NotPossible("The old paste is still there. Wipe it off with the brush ({tool_6})."),
            PasteState.Wiped => NotPossible("It needs new paste on the chip first ({tool_5})."),
            _ => null
        };

    private RepairResult? FindHole()
    {
        foreach (var type in Device.Model.Components)
        {
            if (!Assembly.IsInstalled(type))
                return NotPossible($"There's still a hole where the {type.Name()} should be.");
        }

        return null;
    }

    private void Install(ComponentType type)
    {
        Assembly.Install(type);
        Assembly.Connect(type);
        if (Device.Model.HasPaste && type == ComponentType.Fan)
            Device.GetComponent(type).Need = null;
    }

    private bool CanReach(out RepairResult problem)
    {
        problem = Assembly.IsClosed || Assembly.IsCoverOn ? NotPossible("Open it first.")
            : NotPossible("The shield is in the way. Take out the screws.");
        return Assembly is { IsOpen: true, IsCoverOn: false, IsShieldOn: false };
    }

    private static RepairResult Done(string message) => new(RepairOutcome.Done, message);

    private static RepairResult NotPossible(string message) => new(RepairOutcome.NotPossible, message);
}
