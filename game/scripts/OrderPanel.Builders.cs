using System.Linq;
using Godot;
using RepairGame.Core.Home;
using RepairGame.Core.Shop;

/// <summary>What makes the shop and the flat better.</summary>
public partial class OrderPanel
{
    private void ShowUpgrades()
    {
        if (_workshop!.RentDebt > 0)
        {
            _content.AddChild(Skins.CreateText($"You owe the landlord {_workshop.RentDebt} kr. Nothing can be built until that is paid.", Skins.PaperRed, wraps: true));
            var pay = CreateButton($"Pay the landlord ({_workshop.RentDebt} kr)", () =>
            {
                _workshop.PayRentDebt();
                OrderPlaced?.Invoke("The landlord counts the money twice, and almost smiles.");
                Refresh();
            });
            pay.Disabled = !_workshop.CanPayRentDebt;
            pay.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            _content.AddChild(pay);
        }

        // What can be bought goes first, then what nobody has seen yet, and last what is already there.
        foreach (var upgrade in UpgradeCatalog.All.OrderBy(u => _workshop.Upgrades.Has(u.Type) ? 2 : _workshop.IsUpgradeKnown(u) ? 0 : 1))
        {
            var isKnown = _workshop.IsUpgradeKnown(upgrade);
            var card = new PanelContainer();
            _content.AddChild(card);
            var row = UiFactory.CreateRow(16);
            card.AddChild(row);

            var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            words.AddThemeConstantOverride("separation", 0);
            words.AddChild(Skins.CreateText(isKnown ? upgrade.Name : Unknown, isKnown ? Skins.Ink : Skins.FadedInk));
            if (isKnown)
                words.AddChild(Skins.CreateText(upgrade.Description, Skins.FadedInk, wraps: true));
            row.AddChild(words);

            var button = CreateButton(DescribeUpgradeButton(upgrade), () => BuyUpgrade(upgrade));
            button.Disabled = !_workshop.CanBuy(upgrade.Type);
            button.CustomMinimumSize = new Vector2(270, 0);
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(button);
        }
    }

    private const string Unknown = "????";

    // For what comes within a week the player can see when. The rest is a surprise.
    private const int DaysAhead = 7;

    private string DescribeUpgradeButton(Upgrade upgrade) =>
        _workshop!.Upgrades.Has(upgrade.Type) ? "Yours"
        : !_workshop.IsUpgradeOut(upgrade) ? upgrade.FirstDay <= _day!.DayNumber + DaysAhead ? $"From day {upgrade.FirstDay}" : Unknown
        : upgrade.Requires is { } first && !_workshop.Upgrades.Has(first)
            ? $"First: {(_workshop.IsUpgradeKnown(UpgradeCatalog.Get(first)) ? UpgradeCatalog.Get(first).Name : Unknown)}"
        : _workshop.Reputation.Value < upgrade.RequiredReputation ? $"Needs {upgrade.RequiredReputation} reputation"
        : $"Buy ({upgrade.Cost} kr)";

    private void BuyUpgrade(Upgrade upgrade)
    {
        _workshop!.BuyUpgrade(upgrade.Type);
        OrderPlaced?.Invoke(upgrade.Type is UpgradeType.Renovation or UpgradeType.Expansion or UpgradeType.GrandShop
            ? "The builders start hammering at once. Go out for a minute, and come back to a new shop!"
            : $"{upgrade.Name}: done!");
        Refresh();
    }

    private void ShowFurniture()
    {
        var grid = AddGrid();
        foreach (var furniture in FurnitureCatalog.All)
        {
            var isOwned = _workshop!.Home.Has(furniture.Type);
            var (card, column) = CreateCard();
            var picture = new PanelContainer();
            picture.AddThemeStyleboxOverride("panel", Skins.CreateBox("#cfc4b0", 3, margin: 6));
            picture.AddChild(HomeFurniture.CreateThumbnail(furniture.Type, new Vector2(220, 84)));
            column.AddChild(picture);
            column.AddChild(Skins.CreateText(furniture.Name, Skins.Ink));

            var text = Skins.CreateText(furniture.Description, Skins.FadedInk, wraps: true);
            text.SizeFlagsVertical = SizeFlags.ExpandFill;
            column.AddChild(text);

            AddBuyButton(column, isOwned ? "Yours" : $"Buy ({furniture.Cost} kr)", _workshop.CanBuyFurniture(furniture.Type), () =>
            {
                _workshop.BuyFurniture(furniture.Type);
                FurnitureBought?.Invoke(furniture.Type);
                OrderPlaced?.Invoke($"{furniture.Name}! Two neighbours carry it up the stairs, and stay for coffee.");
                Refresh();
            });
            grid.AddChild(card);
        }
    }
}
