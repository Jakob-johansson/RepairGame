using System;
using Godot;
using RepairGame.Core.Days;

public partial class CounterPanel : PanelContainer
{
    public event Action? JobTaken;
    public event Action<bool, int>? JobFinished;

    private WorkDay? _day;
    private Label _infoLabel = null!;
    private Button _takeButton = null!;
    private Button _handBackButton = null!;
    private Button _turnAwayButton = null!;

    public override void _Ready()
    {
        var content = UiFactory.CreatePanelContent(this, "COUNTER");

        _infoLabel = UiFactory.CreateLabel();
        _infoLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _infoLabel.CustomMinimumSize = new Vector2(380, 0);
        content.AddChild(_infoLabel);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        content.AddChild(actions);

        _takeButton = new Button { Text = "Take job" };
        _takeButton.Pressed += OnTakePressed;
        actions.AddChild(_takeButton);

        _handBackButton = new Button();
        _handBackButton.Pressed += OnHandBackPressed;
        actions.AddChild(_handBackButton);

        _turnAwayButton = new Button { Text = "Turn away" };
        _turnAwayButton.Pressed += OnTurnAwayPressed;
        actions.AddChild(_turnAwayButton);

        Visible = false;
    }

    public override void _Process(double delta)
    {
        if (Visible && _day is not null)
            Refresh();
    }

    public void Open(WorkDay day)
    {
        _day = day;
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        var day = _day!;
        var job = day.CurrentJob;

        _takeButton.Visible = job is null;
        _handBackButton.Visible = job is not null;
        _turnAwayButton.Visible = job is not null;

        if (job is null)
        {
            _takeButton.Disabled = !day.CanTakeNextCustomer;

            if (!day.CanTakeNextCustomer)
            {
                _infoLabel.Text = "No one is waiting.";
                return;
            }

            var next = day.Queue[0].Job;
            _infoLabel.Text =
                $"Next in line: {next.CustomerName} with a {next.Device.Model.Name}\n" +
                $"\"{next.Complaint}\"\n" +
                $"Pays {next.Price} kr when repaired.";
            return;
        }

        var device = $"{job.CustomerName}'s {job.Device.Model.Name}";
        _infoLabel.Text = job.Device.IsWorking
            ? $"{device} is repaired and ready to hand back."
            : $"{device} is not repaired yet. Fix it at the bench.";

        _handBackButton.Text = $"Hand back (+{job.Price} kr)";
        _handBackButton.Disabled = !job.Device.IsWorking;
    }

    private void OnTakePressed()
    {
        _day!.TakeNextCustomer();
        Visible = false;
        JobTaken?.Invoke();
    }

    private void OnHandBackPressed()
    {
        var payment = _day!.CurrentJob!.Price;
        _day.CompleteCurrentJob();
        Visible = false;
        JobFinished?.Invoke(true, payment);
    }

    private void OnTurnAwayPressed()
    {
        _day!.TurnAwayCurrentJob();
        Visible = false;
        JobFinished?.Invoke(false, 0);
    }
}