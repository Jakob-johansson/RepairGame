using System;
using Godot;
using RepairGame.Core.Saving;
using RepairGame.Core.Town;

/// <summary>The four places for saved games on the title screen: play one, start a new one or throw one away.</summary>
public partial class SavedGames : PanelContainer
{
    private readonly VBoxContainer _cards = new();
    private Label _hint = null!;
    private int? _deleting;

    private static GameSession Session => GameSession.Instance;

    /// <summary>An empty place was chosen.</summary>
    public event Action<int>? NewGameChosen;

    /// <summary>A game was thrown away, so the one to continue may be another one now.</summary>
    public event Action? GameDeleted;

    public SavedGames()
    {
        Visible = false;
        Position = new Vector2(236, 92);
        CustomMinimumSize = new Vector2(680, 0);
    }

    public override void _Ready()
    {
        var content = UiFactory.CreatePanelContent(this, "Your games", closesWithE: false);
        _hint = Skins.CreateText("", Skins.Dim, wraps: true);
        content.AddChild(_hint);
        _cards.AddThemeConstantOverride("separation", 8);
        content.AddChild(_cards);
    }

    public void Open(string hint)
    {
        _hint.Text = hint;
        _hint.Visible = hint != "";
        _deleting = null;
        Refresh();
        Visible = true;
    }

    private void Refresh()
    {
        UiFactory.Clear(_cards);
        for (var slot = 1; slot <= SaveSummary.MaxGames; slot++)
            _cards.AddChild(CreateCard(slot));
    }

    private PanelContainer CreateCard(int slot)
    {
        var card = new PanelContainer { CustomMinimumSize = new Vector2(0, 92) };
        card.AddThemeStyleboxOverride("panel", Skins.CreateInset(10));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        card.AddChild(row);

        if (!SaveFile.Exists(slot))
        {
            row.AddChild(CreateText("Empty", "Room for a new shop.", Skins.Dim));
            row.AddChild(CreateButton("New game", () => NewGameChosen?.Invoke(slot), 130));
        }
        else if (_deleting == slot)
        {
            row.AddChild(CreateText("Throw this game away?", "It can't be undone in the game.", Skins.Gold));
            var yes = CreateButton("Yes", () => Delete(slot), 80);
            yes.ThemeTypeVariation = UiFactory.DangerButton;
            row.AddChild(yes);
            row.AddChild(CreateButton("Keep it", () => AskAbout(null), 110));
        }
        else
        {
            AddGame(row, slot);
        }

        return card;
    }

    private void AddGame(Container row, int slot)
    {
        if (SaveFile.Peek(slot) is { } game)
        {
            row.AddChild(new TextureRect
            {
                Texture = PlayerPainter.Portrait(game.Player),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                CustomMinimumSize = new Vector2(70, 70),
                TextureFilter = TextureFilterEnum.Nearest
            });
            row.AddChild(CreateText(game.Player.Name, $"Day {game.Day}, {Seasons.Of(game.Day).ToString().ToLowerInvariant()}   {game.Balance} kr", Skins.Bright));
            row.AddChild(CreateButton("Play", () => Session.ContinueGame(slot), 100));
        }
        else
        {
            row.AddChild(CreateText("Broken", "This game can't be read.", Skins.Dim));
        }

        var delete = CreateButton("", () => AskAbout(slot), 40);
        delete.Icon = UiIcons.Get("cross");
        delete.ThemeTypeVariation = UiFactory.DangerButton;
        row.AddChild(delete);
    }

    private static VBoxContainer CreateText(string title, string text, Color color)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        column.AddThemeConstantOverride("separation", 0);
        column.AddChild(Skins.CreateText(title, color));
        column.AddChild(Skins.CreateText(text, Skins.Dim));
        return column;
    }

    private static Button CreateButton(string text, Action run, int width)
    {
        var button = UiFactory.CreateMenuButton(text, run, width);
        button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return button;
    }

    private void AskAbout(int? slot)
    {
        _deleting = slot;
        Refresh();
    }

    private void Delete(int slot)
    {
        _deleting = null;
        _hint.Visible = false; // there is room now
        Session.DeleteGame(slot);
        Refresh();
        GameDeleted?.Invoke();
    }
}
