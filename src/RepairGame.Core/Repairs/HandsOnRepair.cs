using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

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
    public int GetStock(ComponentType type) => workshop.Inventory.GetCount(PartKey.For(Device.Model, type));

    /// <summary>The part that is folded or put back last, on top of all the others.</summary>
    public static ComponentType CoverOf(DeviceModel model) => model switch
    {
        { Category: DeviceCategory.Laptop } => ComponentType.Keyboard,
        { HasPaste: true } => ComponentType.DiscDrive, // it hangs below the lid
        _ => ComponentType.Screen
    };

    /// <summary>What gets full of lint or dust, and can be brushed clean from the outside.</summary>
    public static ComponentType DustyPartOf(DeviceModel model) =>
        model.IsHandheld ? ComponentType.CartridgeSlot : model.IsScrewed ? ComponentType.Fan : ComponentType.ChargingPort;

    /// <summary>Lifts the cover of a laptop or a console, when all the screws are out.</summary>
    public RepairResult RemoveCover()
    {
        if (!Device.Model.IsScrewed || Assembly.IsOpen)
            return NotPossible("There are no screws to take out.");

        Assembly.Open();
        return Done("The last screw is out, and the cover comes off.");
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
        return Done("Pop! The screen comes loose.");
    }

    public RepairResult RemoveShield()
    {
        if (Assembly.IsClosed || !Assembly.IsShieldOn)
            return NotPossible("There are no screws to take out.");

        Assembly.RemoveShield();
        return Done("Four screws, and the shield is off.");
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
            return Done($"The {type.Name()} shows {reading}. Is that normal? See the journal (J).");

        return Done(part.Test()
            ? $"{reading}. The {type.Name()} is fine."
            : part.IsCorroded ? $"{reading}. A bit low. The {type.Name()} has green crust from water. Brush it off!"
            : $"{reading}. That's too low. The {type.Name()} is broken!");
    }

    public RepairResult TakeOut(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;
        if (!Assembly.IsInstalled(type))
            return NotPossible($"The {type.Name()} is already out.");

        if (Device.Model.HasPaste && type == ComponentType.Motherboard && Assembly.IsInstalled(ComponentType.Fan))
            return NotPossible("The fan sits on top of it. Take the fan out first.");

        var power = Device.Model.PowerPart;
        var sparks = type != power && type != ComponentType.Motherboard
            && Assembly.IsConnected(power)
            && random.NextDouble() < ShortCircuitChance;

        Assembly.Disconnect(type);
        Assembly.Remove(type);
        if (Device.Model.HasPaste && type == ComponentType.Fan)
            Assembly.Paste = PasteState.Old;

        if (sparks)
        {
            job.Break(ComponentType.Motherboard);
            return new RepairResult(RepairOutcome.Damaged, $"Sparks! The {power.Name()} was still in, and the motherboard is fried.");
        }

        return Done(type != power && Assembly.IsConnected(power)
            ? $"The {type.Name()} is out. Phew. The {power.Name()} first next time!"
            : Device.Model.HasPaste && type == ComponentType.Fan ? "The fan is out. Old paste never sticks twice: wipe it off (6)."
            : $"The {type.Name()} is out.");
    }

    /// <summary>Puts the same part back.</summary>
    public RepairResult PutBack(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;
        if (FindPasteProblem(type) is { } paste)
            return paste;

        Install(type);
        return Done(Device.GetComponent(type).IsMended ? $"The mended {type.Name()} is back in."
            : Device.GetComponent(type).IsReplaced ? $"The new {type.Name()} is back in." : $"The old {type.Name()} is back in.");
    }

    /// <summary>
    /// Takes a new part from the drawer and puts it in. Nothing stops the player from swapping a part that works,
    /// so a wrong guess costs a part.
    /// </summary>
    public RepairResult Fit(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;
        if (Assembly.IsInstalled(type))
            return NotPossible($"Take the old {type.Name()} out first.");
        if (Device.GetComponent(type).IsReplaced)
            return NotPossible($"You already have a new {type.Name()} on the mat.");
        if (GetStock(type) == 0)
            return NotPossible($"There's no {type.Name()} for this one in the drawer.");

        if (Device.GetComponent(type).Need == FaultType.StuckDisc)
            return NotPossible("Somebody's disc is still in there. Close it, and fish the disc out (2).");
        if (FindPasteProblem(type) is { } paste)
            return paste;

        var oldPart = workshop.ReplaceComponent(job, type);
        Install(type);
        if (Device.Model.HasPaste && type == ComponentType.Motherboard)
            Assembly.Paste = PasteState.Wiped; // nobody has put any on a new board yet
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
            return NotPossible("No glue here. It only has screws.");
        if (Assembly.IsClosed)
            return NotPossible("It's already closed.");
        if (FindHole() is { } hole)
            return hole;
        if (!Assembly.IsShieldOn)
            return NotPossible("The shield goes on first. Screw it back (3).");

        Assembly.Glue();
        return Done("A thin line of glue, all the way around.");
    }

    /// <summary>Lays the cover of a laptop in its place. The screws are what closes it.</summary>
    public RepairResult PutCoverOn()
    {
        if (!Device.Model.IsScrewed || Assembly.IsClosed)
            return NotPossible("There's no cover to put back.");
        if (FindHole() is { } hole)
            return hole;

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
            return NotPossible("The shield goes on first. Screw it back (3).");
        if (!Device.Model.IsScrewed && !Assembly.IsGlued)
            return NotPossible("It won't stick. The edge needs new glue (5).");

        // Saves from older versions can have parts that are in place but not plugged in.
        foreach (var type in Device.Model.Components)
            Assembly.Connect(type);
        Assembly.Close();

        if (Device.Components.Any(c => c.Need == FaultType.OffCentre) && Device.Components.All(c => !c.IsFaulty && !c.IsDirty))
            return Done("It starts! But the stick pulls to one side. Drag it, and find the middle.");

        return Done(Device.IsWorking
            ? Device.Model.HasPaste ? "The TV wakes up. It works!" : "The logo lights up. It works!"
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
            return NotPossible("It's already clean. Now a drop of new paste (5).");

        Assembly.Paste = PasteState.Wiped;
        return Done(Device.GetComponent(ComponentType.Fan).Need == FaultType.DryPaste
            ? "Dry as an old biscuit! No wonder it got hot. Now new paste (5)."
            : "The chip shines like a mirror. Now new paste (5).");
    }

    /// <param name="amount">From 0 to 1. A pea is right, a pancake is not.</param>
    public RepairResult SpreadPaste(double amount)
    {
        if (!CanReach(out var problem))
            return problem;
        if (FindPastePlaceProblem() is { } wrong)
            return wrong;
        if (Assembly.Paste == PasteState.Old)
            return NotPossible("Wipe off the old paste first, with the brush (6).");
        if (Assembly.Paste == PasteState.Fresh)
            return NotPossible("There's already a good drop on it. Put the fan back.");

        if (amount < LeastPaste)
            return NotPossible("Too little. It has to be a drop the size of a pea.");
        if (amount > MostPaste)
        {
            Assembly.Paste = PasteState.Old;
            return NotPossible("Oops, a pancake. Wipe it off (6) and try again.");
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
            PasteState.Old => NotPossible("The old paste is still there. Wipe it off with the brush (6)."),
            PasteState.Wiped => NotPossible("It needs new paste on the chip first (5)."),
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
