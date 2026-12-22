using System;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

public partial class OrderPanel : PanelContainer
{
    public event Action<string>? OrderPlaced;

    private Workshop? _workshop;
    private WorkDay? _day;
    private DeviceModel _selectedModel = DeviceCatalog.All[0];

    private Label _cashLabel = null!;
    private HBoxContainer _modelTabs = null!;
    private VBoxContainer _rows = null!;

    public override void _Ready()
    {
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 16);
        AddChild(margin);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 12);
        margin.AddChild(root);

        var title = new Label { Text = "PARTS & ORDERS" };
        title.AddThemeFontSizeOverride("font_size", UiFactory.ToPixelFontSize(14));
        root.AddChild(title);

        root.AddChild(new Label
        {
            Text = $"Orders arrive tomorrow morning. {Workshop.BulkThreshold}+ of the same part gives a bulk discount."
        });

        _cashLabel = new Label();
        root.AddChild(_cashLabel);

        _modelTabs = new HBoxContainer();
        _modelTabs.AddThemeConstantOverride("separation", 6);
        root.AddChild(_modelTabs);

        _rows = new VBoxContainer();
        _rows.AddThemeConstantOverride("separation", 6);
        root.AddChild(_rows);

        var closeButton = new Button { Text = "Close" };
        closeButton.Pressed += () => Visible = false;
        root.AddChild(closeButton);

        Visible = false;
    }

    public void Open(Workshop workshop, WorkDay day)
    {
        _workshop = workshop;
        _day = day;
        _selectedModel = day.QuickFixJob?.Device.Model
        ?? day.NextCustomer?.Job.Device.Model
        ?? _selectedModel;
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        if (_workshop is null)
            return;

        _cashLabel.Text = $"Cash: {_workshop.Wallet.Balance} kr";

        foreach (var child in _modelTabs.GetChildren())
            child.QueueFree();

        foreach (var model in DeviceCatalog.All)
        {
            var tab = new Button
            {
                Text = model.Name,
                ToggleMode = true,
                ButtonPressed = model == _selectedModel
            };
            tab.Pressed += () => SelectModel(model);
            _modelTabs.AddChild(tab);
        }

        foreach (var child in _rows.GetChildren())
            child.QueueFree();

        foreach (var type in _selectedModel.Components)
            _rows.AddChild(CreateRow(PartKey.For(_selectedModel, type)));
    }

    private void SelectModel(DeviceModel model)
    {
        _selectedModel = model;
        Refresh();
    }

    private HBoxContainer CreateRow(PartKey part)
    {
        var workshop = _workshop!;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);

        var pending = workshop.PendingOrders
            .Where(o => o.Part == part)
            .Sum(o => o.Quantity);

        row.AddChild(new Label { Text = part.Component.ToString(), CustomMinimumSize = new Vector2(150, 0) });
        row.AddChild(new Label { Text = $"In stock: {workshop.Inventory.GetCount(part)}", CustomMinimumSize = new Vector2(120, 0) });
        row.AddChild(new Label { Text = $"Ordered: {pending}", CustomMinimumSize = new Vector2(120, 0) });

        foreach (var quantity in new[] { 1, Workshop.BulkThreshold })
        {
            var button = new Button
            {
                Text = $"+{quantity} ({workshop.GetOrderCost(part, quantity)} kr)",
                Disabled = !workshop.CanOrder(part, quantity)
            };
            button.Pressed += () => OnOrderPressed(part, quantity);
            row.AddChild(button);
        }

        return row;
    }

    private void OnOrderPressed(PartKey part, int quantity)
    {
        var order = _day!.OrderParts(part, quantity);
        OrderPlaced?.Invoke($"Ordered {quantity}× {part.DisplayName} for {order.Cost} kr. Arrives tomorrow.");
        Refresh();
    }
}