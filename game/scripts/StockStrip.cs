using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Stock;

/// <summary>The parts on the shelf for one model, small enough to fit where a customer says what's wrong.</summary>
public partial class StockStrip : GridContainer
{
    private string _shown = "";

    public StockStrip()
    {
        AddThemeConstantOverride("h_separation", 6);
        AddThemeConstantOverride("v_separation", 6);
        Visible = false;
    }

    /// <summary>Can be called every frame. The strip is only built again when a number has changed.</summary>
    /// <param name="model">Null hides the strip.</param>
    public void Show(DeviceModel? model, int columns = 2)
    {
        Columns = columns;
        Visible = model is not null;
        if (model is null)
            return;

        var workshop = GameSession.Instance.Workshop;
        var parts = model.Components.Select(type => PartKey.For(model, type))
            .Select(part => (Part: part, Count: workshop.Inventory.GetCount(part), Coming: workshop.GetOrdered(part) + workshop.GetInBoxes(part)))
            .ToList();

        var key = $"{model.Id} {string.Join(" ", parts.Select(p => $"{p.Count}+{p.Coming}"))}";
        if (key == _shown)
            return;

        _shown = key;
        UiFactory.Clear(this);
        foreach (var (part, count, coming) in parts)
            AddPart(part, count, coming);
    }

    private void AddPart(PartKey part, int count, int coming)
    {
        var cell = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = $"{part.DisplayName}: {count} on the shelf" + (coming > 0 ? $", {coming} ordered or in a box" : "")
        };
        var back = Skins.CreateInset(0);
        back.ContentMarginLeft = back.ContentMarginRight = 8;
        back.ContentMarginTop = back.ContentMarginBottom = 2;
        cell.AddThemeStyleboxOverride("panel", back);
        AddChild(cell);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 5);
        cell.AddChild(row);

        row.AddChild(UiIcons.Create(UiIcons.For(part.Component), Skins.Dim));
        row.AddChild(UiFactory.CreateLabel($"{UiFactory.ShortName(part.Component)}:"));

        // Red when there is nothing to repair it with, not even tomorrow.
        row.AddChild(Skins.CreateText($"{count}" + (coming > 0 ? $"+{coming}" : ""),
            new Color(count > 0 ? "#8fd88a" : coming > 0 ? "#ffd890" : "#ff8a78")));
    }
}
