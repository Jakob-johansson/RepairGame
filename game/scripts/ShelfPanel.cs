using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

public partial class ShelfPanel : PanelContainer
{
    private Label _stockLabel = null!;

    public override void _Ready()
    {
        var content = UiFactory.CreatePanelContent(this, "PARTS SHELF");

        _stockLabel = UiFactory.CreateLabel();
        content.AddChild(_stockLabel);

        Visible = false;
    }

    public void Open(Workshop workshop)
    {
        var lines = DeviceCatalog.All.Select(model =>
        {
            var parts = model.Components.Select(type =>
                $"{type} {workshop.Inventory.GetCount(PartKey.For(model, type))}");

            return $"{model.Name}\n  {string.Join("  |  ", parts)}";
        });

        _stockLabel.Text = string.Join("\n\n", lines);
        Visible = true;
    }
}