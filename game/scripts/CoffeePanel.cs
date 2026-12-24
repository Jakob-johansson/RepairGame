using Godot;
using RepairGame.Core.Town;

/// <summary>What Emelie sells: a thermos for the customers in the shop.</summary>
public partial class CoffeePanel : PanelContainer
{
    private Label _text = null!;
    private Button _buyButton = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(680, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, "At the counter");
        _text = UiFactory.CreateLabel();
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        content.AddChild(_text);

        _buyButton = new Button { Icon = UiIcons.Get("cup"), FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        _buyButton.Pressed += Buy;
        content.AddChild(_buyButton);
    }

    public void Open()
    {
        Refresh();
        Visible = true;
    }

    private void Refresh()
    {
        var when = Session.Day.IsDayOff ? "the next day you open"
            : TownHours.IsMorning(Session.Day) ? "today" : "tomorrow";
        _text.Text = Session.Workshop.HasCoffee
            ? $"Your thermos is ready. Customers will wait longer {when}."
            : $"A thermos of coffee for your counter. Customers wait 25% longer {when}.";
        _buyButton.Text = $"Buy a thermos ({Cafe.CoffeePrice} kr)";
        _buyButton.Disabled = !Session.Workshop.CanBuyCoffee;
    }

    private void Buy()
    {
        Session.Workshop.BuyCoffee();
        Session.Say("\"Bring the thermos back,\" says Emelie. \"They never do.\"");
        Refresh();
    }
}
