using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;

public partial class BenchPanel : PanelContainer
{
    private WorkDay? _day;
    private Label _deviceLabel = null!;
    private Label _messageLabel = null!;
    private VBoxContainer _componentList = null!;

    public override void _Ready()
    {
        var content = UiFactory.CreatePanelContent(this, "REPAIR BENCH");

        _deviceLabel = UiFactory.CreateLabel(fontSize: 18);
        _deviceLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _deviceLabel.CustomMinimumSize = new Vector2(480, 0);
        content.AddChild(_deviceLabel);

        _componentList = new VBoxContainer();
        _componentList.AddThemeConstantOverride("separation", 6);
        content.AddChild(_componentList);

        _messageLabel = UiFactory.CreateLabel();
        content.AddChild(_messageLabel);

        Visible = false;
    }

    public void Open(WorkDay day)
    {
        _day = day;
        _messageLabel.Text = day.CurrentJob is null ? "" : "Find the fault and replace the broken part.";
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        foreach (var child in _componentList.GetChildren())
            child.QueueFree();

        var job = _day!.CurrentJob;
        if (job is null)
        {
            _deviceLabel.Text = "The bench is empty. Take a job at the counter first.";
            return;
        }

        _deviceLabel.Text = $"{job.CustomerName}'s {job.Device.Model.Name}: \"{job.Complaint}\"";

        foreach (var component in job.Device.Components)
            _componentList.AddChild(CreateComponentRow(component));
    }

    private HBoxContainer CreateComponentRow(Component component)
    {
        var day = _day!;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);

        row.AddChild(new Label { Text = component.Type.ToString(), CustomMinimumSize = new Vector2(130, 0) });
        row.AddChild(new Label { Text = GetStatusText(component), CustomMinimumSize = new Vector2(70, 0) });

        var testButton = new Button { Text = "Test" };
        testButton.Pressed += () => OnTestPressed(component.Type);
        row.AddChild(testButton);

        var replaceButton = new Button
        {
            Text = $"Replace ({day.GetStock(component.Type)} in stock)",
            Disabled = !day.CanReplace(component.Type)
        };
        replaceButton.Pressed += () => OnReplacePressed(component.Type);
        row.AddChild(replaceButton);

        return row;
    }

    private static string GetStatusText(Component component) =>
        component.IsReplaced ? "New" :
        !component.IsTested ? "?" :
        component.IsBroken ? "Broken" : "OK";

    private void OnTestPressed(ComponentType type)
    {
        var works = _day!.TestComponent(type);
        _messageLabel.Text = works ? $"{type} seems fine." : $"{type} is broken!";
        Refresh();
    }

    private void OnReplacePressed(ComponentType type)
    {
        _day!.ReplaceComponent(type);
        _messageLabel.Text = _day.CurrentJob!.Device.IsWorking
            ? "It works again! Hand it back at the counter."
            : $"Replaced {type}, but it still doesn't work.";
        Refresh();
    }
}