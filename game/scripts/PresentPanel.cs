using Godot;
using RepairGame.Core.Town;

/// <summary>Small presents from the Christmas market, one for each person the player knows.</summary>
public partial class PresentPanel : PanelContainer
{
    private VBoxContainer _rows = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(820, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, "The Christmas market");
        _rows = new VBoxContainer();
        _rows.AddThemeConstantOverride("separation", 6);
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
        var people = ChristmasMarket.For(Session.Workshop);
        if (people.Count == 0)
            _rows.AddChild(UiFactory.CreateLabel("Candles, wool and gingerbread. Get to know somebody first, and buy them something."));

        foreach (var (person, present) in people)
            AddRow(person, present);
    }

    private void AddRow(string person, string present)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        _rows.AddChild(row);

        var label = UiFactory.CreateLabel($"{person}: {present}");
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);

        var isGiven = ChristmasMarket.HasGiven(Session.Workshop, person, Session.DayNumber);
        var button = new Button
        {
            Text = isGiven ? "Given" : $"Give it ({ChristmasMarket.PresentPrice} kr)",
            Disabled = !ChristmasMarket.CanGive(Session.Workshop, Session.Day, person),
            CustomMinimumSize = new Vector2(210, 0),
            FocusMode = FocusModeEnum.None
        };
        button.Pressed += () =>
        {
            Session.Announce(ChristmasMarket.Give(Session.Workshop, Session.Day, person));
            Session.Sounds.Play("right");
            Refresh();
        };
        row.AddChild(button);
    }
}
