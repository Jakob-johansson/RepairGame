using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Dialogues;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>Main Street seen from above. Open in the morning and in the evening, and time stands still here.</summary>
public partial class TownView : Node2D
{
    private const float SpotRange = 56f;
    private const float WorldWidth = 1800f;
    private const float WorldHeight = 1000f;
    private const float FrontY = 400f;       // where the houses meet the pavement
    private const float RoadTop = 470f;
    private const float RoadBottom = 620f;
    private const float FenceY = 730f;

    private static readonly Vector2 ShopDoor = new(195, 428);
    private static readonly Vector2 AlleyDoor = new(600, 238);
    private static readonly Vector2 IngasBench = new(860, 668);

    /// <summary>A place where the player can press E.</summary>
    private sealed record Spot(string Name, Vector2 Position, Action Run);

    private readonly List<Spot> _spots = new();

    private Node2D _sorted = null!;
    private TownPlayer _player = null!;
    private Label _prompt = null!;
    private GameHud _hud = null!;
    private DialogueBox _dialogueBox = null!;
    private NoticePanel _noticePanel = null!;

    private static GameSession Session => GameSession.Instance;
    private static bool IsEvening => TownHours.IsEvening(Session.Day);

    public override void _Ready()
    {
        BuildGround();
        BuildHouses();
        BuildWalls();

        // With Y-sort, whoever stands further down the screen is drawn in front.
        _sorted = new Node2D { YSortEnabled = true };
        AddChild(_sorted);
        BuildStreetThings();

        _player = new TownPlayer
        {
            Position = Session.ArrivalPoint == GameSession.FromAlley ? AlleyDoor : ShopDoor
        };
        _sorted.AddChild(_player);

        BuildCamera();
        BuildLight();
        BuildHud();
        BuildSpots();
        _hud.Refresh(BuildHint());
    }

    public override void _PhysicsProcess(double delta)
    {
        var canWalk = !_dialogueBox.Visible && !_noticePanel.Visible && !Session.IsTransitioning;
        var direction = canWalk ? Input.GetVector("move_left", "move_right", "move_up", "move_down") : Vector2.Zero;
        _player.Walk(direction, delta);

        var spot = canWalk ? NearestSpot() : null;
        _prompt.Text = spot is null ? "" : $"[E] {spot.Name}";
        _prompt.Position = _player.Position + new Vector2(-150, -100);
        _hud.Refresh(BuildHint());
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Session.IsTransitioning)
            return;

        if (@event.IsActionPressed("interact"))
        {
            if (_noticePanel.Visible)
                _noticePanel.Visible = false;
            else
                NearestSpot()?.Run();

            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("cancel"))
        {
            _noticePanel.Visible = false;
            GetViewport().SetInputAsHandled();
        }
    }

    private Spot? NearestSpot() => _spots
        .Where(s => s.Position.DistanceTo(_player.Position) <= SpotRange)
        .MinBy(s => s.Position.DistanceTo(_player.Position));

    // --- What you can do here ---

    private void BuildSpots()
    {
        _spots.Add(new Spot("Your shop", ShopDoor, EnterShop));
        _spots.Add(new Spot("Notice board", new Vector2(475, 428), () => _noticePanel.Open(Session.DayNumber)));
        _spots.Add(new Spot("Sune's Umbrellas", AlleyDoor, EnterSuneShop));

        // Places for later. They are here from the start, so the town feels bigger than it is.
        AddClosedPlace("Cafe", new Vector2(880, 428), "\"Opening soon!\" Judging by the dust, soon is a flexible word.");
        AddClosedPlace("Market hall", new Vector2(1320, 428), "The shutters are down. Somewhere inside, a radio is still on.");
        AddClosedPlace("Park gate", new Vector2(1250, 706), "Closed while they fix the fountain. You can hear it dripping.");
        AddClosedPlace("Roadworks", new Vector2(1670, 560), "The road is closed. The rest of the town will have to wait.");

        if (IngaStory.IsInTown(Session.Day, Session.Workshop, Session.SeenDialogues))
            _spots.Add(new Spot(IngaStory.CustomerName, IngasBench + new Vector2(0, 26), TalkToInga));
    }

    private void AddClosedPlace(string name, Vector2 position, string message) =>
        _spots.Add(new Spot(name, position, () => Session.Message = message));

    private void EnterShop()
    {
        Session.Message = "";
        Session.ChangeScene(GameSession.ShopScene, GameSession.FromTown);
    }

    private void EnterSuneShop()
    {
        if (SuneShop.IsOpen(Session.Day))
        {
            Session.Message = "";
            Session.ChangeScene(GameSession.SuneScene, GameSession.FromTown);
            return;
        }

        Session.Message = $"Locked. A note on the door says: {SuneShop.DescribeOpenDays()}, evenings only.";
    }

    private void TalkToInga()
    {
        var dialogue = Session.FindTownDialogue(IngaStory.CustomerName);

        if (dialogue is null)
            Session.Message = "Inga is busy with the sparrows. Come back tomorrow for more gossip.";
        else
            _dialogueBox.Open(dialogue);
    }

    private static string BuildHint() => IsEvening
        ? "The shop is closed for the day. Look around, then go home through the shop and sleep."
        : "A quiet morning. The shop opens when you do, so take your time.";

    // --- Building the scene ---

    private void BuildGround()
    {
        var ground = new PixelCanvas();
        AddChild(ground);

        ground.Rect(-200, -200, WorldWidth + 400, WorldHeight + 400, "#5f8f55");

        // Tufts of grass. A fixed seed puts them in the same places every time.
        var random = new Random(7);
        for (var i = 0; i < 260; i++)
        {
            var (x, y) = (random.Next(0, 450) * 4, random.Next(0, 250) * 4);
            ground.Rect(x, y, 2, 6, "#7fae68").Rect(x + 4, y - 2, 2, 8, "#7fae68").Rect(x + 8, y + 2, 2, 4, "#4c7a43");
        }

        Paving(ground, 520, 120, 160, FrontY - 120, "#76706c");
        Paving(ground, 0, FrontY, WorldWidth, RoadTop - FrontY, "#b3a899");
        Paving(ground, 0, RoadBottom, WorldWidth, FenceY - RoadBottom, "#b3a899");

        ground.Rect(0, RoadTop, WorldWidth, RoadBottom - RoadTop, "#5d5a5e");
        ground.Rect(0, RoadTop, WorldWidth, 8, "#8f877c").Rect(0, RoadTop + 8, WorldWidth, 4, "#47454a");
        ground.Rect(0, RoadBottom - 8, WorldWidth, 8, "#8f877c");
        for (var i = 0; i < 160; i++)
            ground.Rect(random.Next(0, 450) * 4, random.Next(122, 150) * 4, 6, 2, "#6f6b6e");
        for (var x = 24; x < WorldWidth; x += 96)
            ground.Rect(x, 540, 48, 4, "#d8cda8");
    }

    private static void Paving(PixelCanvas canvas, float x, float y, float width, float height, string color)
    {
        var seam = new Color(color).Darkened(0.3f);
        var light = new Color(color).Lightened(0.14f);
        canvas.Rect(x, y, width, height, color);

        var row = 0;
        for (var lineY = y; lineY < y + height; lineY += 24, row++)
        {
            canvas.Rect(x, lineY, width, 2, seam).Rect(x, lineY + 2, width, 2, light);
            for (var lineX = x + row % 2 * 24; lineX < x + width; lineX += 48)
            {
                var stone = Mathf.Min(24, y + height - lineY);
                canvas.Rect(lineX, lineY, 2, stone, seam).Rect(lineX + 2, lineY + 2, 2, stone - 2, light);
            }
        }
    }

    private void BuildHouses()
    {
        foreach (var x in new[] { 60, 1620, 1730 })
            AddChild(TownArt.Create("tree", new Vector2(x, 380), TownArt.Tree));

        AddChild(TownArt.Create("sune_shop", new Vector2(600, 210), TownArt.SuneShop));
        AddChild(TownArt.Create("repair_shop", new Vector2(330, FrontY), TownArt.RepairShop));
        AddChild(TownArt.Create("cafe", new Vector2(880, FrontY), TownArt.Cafe));
        AddChild(TownArt.Create("market_hall", new Vector2(1320, FrontY), TownArt.Market));
        AddChild(TownArt.Create("notice_board", new Vector2(475, FrontY + 4), TownArt.NoticeBoard));

        AddSign("Phone Repairs", new Vector2(330, 262));
        AddSign("Umbrellas", new Vector2(600, 112));
        AddSign("Cafe", new Vector2(880, 252));
        AddSign("Market Hall", new Vector2(1320, 238));

        // The park behind the fence.
        AddChild(TownArt.Create("fountain", new Vector2(1250, 900), TownArt.Fountain));
        foreach (var (x, y) in new[] { (110, 860), (330, 940), (560, 850), (790, 930), (1010, 860), (1480, 870), (1690, 940) })
            AddChild(TownArt.Create("tree", new Vector2(x, y), TownArt.Tree));

        var fence = new PixelCanvas();
        AddChild(fence);
        for (var x = 0; x < WorldWidth; x += 24)
            if (x is < 1200 or > 1284)
                fence.Box(x, FenceY - 24, 10, 42, "#e8dcc8");
        fence.Rect(0, FenceY - 12, 1200, 6, "#d2c7b0").Rect(1300, FenceY - 12, WorldWidth - 1300, 6, "#d2c7b0");
        fence.Box(1200, FenceY - 44, 100, 60, "#3d4248");
        for (var x = 1212; x < 1292; x += 16)
            fence.Rect(x, FenceY - 36, 8, 44, "#737b84");
    }

    private void AddSign(string text, Vector2 center)
    {
        var width = text.Length * 14 + 28;
        var board = new PixelCanvas { Position = center };
        board.Wood(-width / 2, -18, width, 36, "#68402b");
        AddChild(board);

        var label = UiFactory.CreateLabel(text);
        label.Size = new Vector2(width, 36);
        label.Position = center - label.Size / 2;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.AddThemeColorOverride("font_color", new Color("#f5dfb0"));
        AddChild(label);
    }

    private void BuildStreetThings()
    {
        foreach (var x in new[] { 110, 700, 1100, 1580 })
            _sorted.AddChild(TownArt.Create("lamp", new Vector2(x, 462), TownArt.Lamp));

        _sorted.AddChild(TownArt.Create("road_block", new Vector2(1720, 615), TownArt.RoadBlock));
        _sorted.AddChild(TownArt.Create("road_block", new Vector2(20, 615), TownArt.RoadBlock));
        _sorted.AddChild(TownArt.Create("bench", IngasBench, TownArt.Bench));

        if (IngaStory.IsInTown(Session.Day, Session.Workshop, Session.SeenDialogues))
            _sorted.AddChild(new CharacterSprite(CharacterLook.For(IngaStory.CustomerName), inTown: true)
            {
                Position = IngasBench + new Vector2(-28, 2)
            });
    }

    // Invisible walls. Turn on Debug > Visible Collision Shapes in Godot to see them.
    private void BuildWalls()
    {
        var walls = new StaticBody2D();
        AddChild(walls);

        void Block(float left, float top, float right, float bottom) => walls.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(right - left, bottom - top) },
            Position = new Vector2((left + right) / 2, (top + bottom) / 2)
        });

        Block(0, 0, 520, FrontY + 6);                  // the repair shop
        Block(520, 0, 680, 216);                       // Sune's shop, at the end of the alley
        Block(680, 0, WorldWidth, FrontY + 6);         // the cafe and the market hall
        Block(0, FenceY - 10, WorldWidth, FenceY + 40);
        Block(-40, 0, 44, WorldHeight);
        Block(1700, 0, WorldWidth, WorldHeight);
        Block(IngasBench.X - 60, IngasBench.Y - 28, IngasBench.X + 60, IngasBench.Y + 2);

        foreach (var x in new[] { 110, 700, 1100, 1580 })
            Block(x - 8, 452, x + 8, 464);
    }

    private void BuildCamera()
    {
        // The limits leave room for the dark bars of the HUD at the top and the bottom.
        _player.AddChild(new Camera2D
        {
            LimitLeft = 0,
            LimitRight = (int)WorldWidth,
            LimitTop = -80,
            LimitBottom = (int)WorldHeight - 20 + 88,
            PositionSmoothingEnabled = true,
            PositionSmoothingSpeed = 8f
        });
    }

    private void BuildLight()
    {
        // CanvasModulate tints the whole world, but not the HUD, which is on a layer of its own.
        AddChild(new CanvasModulate { Color = new Color(IsEvening ? "#6a6c9e" : "#fff3e2") });

        if (!IsEvening)
            return;

        foreach (var x in new[] { 110, 700, 1100, 1580 })
            AddGlow(new Vector2(x, 340), 2.2f, 0.9f);

        AddGlow(new Vector2(340, 345), 1.7f, 0.9f);

        if (SuneShop.IsOpen(Session.Day))
            AddGlow(new Vector2(600, 190), 1.6f, 0.9f);
    }

    private void AddGlow(Vector2 position, float scale, float energy)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, Colors.Black);

        AddChild(new PointLight2D
        {
            Position = position,
            Color = new Color("#ffc06a"),
            Energy = energy,
            TextureScale = scale,
            Texture = new GradientTexture2D
            {
                Gradient = gradient,
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(1f, 0.5f),
                Width = 256,
                Height = 256
            }
        });
    }

    private void BuildHud()
    {
        // The prompt floats above everything in the street, and isn't darkened by the evening.
        var promptLayer = new CanvasLayer { Layer = 0, FollowViewportEnabled = true };
        AddChild(promptLayer);
        _prompt = UiFactory.CreateLabel();
        _prompt.Size = new Vector2(300, 32);
        _prompt.HorizontalAlignment = HorizontalAlignment.Center;
        UiFactory.AddOutline(_prompt);
        promptLayer.AddChild(_prompt);

        _hud = new GameHud { HasBars = true };
        AddChild(_hud);

        _noticePanel = new NoticePanel { Position = new Vector2(276, 90) };
        _hud.AddChild(_noticePanel);

        _dialogueBox = new DialogueBox();
        _hud.AddChild(_dialogueBox);
    }
}
