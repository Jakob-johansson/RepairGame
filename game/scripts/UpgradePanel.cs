using System;
using Godot;
using RepairGame.Core.Shop;

/// <summary>Everything the player can improve in the shop. Opened from the day's summary.</summary>
public partial class UpgradePanel : PanelContainer
{
    public event Action? Bought;

    private VBoxContainer _rows = null!;
    private Label _debtLabel = null!;

    private static Workshop Workshop => GameSession.Instance.Workshop;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(1072, 0);
        Visible = false;

        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 20);
        AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        margin.AddChild(content);

        content.AddChild(UiFactory.CreateLabel("Shop upgrades"));
        _debtLabel = UiFactory.CreateLabel("Pay the rent you owe first. The landlord is very clear about that.");
        _debtLabel.Modulate = new Color("#ff9d7a");
        content.AddChild(_debtLabel);

        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 380),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        content.AddChild(scroll);

        _rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _rows.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(_rows);

        var close = new Button { Text = "Back", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        close.Pressed += () => Visible = false;
        content.AddChild(close);
    }

    public void Open()
    {
        Visible = true;
        Refresh();
    }

    private void Refresh()
    {
        UiFactory.Clear(_rows);
        _debtLabel.Visible = Workshop.RentDebt > 0;

        foreach (var upgrade in UpgradeCatalog.All)
            _rows.AddChild(CreateRow(upgrade));
    }

    private HBoxContainer CreateRow(Upgrade upgrade)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);

        var text = UiFactory.CreateLabel($"{upgrade.Name}: {upgrade.Description}");
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(text);

        var button = new Button
        {
            Text = DescribeButton(upgrade),
            Disabled = !Workshop.CanBuy(upgrade.Type),
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(290, 0),
            SizeFlagsVertical = SizeFlags.ShrinkCenter
        };
        button.Pressed += () => Buy(upgrade);
        row.AddChild(button);

        // Room for the scroll bar.
        row.AddChild(new Control { CustomMinimumSize = new Vector2(4, 0) });
        return row;
    }

    private static string DescribeButton(Upgrade upgrade) =>
        Workshop.Upgrades.Has(upgrade.Type) ? "Owned"
        : upgrade.Requires is { } first && !Workshop.Upgrades.Has(first) ? $"First: {UpgradeCatalog.Get(first).Name}"
        : Workshop.Reputation.Value < upgrade.RequiredReputation ? $"Needs {upgrade.RequiredReputation} reputation"
        : $"Buy ({upgrade.Cost} kr)";

    private void Buy(Upgrade upgrade)
    {
        Workshop.BuyUpgrade(upgrade.Type);
        GameSession.Instance.Message = upgrade.Type is UpgradeType.Renovation or UpgradeType.Expansion or UpgradeType.GrandShop
            ? "The builders start hammering at once. Go out for a minute, and come back to a new shop!"
            : $"{upgrade.Name}: done!";
        Refresh();
        Bought?.Invoke();
    }
}
