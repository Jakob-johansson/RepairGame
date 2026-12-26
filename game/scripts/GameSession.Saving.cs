using System.Linq;
using Godot;
using RepairGame.Core.Economy;
using RepairGame.Core.Player;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Town;

/// <summary>Starting, loading and leaving a game. It's only saved when the player goes to bed.</summary>
public partial class GameSession
{
    private const int StartingBalance = 1000;

    private int _slot = 1;

    // How a new game looked before its first day began.
    private SaveGame _firstMorning = null!;

    /// <summary>True when there is a game to continue.</summary>
    public bool HasGame { get; private set; }

    /// <summary>Why the save couldn't be read, or empty.</summary>
    public string LoadProblem { get; private set; } = "";

    public bool IsAtTitle => GetTree().CurrentScene is TitleView;

    /// <summary>Goes back to the last time the player went to bed, in the game that was played last. Without any games it's a new one.</summary>
    private void LoadLastNight()
    {
        LoadProblem = "";
        HasGame = SaveFile.NewestFirst().Any(TryLoad);

        if (!HasGame)
            ResetGame(SaveFile.FirstEmpty() ?? 1, new PlayerProfile());
    }

    /// <summary>Starts the morning that was saved in one of the games.</summary>
    public void ContinueGame(int slot)
    {
        if (IsTransitioning)
            return;

        if (slot != _slot && !TryLoad(slot))
        {
            // Shows what went wrong, and whatever can still be played.
            var problem = LoadProblem;
            LoadLastNight();
            LoadProblem = problem;
            GetTree().ReloadCurrentScene();
            return;
        }

        Continue();
    }

    public void DeleteGame(int slot)
    {
        try
        {
            SaveFile.Delete(slot);
        }
        catch (System.Exception e)
        {
            GD.PushError($"Could not delete game {slot}: {e}");
        }

        LoadLastNight();
    }

    /// <summary>Starts the morning that was saved last.</summary>
    public void Continue()
    {
        HasGame = true;
        LoadProblem = "";
        ChangeScene(ApartmentScene, ArrivalPoint);
    }

    /// <summary>Starts from day 1 in an empty place. The first morning is saved at once, so the new character isn't lost.</summary>
    public void StartNewGame(int slot, PlayerProfile player)
    {
        if (IsTransitioning)
            return;

        ResetGame(slot, player);
        Continue();
        if (!TryWrite(_firstMorning))
            Announce("The game could not be saved! Your progress is only kept until you quit.");
    }

    /// <summary>Leaves the day as it is. Only sleeping saves, so the title screen shows last night's game again.</summary>
    public void GoToTitle() => ChangeScene(TitleScene, "");

    /// <summary>The window's X. The first time it only warns that today is lost, the second time it closes the game.</summary>
    private void Quit()
    {
        if (IsAtTitle || _menu.IsWarningAboutQuitting)
            GetTree().Quit();
        else
            _menu.OpenWithQuitWarning();
    }

    private void ResetGame(int slot, PlayerProfile player)
    {
        ClearGame();
        _slot = slot;
        Workshop = new Workshop(new Wallet(StartingBalance), _priceList) { Player = player };
        _lastBalance = Workshop.Wallet.Balance;
        _firstMorning = SaveGameMapper.Capture(Workshop, DayNumber, NotebookPagesRead, SeenDialogues);
        StartNextDay();
    }

    // Everything that isn't in the save has to be forgotten too, or it would follow along into another game.
    private void ClearGame()
    {
        DayNumber = 0;
        NotebookPagesRead = 0;
        SeenDialogues.Clear();
        SelectedBenchJob = null;
        LastTalkedTo = null;
        MessageLog.Clear();
        _notices.Clear();
        _caption.Clear();
        _hints.Clear();
        _shownGoal = null;
        UnreadMorning = null;
        HasNewFind = false;
    }

    // The only place that saves. It's done before the new day starts. Loading then simply plays that morning again, with deliveries and customers.
    private void SaveAndStartNextDay()
    {
        // The rent is taken before saving, so loading can't take it twice.
        var rent = Rent.IsRentDay(DayNumber) ? Workshop.CollectRent() : null;

        TownProjects.PassNight(Workshop, DayNumber, SeenDialogues);
        Workshop.Diary.Write(Day, _talkedToToday);
        var saved = TryWrite(SaveGameMapper.Capture(Workshop, DayNumber, NotebookPagesRead, SeenDialogues));
        StartNextDay(rent);
        Sounds.Play("morning");

        if (!saved)
            Announce("The game could not be saved! Your progress is only kept until you quit.");
    }

    private bool TryWrite(SaveGame save)
    {
        try
        {
            SaveFile.Write(_slot, save);
            return true;
        }
        catch (System.Exception e)
        {
            GD.PushError($"Saving failed: {e}");
            return false;
        }
    }

    /// <summary>False if the save is broken. Then <see cref="LoadProblem"/> says what happened to it.</summary>
    private bool TryLoad(int slot)
    {
        ClearGame();
        _slot = slot;

        try
        {
            var save = SaveFile.Read(slot);
            Workshop = SaveGameMapper.RestoreWorkshop(save, _priceList);
            DayNumber = save.CompletedDays;
            NotebookPagesRead = save.NotebookPagesRead;
            SeenDialogues.UnionWith(save.SeenDialogues ?? []);
            _lastBalance = Workshop.Wallet.Balance;

            StartNextDay();
            return true;
        }
        catch (System.Exception e)
        {
            GD.PushError($"Loading failed: {e}");
        }

        try
        {
            LoadProblem = $"One of your games could not be read. The file is kept as {SaveFile.SetAsideBroken(slot)}.";
        }
        catch (System.Exception e)
        {
            GD.PushError($"Could not set the broken save aside: {e}");
            LoadProblem = "One of your games could not be read, and the file could not be moved.";
        }

        return false;
    }
}
