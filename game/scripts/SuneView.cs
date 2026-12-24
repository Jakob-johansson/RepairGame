using Godot;
using RepairGame.Core.Town;

/// <summary>Sune's umbrella shop in the alley. The interesting things are under the counter.</summary>
public partial class SuneView : Node2D
{
    private const float FloorY = 520f;
    private const float DoorX = 330f;
    private const float CounterX = 690f;
    private const float SuneX = 800f;

    private PlayerCharacter _player = null!;
    private GameHud _hud = null!;
    private DialogueBox _dialogueBox = null!;
    private UsedPhonePanel _sunePanel = null!;
    private Interaction[] _interactions = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        BuildRoom();

        _player = new PlayerCharacter { Position = new Vector2(DoorX, FloorY) };
        AddChild(_player);
        AddChild(new RoomMood(new Rect2(260, 80, 640, 480)));

        _hud = new GameHud();
        AddChild(_hud);

        _sunePanel = new UsedPhonePanel
        {
            Position = new Vector2(96, 88),
            Title = "Under Sune's counter",
            EmptyText = "\"That's all for tonight. Umbrella?\"",
            GetOffers = () => Session.Day.SuneOffers
        };
        _hud.AddChild(_sunePanel);

        _dialogueBox = new DialogueBox { AtTop = true };
        _hud.AddChild(_dialogueBox);

        _interactions = new[]
        {
            new Interaction("Leave", DoorX, () => Session.ChangeScene(GameSession.TownScene, GameSession.FromAlley)),
            new Interaction(SuneShop.OwnerName, CounterX, Talk)
        };
    }

    public override void _Process(double delta)
    {
        if (_dialogueBox.Visible || _sunePanel.Visible || Session.IsTransitioning)
        {
            _player.StandStill();
            _player.SetPrompt("");
        }
        else
        {
            _player.Walk(Input.GetAxis("move_left", "move_right"), (float)delta, DoorX, CounterX);

            var nearest = Interaction.Nearest(_interactions, _player.Position.X);
            _player.SetPrompt(nearest is null ? "" : $"[E] {nearest.Name}");
        }

        _hud.Refresh(Weather.IsRainy(Session.DayNumber)
            ? "It's raining, and Sune has sold three umbrellas. He looks shaken."
            : "It smells of rubber and old electronics.");
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Session.IsTransitioning)
            return;

        if (_sunePanel.Visible)
        {
            if (!@event.IsActionPressed("interact") && !@event.IsActionPressed("cancel"))
                return;

            _sunePanel.Visible = false;
            GetViewport().SetInputAsHandled();
            return;
        }

        if (!@event.IsActionPressed("interact"))
            return;

        Interaction.Nearest(_interactions, _player.Position.X)?.Run();
        GetViewport().SetInputAsHandled();
    }

    private void Talk()
    {
        if (Session.FindTownDialogue(SuneShop.OwnerName) is { } dialogue)
            _dialogueBox.Open(dialogue, ShowPhones);
        else if (KnowsAboutPhones)
            ShowPhones();
        else
            Session.Message = "Sune is counting umbrellas, very loudly. The conversation seems to be over.";
    }

    private static bool KnowsAboutPhones => Session.SeenDialogues.Contains(SuneShop.MeetingDialogue);

    // To everybody else he only sells umbrellas.
    private void ShowPhones()
    {
        if (KnowsAboutPhones)
            _sunePanel.Open();
    }

    private void BuildRoom()
    {
        var hasPicture = ArtStyle.TryAddPicture(this, "rooms/sune", new Vector2(0, 80));
        if (!hasPicture)
            DrawRoom();

        AddChild(new CharacterSprite(CharacterLook.For(SuneShop.OwnerName), inTown: false)
        {
            // He stands on a box, or he wouldn't be seen behind the counter.
            Position = new Vector2(SuneX, FloorY - ArtStyle.Pick(36, 46)),

            // Turned towards the customer.
            Scale = new Vector2(-1, 1)
        });

        if (hasPicture && ArtStyle.TryAddPicture(this, "rooms/sune_counter", new Vector2(702, 400)))
            return;

        var counter = new PixelCanvas();
        AddChild(counter);
        counter.Wood(716, 444, 116, 76, "#875535").Wood(708, 436, 132, 16, "#a66e43");
        counter.Inset(728, 466, 92, 44, "#875535");
        counter.Box(730, 408, 30, 30, "#797979").Inset(736, 414, 18, 8, "#1f4a3c");
    }

    private void DrawRoom()
    {
        var room = new PixelCanvas();
        AddChild(room);

        room.Wall(260, 80, 640, 440, "#6b7d72", "#68402b");
        room.Floor(260, 520, 640, 40, "#875535");
        room.Door(290, 340, 80, 180, "#3f5f50");

        // Umbrellas on hooks. All of them black.
        room.Rect(420, 200, 320, 8, "#2a201a");
        for (var x = 436; x < 730; x += 48)
            room.Rect(x, 208, 4, 18, "#9c9fa0").Box(x - 8, 224, 20, 60, "#373636").Box(x - 6, 280, 16, 26, "#373636")
                .Box(x - 4, 302, 12, 18, "#373636").Rect(x + 2, 228, 2, 76, "#5d5d5d").Rect(x, 318, 4, 10, "#9c9fa0");

        // Boxes that have nothing to do with umbrellas.
        room.Carton(830, 460, 62, 60).Carton(838, 414, 50, 48).Phone(852, 392, 14, 24, "#373636", "#305e8a");
        room.BarePatch(774, 180, 100, 90).Lamp(720, 96, 520);
    }
}
