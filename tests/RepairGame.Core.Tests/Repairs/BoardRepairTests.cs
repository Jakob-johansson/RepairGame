using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Repairs;
using RepairGame.Core.Saving;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

namespace RepairGame.Core.Tests.Repairs;

public class BoardRepairTests
{
    private static float JustRight(int leg) => BoardRepair.SecondsToMelt(leg) + 0.1f;

    private readonly Workshop _workshop = CreateWorkshop();

    private static Workshop CreateWorkshop()
    {
        var workshop = new Workshop(new Wallet(20000), PriceList.Default(), new Reputation(80));
        workshop.BuyUpgrade(UpgradeType.MicroSolderingStation);
        return workshop;
    }

    private static RepairJob CreateJob(ComponentType fault = ComponentType.Motherboard, string name = "Kevin", DeviceModel? model = null) =>
        new(name, "It won't turn on.", Device.CreateWithFault(model ?? DeviceCatalog.PomeloX, fault), 500);

    private BoardRepair Open(RepairJob job)
    {
        var hands = new HandsOnRepair(job, _workshop, new Random(1));
        hands.RemoveCover();
        hands.Heat();
        hands.Open();
        hands.RemoveShield();
        hands.TakeOut(job.Device.Model.PowerPart);
        if (job.Device.Model.HasPaste)
            hands.TakeOut(ComponentType.Fan);
        hands.TakeOut(ComponentType.Motherboard);
        return new BoardRepair(job, _workshop);
    }

    private static void TouchAllLegs(BoardRepair repair, BoardChip chip)
    {
        for (var leg = 0; leg < Board.LegsPerChip; leg++)
        {
            repair.Cool(3);
            Assert.Equal(RepairOutcome.Done, repair.Solder(chip, leg, JustRight(leg)).Outcome);
        }
    }

    private static void SwapChip(BoardRepair repair, BoardChip chip)
    {
        TouchAllLegs(repair, chip);
        Assert.Equal(RepairOutcome.Done, repair.LiftOff(chip).Outcome);
        Assert.Equal(RepairOutcome.Done, repair.Place(chip, chip).Outcome);
        TouchAllLegs(repair, chip);
    }

    public static TheoryData<string> Models => new(DeviceCatalog.All.Where(m => !m.IsWatch).Select(m => m.Id));

    [Theory]
    [MemberData(nameof(Models))]
    public void SwappingTheBadChip_MendsTheBoardInEveryModel(string modelId)
    {
        var job = CreateJob(model: DeviceCatalog.Get(modelId));
        var repair = Open(job);
        var bad = repair.Board.Faulty!.Value;

        SwapChip(repair, bad);

        var board = job.Device.GetComponent(ComponentType.Motherboard);
        Assert.True(board.IsMended);
        Assert.False(board.IsBroken);
        Assert.False(board.IsReplaced);
        Assert.True(job.IsCleanJob);
        Assert.Equal(1, _workshop.GetExperience(ComponentType.Motherboard));
        Assert.Equal(ChipDrawer.StartingCount - 1, _workshop.Chips.GetCount(bad));

        var hands = new HandsOnRepair(job, _workshop, new Random(1));
        hands.PutBack(ComponentType.Motherboard);
        if (job.Device.Model.HasPaste)
        {
            hands.WipePaste();
            hands.SpreadPaste(0.6);
            hands.PutBack(ComponentType.Fan);
        }

        hands.PutBack(job.Device.Model.PowerPart);
        TestRepairs.PutTogether(hands);
        Assert.True(job.Device.IsWorking);
    }

    [Fact]
    public void OnlyTheBadChip_ShowsTooLittle()
    {
        var repair = Open(CreateJob());

        foreach (var chip in Enum.GetValues<BoardChip>())
            Assert.Equal(repair.Board.Faulty != chip, repair.Read(chip) == BoardRepair.PrintedVolts(chip));
    }

    [Fact]
    public void EveryChipCanBeTheBadOne_AndSomeLookBurnt()
    {
        var boards = Enumerable.Range(0, 60).Select(i => Open(CreateJob(name: new string('a', i + 1))).Board).ToList();

        Assert.Equal(Enum.GetValues<BoardChip>().Length, boards.Select(b => b.Faulty).Distinct().Count());
        Assert.InRange(boards.Count(b => b.LooksBurnt), 10, 40);
    }

    [Fact]
    public void TheIron_HasToTouchLongEnoughButNotTooLong()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;

        Assert.Contains("short", repair.Solder(bad, 0, BoardRepair.MeltSeconds - 0.1f).Message);
        Assert.Contains("thick", repair.Solder(bad, BoardRepair.ThickLeg, BoardRepair.MeltSeconds).Message);
        Assert.Equal(0, repair.Board.Damage);

        var burnt = repair.Solder(bad, 0, repair.SecondsToSmoke(0));
        Assert.Contains("smokes", burnt.Message);
        Assert.Equal(RepairOutcome.Damaged, burnt.Outcome);
        Assert.True(repair.Board.Get(bad).IsSoldered(0));
        Assert.True(repair.Board.Get(bad).IsBurnt(0));
        Assert.Equal(1, repair.Board.Damage);

        Assert.Equal(RepairOutcome.Done, repair.Solder(bad, 0, BoardRepair.MeltSeconds).Outcome);
        Assert.False(repair.Board.Get(bad).IsSoldered(0));
    }

    private void Ruin(BoardRepair repair)
    {
        for (var i = 0; i < Board.MostDamage; i++)
            repair.Solder(BoardChip.Power, i, repair.SecondsToSmoke(i));
        Assert.True(repair.Board.IsRuined);
    }

    [Fact]
    public void ThreeMistakes_KillTheBoard_AndOnlyANewOneHelps()
    {
        var job = CreateJob();
        var repair = Open(job);
        Ruin(repair);

        Assert.Equal(1, job.Accidents);
        Assert.False(job.IsCleanJob);
        Assert.All(new[] { repair.Solder(BoardChip.Power, 0, JustRight(0)), repair.LiftOff(BoardChip.Power), repair.Pull(BoardChip.Power),
            repair.Place(BoardChip.Power, BoardChip.Power), repair.Turn(BoardChip.Power) }, r => Assert.Contains("dead", r.Message));

        _workshop.Inventory.Add(PartKey.For(job.Device.Model, ComponentType.Motherboard), 1);
        new HandsOnRepair(job, _workshop, new Random(1)).Fit(ComponentType.Motherboard);
        Assert.Empty(_workshop.OldBoards);
        Assert.Equal(1, _workshop.ScrapParts);
        Assert.False(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
    }

    [Fact]
    public void ABoardThatWorked_IsBrokenWhenItDies()
    {
        var job = CreateJob(ComponentType.Battery);
        Ruin(Open(job));

        Assert.True(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
        Assert.False(job.Device.IsWorking);
    }

    [Fact]
    public void AnOldBoard_ThatDies_IsScrap()
    {
        var repair = new BoardRepair(SwapWholeBoard(CreateJob()), _workshop);
        Ruin(repair);

        Assert.Empty(_workshop.OldBoards);
        Assert.Equal(1, _workshop.ScrapParts);
        Assert.Equal(0, BoardsInDrawer);
    }

    [Fact]
    public void TheBoard_BlistersWithoutARest()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;
        var leg = 0;
        RepairResult result;
        do
            result = repair.Solder(bad, leg++, repair.SecondsToSmoke(leg - 1) - 0.05f);
        while (result.Outcome == RepairOutcome.Done);

        Assert.Contains("blisters", result.Message);
        Assert.InRange(leg, 3, Board.LegsPerChip);
        Assert.Equal(1, repair.Board.Damage);
        repair.Cool(60);
        Assert.Equal(0, repair.GetHeat(bad));
    }

    [Fact]
    public void TearingOffAChip_HurtsTheBoard_ButItCanStillBeSaved()
    {
        var job = CreateJob();
        var repair = Open(job);
        var bad = repair.Board.Faulty!.Value;
        repair.Solder(bad, 0, JustRight(0));

        Assert.Equal(RepairOutcome.Damaged, repair.Pull(bad).Outcome);
        Assert.Equal(1, repair.Board.Damage);
        Assert.False(repair.Board.Get(bad).IsBurnt(0));
        Assert.True(repair.Board.Get(bad).IsBurnt(1));

        repair.Place(bad, bad);
        TouchAllLegs(repair, bad);
        Assert.False(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
    }

    [Fact]
    public void AChipTheWrongWayAround_HasToBeTurnedFirst()
    {
        var job = CreateJob();
        var repair = Open(job);
        var bad = repair.Board.Faulty!.Value;
        TouchAllLegs(repair, bad);
        repair.LiftOff(bad);
        repair.Place(bad, bad, isTurned: true);

        Assert.Contains("dot", repair.Solder(bad, 0, JustRight(0)).Message);
        Assert.False(repair.Board.Get(bad).IsSoldered(0));

        repair.Turn(bad);
        TouchAllLegs(repair, bad);
        Assert.True(repair.Board.IsWorking);
        Assert.Equal(0, repair.Board.Damage);
        Assert.Equal(0, job.WastedParts);
    }

    [Fact]
    public void LooseLegs_OfTheBadChip_StayLoose()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;
        repair.Solder(bad, 0, JustRight(0));

        Assert.Equal(RepairOutcome.NotPossible, repair.Solder(bad, 0, JustRight(0)).Outcome);
        Assert.False(repair.Board.Get(bad).IsSoldered(0));
    }

    [Fact]
    public void AWholeChip_CanBeSolderedAtANormalPace_WithoutARest()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;
        for (var leg = 0; leg < Board.LegsPerChip; leg++)
        {
            // In the middle of the green part, and then half a second to get to the next one.
            var seconds = (BoardRepair.SecondsToMelt(leg) + repair.SecondsToSmoke(leg)) / 2;
            Assert.Equal(RepairOutcome.Done, repair.Solder(bad, leg, seconds).Outcome);
            repair.Cool(0.5f);
        }

        Assert.True(repair.Board.Get(bad).IsLoose);
        Assert.Equal(0, repair.Board.Damage);
    }

    [Fact]
    public void AChip_CanBeTurnedUntilItIsSoldered()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;
        Assert.Equal(RepairOutcome.NotPossible, repair.Turn(bad).Outcome);
        TouchAllLegs(repair, bad);
        repair.LiftOff(bad);
        repair.Place(bad, bad, isTurned: true);
        repair.Turn(bad);
        Assert.False(repair.Board.Get(bad).IsTurned);

        repair.Solder(bad, 0, JustRight(0));
        Assert.Equal(RepairOutcome.NotPossible, repair.Turn(bad).Outcome);
    }

    [Fact]
    public void ASteadyHand_HasMoreTime()
    {
        var repair = Open(CreateJob());
        var before = repair.SecondsToSmoke(0);
        for (var i = 0; i < 30; i++)
            _workshop.LearnFrom(ComponentType.Motherboard);

        Assert.InRange(repair.SecondsToSmoke(0) - before, 0.2f, 0.4f);
    }

    [Fact]
    public void AChip_IsStuckUntilEveryLegIsLoose()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;
        repair.Solder(bad, 0, JustRight(0));

        Assert.Equal(RepairOutcome.NotPossible, repair.LiftOff(bad).Outcome);
        Assert.Equal(RepairOutcome.NotPossible, repair.Place(bad, bad).Outcome);
    }

    [Fact]
    public void ANewChip_OnlyFitsInItsOwnPlace()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;
        var other = Enum.GetValues<BoardChip>().First(c => c != bad);
        TouchAllLegs(repair, bad);
        repair.LiftOff(bad);

        Assert.Equal(RepairOutcome.NotPossible, repair.Place(other, bad).Outcome);
        Assert.Equal(ChipDrawer.StartingCount, _workshop.Chips.GetCount(other));
    }

    [Fact]
    public void SolderedLegsOfANewChip_StaySoldered()
    {
        var repair = Open(CreateJob());
        var bad = repair.Board.Faulty!.Value;
        SwapChip(repair, bad);

        Assert.Equal(RepairOutcome.NotPossible, repair.Solder(bad, 0, JustRight(0)).Outcome);
        Assert.True(repair.Board.IsWorking);
    }

    [Fact]
    public void SwappingAChipThatWorked_WastesItAndDoesNotHelp()
    {
        var job = CreateJob();
        var repair = Open(job);
        SwapChip(repair, Enum.GetValues<BoardChip>().First(c => c != repair.Board.Faulty));

        Assert.True(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
        Assert.Equal(1, job.WastedParts);
        Assert.Equal(0, _workshop.GetExperience(ComponentType.Motherboard));
    }

    [Fact]
    public void ABoardThatWorks_StopsWorkingWithALooseLeg()
    {
        var job = CreateJob(ComponentType.Battery);
        var repair = Open(job);
        var board = job.Device.GetComponent(ComponentType.Motherboard);
        Assert.Null(repair.Board.Faulty);

        repair.Solder(BoardChip.Power, 0, JustRight(0));
        Assert.True(board.IsBroken);

        repair.Solder(BoardChip.Power, 0, JustRight(0));
        Assert.False(board.IsBroken);
    }

    [Fact]
    public void AMendedBoard_CanBreakAgain()
    {
        var job = CreateJob();
        var repair = Open(job);
        SwapChip(repair, repair.Board.Faulty!.Value);

        job.Break(ComponentType.Motherboard);

        Assert.False(job.Device.GetComponent(ComponentType.Motherboard).IsMended);
        Assert.NotNull(new BoardRepair(job, _workshop).Board.Faulty);
        Assert.True(new BoardRepair(job, _workshop).Board.LooksBurnt);
    }

    [Fact]
    public void ANewBoard_HasNoBadChip()
    {
        var job = CreateJob();
        Open(job);
        _workshop.Inventory.Add(PartKey.For(job.Device.Model, ComponentType.Motherboard), 1);
        new HandsOnRepair(job, _workshop, new Random(1)).Fit(ComponentType.Motherboard);

        Assert.Null(job.Device.Board);
        Assert.False(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
    }

    private OldBoard SwapWholeBoard(RepairJob job)
    {
        Open(job);
        _workshop.Inventory.Add(PartKey.For(job.Device.Model, ComponentType.Motherboard), 1);
        new HandsOnRepair(job, _workshop, new Random(1)).Fit(ComponentType.Motherboard);
        return Assert.Single(_workshop.OldBoards);
    }

    private int BoardsInDrawer => _workshop.Inventory.GetCount(PartKey.For(DeviceCatalog.PomeloX, ComponentType.Motherboard));

    [Fact]
    public void ASwappedBoard_IsKeptWithItsBadChip()
    {
        var job = CreateJob();
        var badChip = Open(job).Board.Faulty;

        var old = SwapWholeBoard(job);

        Assert.Equal(DeviceCatalog.PomeloX, old.Model);
        Assert.Equal(badChip, old.Board.Faulty);
        Assert.Equal(0, _workshop.ScrapParts);
        Assert.False(job.Device.GetComponent(ComponentType.Motherboard).IsBroken);
    }

    [Fact]
    public void AnOldBoard_ThatIsMended_BecomesASparePart()
    {
        var job = CreateJob();
        var repair = new BoardRepair(SwapWholeBoard(job), _workshop);

        SwapChip(repair, repair.Board.Faulty!.Value);

        Assert.True(repair.IsInDrawer);
        Assert.Equal(1, BoardsInDrawer);
        Assert.Empty(_workshop.OldBoards);
        Assert.Equal(0, job.WastedParts);
        Assert.Equal(RepairOutcome.NotPossible, repair.Solder(BoardChip.Power, 0, JustRight(0)).Outcome);
    }

    [Fact]
    public void ABoardWithoutABadChip_GoesStraightToTheDrawer()
    {
        var job = CreateJob(ComponentType.Battery);
        Open(job);
        _workshop.Inventory.Add(PartKey.For(job.Device.Model, ComponentType.Motherboard), 1);

        new HandsOnRepair(job, _workshop, new Random(1)).Fit(ComponentType.Motherboard);

        Assert.Empty(_workshop.OldBoards);
        Assert.Equal(1, BoardsInDrawer);
        Assert.Equal(1, job.WastedParts);
    }

    [Fact]
    public void AnOldBoard_CanBeScrapped()
    {
        var old = SwapWholeBoard(CreateJob());

        _workshop.Scrap(old);
        _workshop.Scrap(old);

        Assert.Empty(_workshop.OldBoards);
        Assert.Equal(1, _workshop.ScrapParts);
    }

    [Fact]
    public void AHalfDoneOldBoard_IsSaved()
    {
        var old = SwapWholeBoard(CreateJob());
        var bad = old.Board.Faulty!.Value;
        var repair = new BoardRepair(old, _workshop);
        TouchAllLegs(repair, bad);
        repair.LiftOff(bad);

        var restored = SaveAndLoad();

        var board = Assert.Single(restored.OldBoards);
        Assert.Equal(old.Model, board.Model);
        Assert.Equal(bad, board.Board.Faulty);
        Assert.True(board.Board.Get(bad).IsEmpty);
    }

    [Fact]
    public void TheStation_NeedsTheUpgradeAndTheBoard()
    {
        Assert.Throws<InvalidOperationException>(() => new BoardRepair(CreateJob(), _workshop));

        var job = CreateJob();
        Open(job);
        var poorShop = new Workshop(new Wallet(0), PriceList.Default());
        Assert.Throws<InvalidOperationException>(() => new BoardRepair(job, poorShop));
    }

    [Fact]
    public void AChip_CostsMuchLessThanAnyBoard() =>
        Assert.All(DeviceCatalog.All, model =>
            Assert.True(ChipDrawer.Price * 3 < _workshop.GetPartCost(model, ComponentType.Motherboard)));

    [Fact]
    public void OrderedChips_ArriveTheNextMorning_AndCanBeCancelled()
    {
        var day = CreateDay(1);
        var balance = _workshop.Wallet.Balance;

        day.OrderChips(BoardChip.Memory, 3);
        Assert.Equal(ChipDrawer.Price, day.CancelOrderedChips(BoardChip.Memory, 1));
        Assert.Equal(balance - 2 * ChipDrawer.Price, _workshop.Wallet.Balance);
        Assert.Equal(2 * ChipDrawer.Price, day.Report.PartsCost);
        Assert.Equal(ChipDrawer.StartingCount, _workshop.Chips.GetCount(BoardChip.Memory));

        CreateDay(2);
        Assert.Equal(ChipDrawer.StartingCount + 2, _workshop.Chips.GetCount(BoardChip.Memory));
        Assert.Equal(0, _workshop.Chips.OrderedCount);
    }

    private WorkDay CreateDay(int number) => new(number, _workshop, new RepairJobGenerator(new Random(1), PriceList.Default()), new Random(1));

    [Fact]
    public void HalfFinishedWork_IsSaved()
    {
        var job = CreateJob();
        var repair = Open(job);
        var bad = repair.Board.Faulty!.Value;
        TouchAllLegs(repair, bad);
        repair.LiftOff(bad);
        repair.Place(bad, bad);
        repair.Solder(bad, 2, JustRight(2));
        repair.Solder(bad, 3, repair.SecondsToSmoke(3));
        _workshop.DropOff(job, 3, 600);
        _workshop.OrderChips(BoardChip.Sound, 2);

        var loaded = SaveAndLoad();
        var device = loaded.RepairShelf[0].Job.Device;
        var spot = device.Board!.Get(bad);

        Assert.True(spot.IsNew);
        Assert.False(spot.IsTurned);
        Assert.True(spot.IsBurnt(3));
        Assert.Equal(1, device.Board.Damage);
        Assert.Equal([false, false, true, false, false, false], Enumerable.Range(0, Board.LegsPerChip).Select(spot.IsSoldered));
        Assert.Null(device.Board.Faulty);
        Assert.True(device.GetComponent(ComponentType.Motherboard).IsBroken);
        Assert.Equal(ChipDrawer.StartingCount - 1, loaded.Chips.GetCount(bad));
        Assert.Equal(2, loaded.Chips.GetOrdered(BoardChip.Sound));
    }

    [Fact]
    public void AChipTheWrongWayAround_IsSaved()
    {
        var job = CreateJob();
        var repair = Open(job);
        var bad = repair.Board.Faulty!.Value;
        TouchAllLegs(repair, bad);
        repair.LiftOff(bad);
        repair.Place(bad, bad, isTurned: true);
        _workshop.DropOff(job, 3, 600);

        Assert.True(SaveAndLoad().RepairShelf[0].Job.Device.Board!.Get(bad).IsTurned);
    }

    [Fact]
    public void SavesFromBeforeTheChips_GetTheOnesThatAreIncluded()
    {
        var old = SaveGameMapper.Capture(_workshop, 1, 0, []) with { Chips = null };
        var loaded = SaveGameMapper.RestoreWorkshop(SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(old)), PriceList.Default());

        Assert.All(Enum.GetValues<BoardChip>(), chip => Assert.Equal(ChipDrawer.StartingCount, loaded.Chips.GetCount(chip)));
    }

    private Workshop SaveAndLoad() => SaveGameMapper.RestoreWorkshop(
        SaveGameSerializer.FromJson(SaveGameSerializer.ToJson(SaveGameMapper.Capture(_workshop, 1, 0, []))), PriceList.Default());

    [Fact]
    public void DadsJournal_KnowsWhatEveryChipNeeds()
    {
        var pages = File.ReadAllText("journal.json");
        Assert.All(Enum.GetValues<BoardChip>(), chip => Assert.Contains($"{chip}: {BoardRepair.PrintedVolts(chip)}", pages));
    }
}
