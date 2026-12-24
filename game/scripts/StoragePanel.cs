using System;
using System.Linq;
using Godot;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

public partial class StoragePanel : PanelContainer
{
    public event Action<string>? Unpacked;

    private Workshop? _workshop;
    private VBoxContainer _boxList = null!;
    private Button _unpackAllButton = null!;

    public override void _Ready()
    {
        Skins.MakePaper(this);
        var content = UiFactory.CreatePanelContent(this, "Delivery note");

        _boxList = new VBoxContainer();
        _boxList.AddThemeConstantOverride("separation", 6);
        content.AddChild(_boxList);

        _unpackAllButton = new Button { Text = "Unpack all" };
        _unpackAllButton.Pressed += OnUnpackAllPressed;
        content.AddChild(_unpackAllButton);

        Visible = false;
    }

    public void Open(Workshop workshop)
    {
        _workshop = workshop;
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        var workshop = _workshop!;

        foreach (var child in _boxList.GetChildren())
            child.QueueFree();

        _unpackAllButton.Disabled = workshop.Storage.Count == 0;

        if (workshop.Storage.Count == 0)
        {
            _boxList.AddChild(UiFactory.CreateLabel("No boxes. Deliveries arrive here in the morning."));
            return;
        }

        foreach (var box in workshop.Storage.ToList())
            _boxList.AddChild(CreateBoxRow(box));
    }

    private HBoxContainer CreateBoxRow(PartOrder box)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);

        row.AddChild(new Label
        {
            Text = $"Box: {box.Quantity} x {box.Part.DisplayName}",
            CustomMinimumSize = new Vector2(320, 0)
        });

        var unpackButton = new Button { Text = "Unpack" };
        unpackButton.Pressed += () => OnUnpackPressed(box);
        row.AddChild(unpackButton);

        return row;
    }

    private void OnUnpackPressed(PartOrder box)
    {
        _workshop!.UnpackBox(box);
        Unpacked?.Invoke($"Unpacked {box.Quantity}× {box.Part.DisplayName} onto the shelf.");
        Refresh();
    }

    private void OnUnpackAllPressed()
    {
        var count = _workshop!.Storage.Count;
        _workshop.UnpackAll();
        Unpacked?.Invoke($"Unpacked {count} boxes onto the shelf.");
        Refresh();
    }
}