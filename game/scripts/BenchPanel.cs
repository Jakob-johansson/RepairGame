using System;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;

public partial class BenchPanel : PanelContainer
{
    public event Action<bool, int>? JobFinished;

    private WorkDay _day = null!;
    private Label _customerLabel = null!;
    private Label _priceLabel = null!;
    private Label _messageLabel = null!;
    private VBoxContainer _componentList = null!;
    private Button _handOverButton = null!;

    public override void _Ready()
    {
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 16);
        AddChild(margin);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 12);
        margin.AddChild(root);

        var title = new Label { Text = "REPAIR BENCH" };
        title.AddThemeFontSizeOverride("font_size", 14);
        root.AddChild(title);

        _customerLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(480, 0)
        };
        _customerLabel.AddThemeFontSizeOverride("font_size", 18);
        root.AddChild(_customerLabel);

        _priceLabel = new Label();
        root.AddChild(_priceLabel);

        _componentList = new VBoxContainer();
        _componentList.AddThemeConstantOverride("separation", 6);
        root.AddChild(_componentList);

        _messageLabel = new Label();
        root.AddChild(_messageLabel);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        root.AddChild(actions);

        _handOverButton = new Button { Text = "Hand back to customer" };
        _handOverButton.Pressed += OnHandOverPressed;
        actions.AddChild(_handOverButton);

        var turnAwayButton = new Button { Text = "Turn away" };
        turnAwayButton.Pressed += OnTurnAwayPressed;
        actions.AddChild(turnAwayButton);

        Visible = false;
    }

    public void Open(WorkDay day)
    {
        _day = day;
        _messageLabel.Text = "Find the fault and replace the broken part.";
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        var job = _day.CurrentJob;
        if (job is null)
            return;

        _customerLabel.Text = $"{job.CustomerName} ({job.Device.Model.Name}): \"{job.Complaint}\"";
        _priceLabel.Text = $"Customer pays: {job.Price} kr";

        foreach (var child in _componentList.GetChildren())
            child.QueueFree();

        foreach (var component in job.Device.Components)
            _componentList.AddChild(CreateComponentRow(component));

        _handOverButton.Disabled = !job.Device.IsWorking;
    }

    private HBoxContainer CreateComponentRow(Component component)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);

        row.AddChild(new Label
        {
            Text = component.Type.ToString(),
            CustomMinimumSize = new Vector2(130, 0)
        });

        row.AddChild(new Label
        {
            Text = GetStatusText(component),
            CustomMinimumSize = new Vector2(70, 0)
        });

        var testButton = new Button { Text = "Test" };
        testButton.Pressed += () => OnTestPressed(component.Type);
        row.AddChild(testButton);

        var replaceButton = new Button
        {
            Text = $"Replace ({_day.GetStock(component.Type)} in stock)",
            Disabled = !_day.CanReplace(component.Type)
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
        var works = _day.TestComponent(type);
        _messageLabel.Text = works ? $"{type} seems fine." : $"{type} is broken!";
        Refresh();
    }

    private void OnReplacePressed(ComponentType type)
    {
        _day.ReplaceComponent(type);
        _messageLabel.Text = _day.CurrentJob!.Device.IsWorking
            ? "The phone works again!"
            : $"Replaced {type}, but the phone still doesn't work.";
        Refresh();
    }

    private void OnHandOverPressed()
    {
        var payment = _day.CurrentJob!.Price;
        _day.CompleteCurrentJob();
        Finish(completed: true, payment);
    }

    private void OnTurnAwayPressed()
    {
        _day.TurnAwayCurrentJob();
        Finish(completed: false, payment: 0);
    }

    private void Finish(bool completed, int payment)
    {
        Visible = false;
        JobFinished?.Invoke(completed, payment);
    }
}