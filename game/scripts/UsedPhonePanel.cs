using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>Used devices to buy: under Sune's counter or on the tables at the flea market. Sune also takes phones back.</summary>
public partial class UsedPhonePanel : PanelContainer
{
    public required string Title { get; init; }
    public required string EmptyText { get; init; }
    public required Func<IReadOnlyList<PhoneOffer>> GetOffers { get; init; }

    private VBoxContainer _rows = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(960, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, Title);
        _rows = new VBoxContainer();
        _rows.AddThemeConstantOverride("separation", 14);
        content.AddChild(_rows);
    }

    public void Open()
    {
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        UiFactory.Clear(_rows);

        var offers = GetOffers();
        foreach (var offer in offers)
            AddOffer(offer);

        if (offers.Count == 0)
            _rows.AddChild(UiFactory.CreateLabel(EmptyText));

        AddSellBack();
    }

    private void AddSellBack()
    {
        var returnable = Session.Workshop.OwnPhones.Where(Session.Day.CanSellBack).ToList();
        if (returnable.Count == 0)
            return;

        _rows.AddChild(UiFactory.CreateDivider());
        _rows.AddChild(UiFactory.CreateLabel("Yours. Sune takes them back for half the price."));

        // A flow container starts a new line when the buttons don't fit.
        var buttons = new HFlowContainer();
        buttons.AddThemeConstantOverride("h_separation", 12);
        _rows.AddChild(buttons);

        foreach (var phone in returnable)
        {
            var name = phone.Device.Model.Name + (phone.Device.IsWorking ? " (works!)" : "");
            var button = new Button { Text = $"{name} +{phone.SellBackPrice} kr", FocusMode = FocusModeEnum.None };
            button.Pressed += () => SellBack(phone);
            buttons.AddChild(button);
        }
    }

    private void AddOffer(PhoneOffer offer)
    {
        var isFriend = Session.Workshop.Relationships.GetFriendship(SuneShop.OwnerName) >= Relationships.FriendAt;

        var text = $"{offer.Device.Model.Name}, sells for {UsedPhonePrices.Working(offer.Device.Model)} kr when it works\n\"{offer.Clue}\"";
        if (isFriend && offer.FriendClue != "")
            text += $"\n\"{offer.FriendClue}\"";

        // The device lies on a cloth, with a handwritten note beside it.
        var card = new PanelContainer { Theme = Skins.Paper };
        _rows.AddChild(card);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        card.AddChild(row);

        var cloth = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        cloth.AddThemeStyleboxOverride("panel", Skins.CreateBox("#5a3f4c", 4, margin: 6));
        var picture = new Control { CustomMinimumSize = new Vector2(64, 56) };
        var canvas = new PixelCanvas();
        picture.AddChild(canvas);
        DeviceIcons.AddTo(canvas, offer.Device.Model, new Rect2(18, 4, 28, 50));
        cloth.AddChild(picture);
        row.AddChild(cloth);

        var label = UiFactory.CreateLabel(text);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);

        var button = new Button
        {
            Text = $"Buy ({offer.Price} kr)",
            Disabled = !Session.Day.CanBuyPhone(offer),
            FocusMode = FocusModeEnum.None,
            SizeFlagsVertical = SizeFlags.ShrinkCenter
        };
        button.Pressed += () => Buy(offer);
        row.AddChild(button);
    }

    private void Buy(PhoneOffer offer)
    {
        Session.Day.BuyPhone(offer);
        Session.Message = $"You bought a {offer.Device.Model.Name}. It's waiting at your bench.";
        Refresh();
    }

    private void SellBack(OwnPhone phone)
    {
        Session.Day.SellBack(phone);
        Session.Message = $"+{phone.SellBackPrice} kr. Sune drops the {phone.Device.Model.Name} in a box without a word.";
        Refresh();
    }
}
