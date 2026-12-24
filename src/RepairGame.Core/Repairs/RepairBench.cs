using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Repairs;

public class RepairBench
{
    public const double ShortCircuitChance = 0.3;
    public const double CrackChance = 0.5;

    private readonly Workshop _workshop;
    private readonly Random _random;

    public RepairJob Job { get; }

    private Device Device => Job.Device;
    private DeviceAssembly Assembly => Device.Assembly;

    public RepairBench(RepairJob job, Workshop workshop, Random random)
    {
        Job = job;
        _workshop = workshop;
        _random = random;
    }

    /// <summary>New parts on the shelf, without the ones on the tray.</summary>
    public int GetStock(ComponentType type) =>
        _workshop.Inventory.GetCount(PartKey.For(Device.Model, type));

    /// <summary>True when there is a new part for this device on the tray.</summary>
    public bool HasFetched(ComponentType type) => _workshop.Tray.Contains(PartKey.For(Device.Model, type));

    internal void Fetch(ComponentType type) => _workshop.Fetch(PartKey.For(Device.Model, type));

    public RepairResult Use(Tool tool, ComponentType? target = null)
    {
        if (tool == Tool.Brush)
            return target is { } dirtyPart ? Clean(dirtyPart) : WrongTool();

        return target is { } component
            ? UseOnComponent(tool, component)
            : Device.Model.IsScrewed ? UseOnScrewedCase(tool) : UseOnCase(tool);
    }

    private RepairResult Clean(ComponentType component)
    {
        var part = Device.GetComponent(component);

        if (part.IsCorroded && Assembly is { IsOpen: true, IsShieldOn: false })
        {
            part.CleanContacts();
            _workshop.RecordCleaned(component);
            return Done($"The green crust comes off. Now the contacts on the {component} shine.");
        }

        if (!part.IsDirty)
            return NotPossible($"There is nothing to clean in the {component}.");

        part.Clean();
        return Done(component == ComponentType.Fan
            ? "A cloud of dust flies out of the fan. Much quieter."
            : $"You brush the lint out of the {component}. Much better.");
    }

    // --- The case ---

    private RepairResult UseOnCase(Tool tool) => tool switch
    {
        Tool.HeatGun => Heat(),
        Tool.PryTool => Pry(),
        Tool.Screwdriver => Assembly.IsOpen ? ToggleShield() : PryWithScrewdriver(),
        Tool.Adhesive => Seal(),
        _ => WrongTool()
    };

    // Laptops: no glue and no shield, only a cover with screws.
    private RepairResult UseOnScrewedCase(Tool tool) => tool switch
    {
        Tool.Screwdriver => Assembly.IsOpen ? ScrewCoverOn() : ScrewCoverOff(),
        Tool.HeatGun or Tool.PryTool or Tool.Adhesive =>
            NotPossible("There's no glue here. Laptops are held together by screws."),
        _ => WrongTool()
    };

    private RepairResult ScrewCoverOff()
    {
        Assembly.Open();
        return Done("Eleven screws later, the laptop is open.");
    }

    private RepairResult ScrewCoverOn()
    {
        if (!Assembly.IsFullyAssembled)
            return NotPossible("Everything must be installed and connected first.");

        Assembly.Close();
        return Done("All eleven screws are back. None left over!");
    }

    private RepairResult Heat()
    {
        if (Assembly.IsOpen)
            return NotPossible("It's already open.");

        Assembly.Heat();
        return Done("The adhesive softens.");
    }

    private RepairResult Pry()
    {
        if (Assembly.IsOpen)
            return NotPossible("It's already open.");

        if (!Assembly.IsHeated)
            return NotPossible("The adhesive is too cold. Heat the edges first.");

        Assembly.Open();
        return Done("You pry the screen up. The device is open.");
    }

    private RepairResult PryWithScrewdriver()
    {
        if (Device.Model.Components.Contains(ComponentType.Screen) && _random.NextDouble() < CrackChance)
        {
            Job.Break(ComponentType.Screen);
            return Damaged("Crack! Prying with a metal screwdriver cracked the screen.");
        }

        return new RepairResult(RepairOutcome.WrongTool, "A screwdriver is the wrong tool for prying. That was risky.");
    }

    private RepairResult ToggleShield()
    {
        if (Assembly.IsShieldOn)
        {
            Assembly.RemoveShield();
            return Done("Shield unscrewed.");
        }

        Assembly.AttachShield();
        return Done("Shield screwed back on.");
    }

    private RepairResult Seal()
    {
        if (Assembly.IsClosed)
            return NotPossible("It's already closed.");

        if (!Assembly.IsShieldOn)
            return NotPossible("Screw the shield back on first.");

        if (!Assembly.IsFullyAssembled)
            return NotPossible("Everything must be installed and connected first.");

        Assembly.Close();
        return Done("Sealed and closed.");
    }

    // --- Components ---

    private RepairResult UseOnComponent(Tool tool, ComponentType component)
    {
        _ = Device.GetComponent(component);

        if (Assembly.IsClosed)
            return NotPossible("Open the device first.");

        if (Assembly.IsShieldOn)
            return NotPossible("Unscrew the shield first.");

        return tool switch
        {
            Tool.Spudger => Assembly.IsConnected(component) ? Disconnect(component) : Connect(component),
            Tool.Tweezers => Assembly.IsInstalled(component) ? Remove(component) : Install(component),
            Tool.Multimeter => Test(component),
            _ => WrongTool()
        };
    }

    private RepairResult Disconnect(ComponentType component)
    {
        Assembly.Disconnect(component);

        var batteryStillConnected = component != ComponentType.Battery
            && Device.Model.Components.Contains(ComponentType.Battery)
            && Assembly.IsConnected(ComponentType.Battery);

        if (!batteryStillConnected)
            return Done($"Disconnected the {component}.");

        var canFryMotherboard = component != ComponentType.Motherboard
            && Device.Model.Components.Contains(ComponentType.Motherboard);

        if (canFryMotherboard && _random.NextDouble() < ShortCircuitChance)
        {
            Job.Break(ComponentType.Motherboard);
            return Damaged("Sparks! The battery was still connected and the motherboard is fried.");
        }

        return Done($"Disconnected the {component}. Careful, the battery is still connected!");
    }

    private RepairResult Connect(ComponentType component)
    {
        if (!Assembly.IsInstalled(component))
            return NotPossible($"There is no {component} to connect.");

        Assembly.Connect(component);
        return Done($"Connected the {component}.");
    }

    private RepairResult Remove(ComponentType component)
    {
        if (Assembly.IsConnected(component))
            return NotPossible($"Disconnect the {component} first.");

        Assembly.Remove(component);
        return Done($"Removed the {component}.");
    }

    private RepairResult Install(ComponentType component)
    {
        var part = Device.GetComponent(component);

        // Parts that are fine go back in, so a new one is never wasted on them.
        var isFine = part.IsReplaced || part is { IsTested: true, IsFaulty: false };

        if (!isFine && _workshop.CanReplace(Job, component))
        {
            _workshop.ReplaceComponent(Job, component);
            Assembly.Install(component);
            return Done($"Installed a new {component}.");
        }

        if (part is { IsTested: true, IsBroken: true } && GetStock(component) > 0)
            return NotPossible($"The old {component} is broken. Fetch a new one from the shelf (A).");

        Assembly.Install(component);
        return Done(part.IsReplaced ? $"You put the new {component} back in."
            : isFine ? $"You put the {component} back. It still works."
            : $"You put the OLD {component} back.");
    }

    private RepairResult Test(ComponentType component)
    {
        var works = Device.TestComponent(component);
        return Done(works ? $"The {component} works."
            : Device.GetComponent(component).IsCorroded ? $"The {component} has green crust from water. Brush it off!"
            : $"The {component} is broken!");
    }

    // --- Results ---

    private static RepairResult Done(string message) => new(RepairOutcome.Done, message);

    private static RepairResult NotPossible(string message) => new(RepairOutcome.NotPossible, message);

    private static RepairResult Damaged(string message) => new(RepairOutcome.Damaged, message);

    private static RepairResult WrongTool() => new(RepairOutcome.WrongTool, "That doesn't do anything.");
}
