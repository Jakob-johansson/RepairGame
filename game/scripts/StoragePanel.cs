using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

/// <summary>What came this morning: one row for each model, so a big order still fits on the paper.</summary>
public partial class StoragePanel : PanelContainer
{
    private const float ListHeight = 400;

    public event Action<string>? Unpacked;

    private Workshop? _workshop;
    private VBoxContainer _boxList = null!;
    private Button _unpackAllButton = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(620, 0);
        Skins.MakePaper(this);
        var content = UiFactory.CreatePanelContent(this, "Delivery note");

        _boxList = new VBoxContainer();
        _boxList.AddThemeConstantOverride("separation", 10);
        content.AddChild(new SnugScroll(_boxList, ListHeight));

        // Outside the list, so it can always be reached.
        _unpackAllButton = new Button { Text = "Unpack all" };
        _unpackAllButton.Pressed += OnUnpackAllPressed;
        content.AddChild(_unpackAllButton);

        Visible = false;
    }

    public void Open(Workshop workshop)
    {
        _workshop = workshop;
        Refresh();
    }

    private void Refresh()
    {
        var workshop = _workshop!;
        UiFactory.Clear(_boxList);
        _unpackAllButton.Visible = workshop.Storage.Count > 0;

        if (workshop.Storage.Count == 0)
            _boxList.AddChild(Skins.CreateText("No boxes. Deliveries arrive here in the morning.", Skins.PaperInk, wraps: true));

        foreach (var boxes in workshop.Storage.GroupBy(b => b.Part.Model))
            _boxList.AddChild(CreateRow(boxes.Key, boxes.ToList()));

        UiFactory.ShowSnug(this);
    }

    private HBoxContainer CreateRow(DeviceModel model, IReadOnlyList<PartOrder> boxes)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);

        var picture = new Control { CustomMinimumSize = new Vector2(52, 60), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var canvas = new PixelCanvas();
        picture.AddChild(canvas);
        DeviceIcons.AddTo(canvas, model, new Rect2(4, 2, 44, 56));
        row.AddChild(picture);

        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        words.AddThemeConstantOverride("separation", 0);
        words.AddChild(Skins.CreateText(model.Name, Skins.PaperInk));
        words.AddChild(Skins.CreateText(Describe(boxes), new Color("#8a7458"), wraps: true));
        row.AddChild(words);

        var unpack = new Button { Text = "Unpack", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        unpack.Pressed += () => Unpack(model, boxes);
        row.AddChild(unpack);

        // So the button isn't below the scroll bar.
        row.AddChild(new Control { CustomMinimumSize = new Vector2(2, 0) });
        return row;
    }

    private static string Describe(IEnumerable<PartOrder> boxes) =>
        string.Join(", ", boxes.GroupBy(b => b.Part.Component).Select(g => $"{g.Sum(b => b.Quantity)} x {g.Key.Name()}"));

    private void Unpack(DeviceModel model, IReadOnlyList<PartOrder> boxes)
    {
        foreach (var box in boxes)
            _workshop!.UnpackBox(box);
        Unpacked?.Invoke($"Unpacked {boxes.Sum(b => b.Quantity)} parts for the {model.Name}.");
        Refresh();
    }

    private void OnUnpackAllPressed()
    {
        var count = _workshop!.Storage.Sum(b => b.Quantity);
        _workshop.UnpackAll();
        Unpacked?.Invoke($"Unpacked {count} parts onto the shelf.");
        Refresh();
    }
}
