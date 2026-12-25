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
    public static ComponentType CoverOf(DeviceModel model) => model.IsScrewed ? ComponentType.Keyboard : ComponentType.Screen;

    /// <summary>What gets full of lint or dust, and can be brushed clean from the outside.</summary>
    public static ComponentType DustyPartOf(DeviceModel model) => model.IsScrewed ? ComponentType.Fan : ComponentType.ChargingPort;

    /// <summary>Lifts the cover of a laptop, when all the screws are out.</summary>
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
            return Done($"The green crust comes off. Now the contacts on the {type} shine.");
        }

        if (!part.IsDirty)
            return NotPossible("It's already clean in there.");

        part.Clean();
        return Done(type == ComponentType.Fan
            ? "A cloud of dust flies out of the fan. Much quieter."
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
            return Done($"The {type} shows {reading}. Is that normal? See the journal (J).");

        return Done(part.Test()
            ? $"{reading}. The {type} is fine."
            : part.IsCorroded ? $"{reading}. A bit low. The {type} has green crust from water. Brush it off!"
            : $"{reading}. That's too low. The {type} is broken!");
    }

    public RepairResult TakeOut(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;
        if (!Assembly.IsInstalled(type))
            return NotPossible($"The {type} is already out.");

        var sparks = type is not (ComponentType.Battery or ComponentType.Motherboard)
            && Assembly.IsConnected(ComponentType.Battery)
            && random.NextDouble() < ShortCircuitChance;

        Assembly.Disconnect(type);
        Assembly.Remove(type);

        if (sparks)
        {
            job.Break(ComponentType.Motherboard);
            return new RepairResult(RepairOutcome.Damaged, "Sparks! The battery was still in, and the motherboard is fried.");
        }

        return Done(type != ComponentType.Battery && Assembly.IsConnected(ComponentType.Battery)
            ? $"The {type} is out. Phew. Battery out first next time!"
            : $"The {type} is out.");
    }

    /// <summary>Puts the same part back.</summary>
    public RepairResult PutBack(ComponentType type)
    {
        if (!CanReach(out var problem))
            return problem;

        Install(type);
        return Done(Device.GetComponent(type).IsMended ? $"The mended {type} is back in."
            : Device.GetComponent(type).IsReplaced ? $"The new {type} is back in." : $"The old {type} is back in.");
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
            return NotPossible($"Take the old {type} out first.");
        if (Device.GetComponent(type).IsReplaced)
            return NotPossible($"You already have a new {type} on the mat.");
        if (GetStock(type) == 0)
            return NotPossible($"There's no {type} for this one in the drawer.");

        var oldPart = workshop.ReplaceComponent(job, type);
        Install(type);
        return Done($"Click! The new {type} sits." + oldPart switch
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
            return NotPossible("No glue in a laptop. It only has screws.");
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

        return Done(Device.IsWorking
            ? "The logo lights up. It works!"
            : "You press the button. Something is still wrong with it.");
    }

    private RepairResult? FindHole()
    {
        foreach (var type in Device.Model.Components)
        {
            if (!Assembly.IsInstalled(type))
                return NotPossible($"There's still a hole where the {type} should be.");
        }

        return null;
    }

    private void Install(ComponentType type)
    {
        Assembly.Install(type);
        Assembly.Connect(type);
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
