using System.Linq;
using Godot;
using RepairGame.Core.Refurbishing;

/// <summary>Rummage: used devices from people who may or may not tell the truth.</summary>
public partial class OrderPanel
{
    /// <summary>The list only shows the picture and the price. What is really for sale is in the ad itself.</summary>
    private void ShowAds()
    {
        var day = _day!;
        if (_openAd is { } open)
        {
            ShowAd(open);
            return;
        }

        foreach (var arrived in day.ArrivedAds)
        {
            var news = new PanelContainer();
            news.AddThemeStyleboxOverride("panel", Skins.CreateBox(arrived.IsScam ? "#f6dcd2" : "#deeed8", 4, margin: 10));
            news.AddChild(Skins.CreateText(arrived.Arrival + (arrived.IsScam ? $"\nThe ad did say: \"...{arrived.Sign}...\"" : ""), Skins.Ink, wraps: true));
            _content.AddChild(news);
        }

        foreach (var ad in day.Ads)
        {
            var row = AddAdCard(ad, new Vector2(64, 64));
            var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            words.AddThemeConstantOverride("separation", 0);
            words.AddChild(Skins.CreateText(ad.Title, Skins.Ink));
            words.AddChild(Skins.CreateText($"{ad.Price} kr", new Color("#b0522f")));
            row.AddChild(words);

            var read = CreateButton("Read the ad", () =>
            {
                _openAd = ad;
                _scroll.ScrollVertical = 0;
                Refresh();
            });
            read.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(read);
        }

        var onTheWay = _workshop!.BoughtAds.Count;
        _content.AddChild(Skins.CreateText((onTheWay > 0 ? $"On its way to you: {string.Join(", ", _workshop.BoughtAds.Select(a => a.Model.Name))}. " : "")
            + "New ads every morning.", Skins.FadedInk, wraps: true));
    }

    private void ShowAd(UsedAd ad)
    {
        var row = AddAdCard(ad, new Vector2(170, 210));
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 10);
        words.AddChild(Skins.CreateText(ad.Title, Skins.Ink));
        words.AddChild(Skins.CreateText(ad.Text, Skins.Ink, wraps: true));
        words.AddChild(Skins.CreateText($"Seller: {ad.Seller}. {ad.SellerInfo}", Skins.FadedInk, wraps: true));
        words.AddChild(Skins.CreateText($"{ad.Price} kr + {UsedAd.Shipping} kr shipping. No returns.", new Color("#b0522f"), wraps: true));
        row.AddChild(words);

        _content.AddChild(Skins.CreateText($"A {ad.Model.Name} that works sells for {UsedPhonePrices.Working(ad.Model)} kr in your window.", Skins.FadedInk, wraps: true));

        var buttons = UiFactory.CreateRow(12);
        _content.AddChild(buttons);
        buttons.AddChild(CreateButton("Back to the list", () => GoTo(Page.Used)));
        var buy = CreateButton($"Buy it ({ad.Cost} kr)", () =>
        {
            _day!.BuyAd(ad);
            OrderPlaced?.Invoke($"Paid {ad.Cost} kr to {ad.Seller} for the {ad.Model.Name}. It should be here tomorrow.");
            GoTo(Page.Used);
        });
        buy.Disabled = !_day!.CanBuyAd(ad);
        buttons.AddChild(buy);
    }

    private HBoxContainer AddAdCard(UsedAd ad, Vector2 pictureSize)
    {
        var card = new PanelContainer();
        _content.AddChild(card);
        var row = UiFactory.CreateRow(16);
        card.AddChild(row);

        // Every ad has the same nice photo. The words are what matters.
        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin };
        frame.AddThemeStyleboxOverride("panel", Skins.CreateBox("#dcc9b4", 3, margin: 6));
        var zoom = pictureSize.X > 100 ? 2f : 1f;
        var middle = pictureSize / zoom / 2;
        frame.AddChild(DeviceIcons.Create(ad.Model, pictureSize, new Rect2(middle - new Vector2(14, 25), new Vector2(28, 50)), zoom));
        row.AddChild(frame);
        return row;
    }
}
