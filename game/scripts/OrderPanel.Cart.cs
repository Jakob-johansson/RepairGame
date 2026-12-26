using System;
using System.Linq;
using Godot;
using RepairGame.Core.Accessories;
using RepairGame.Core.Devices;
using RepairGame.Core.Shop;

/// <summary>What arrives tomorrow, and can still be sent back.</summary>
public partial class OrderPanel
{
    private void ShowCart()
    {
        var workshop = _workshop!;
        var total = workshop.PendingOrders.Sum(o => o.Cost)
            + workshop.Accessories.Ordered.Sum(o => o.Value > 0 ? workshop.GetAccessoryCost(o.Key, o.Value) : 0)
            + Workshop.GetChipCost(workshop.Chips.OrderedCount);
        _content.AddChild(Skins.CreateText(total > 0
            ? $"Total: {total} kr, already paid. It arrives tomorrow morning.\nFewer than {Workshop.BulkThreshold} of the same part cost the normal price again."
            : "Nothing is on its way.", total > 0 ? Skins.Ink : Skins.FadedInk, wraps: true));

        foreach (var part in workshop.PendingOrders.Select(o => o.Part).Distinct().ToList())
        {
            var cost = workshop.GetOrderedCost(part);
            AddCartRow(BenchView.CreatePartIcon(part.Model, part.Component, new Rect2(0, 0, 48, 48)),
                part.DisplayName, workshop.GetOrdered(part), cost, quantity => _day!.CancelOrderedParts(part, quantity));
        }

        foreach (var accessory in AccessoryCatalog.All.Where(a => workshop.Accessories.GetOrdered(a.Type) > 0))
        {
            var count = workshop.Accessories.GetOrdered(accessory.Type);
            var cost = workshop.GetAccessoryCost(accessory.Type, count);
            var picture = new Control();
            var canvas = new PixelCanvas { Scale = Vector2.One * 0.75f };
            picture.AddChild(canvas);
            AccessoryArt.Draw(canvas, accessory.Type);
            AddCartRow(picture, accessory.Name, count, cost, quantity => _day!.CancelOrderedAccessories(accessory.Type, quantity));
        }

        foreach (var chip in Enum.GetValues<BoardChip>().Where(c => workshop.Chips.GetOrdered(c) > 0))
        {
            var count = workshop.Chips.GetOrdered(chip);
            AddCartRow(CreateChipPicture(chip, 48), $"{chip} chip", count, Workshop.GetChipCost(count), quantity => _day!.CancelOrderedChips(chip, quantity));
        }

        var back = CreateButton("Keep shopping", () => GoTo(Page.Parts));
        back.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _content.AddChild(back);
    }

    private void AddCartRow(Control picture, string name, int count, int cost, Func<int, int> cancel)
    {
        var card = new PanelContainer();
        _content.AddChild(card);
        var row = UiFactory.CreateRow(12);
        card.AddChild(row);

        picture.CustomMinimumSize = new Vector2(48, 48);
        row.AddChild(picture);
        var words = Skins.CreateText($"{count} x {name}", Skins.Ink);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(words);
        row.AddChild(Skins.CreateText($"{cost} kr", Skins.FadedInk));

        if (count > 1)
            AddRemoveButton("Remove 1", 1);
        AddRemoveButton(count > 1 ? "Remove all" : "Remove", count);

        void AddRemoveButton(string text, int quantity)
        {
            var button = CreateButton(text, () =>
            {
                var refund = cancel(quantity);
                OrderPlaced?.Invoke($"Took {quantity} x {name} out of your order. {refund} kr back.");
                Refresh();
            });
            button.CustomMinimumSize = new Vector2(130, 0);
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(button);
        }
    }
}
