using Godot;
using RepairGame.Core.Town;

/// <summary>Sune's umbrella shop in the alley. The interesting things are under the counter.</summary>
public partial class SuneView : RoomView
{
    private const float DoorX = 330f;
    private const float CounterX = 690f;
    private const float SuneX = 800f;

    private UsedPhonePanel _sunePanel = null!;

    protected override float MinX => DoorX;
    protected override float MaxX => CounterX;
    protected override float StartX => DoorX;

    protected override string Hint => Weather.IsRainy(Session.DayNumber)
        ? "It's raining, and Sune has sold three umbrellas. He looks shaken."
        : "It smells of rubber and old electronics.";

    protected override void BuildMood() => AddChild(new RoomMood(new Rect2(260, 80, 640, 480)));

    protected override void BuildInteractions()
    {
        _sunePanel = AddPanel(new UsedPhonePanel
        {
            Position = new Vector2(96, 88),
            Title = "Under Sune's counter",
            EmptyText = "\"That's all for tonight. Umbrella?\"",
            GetOffers = () => Session.Day.SuneOffers
        });

        AddInteraction("Leave", DoorX, () => Session.ChangeScene(GameSession.TownScene, GameSession.FromAlley));
        AddInteraction(SuneShop.OwnerName, CounterX, Talk);
    }

    private void Talk()
    {
        if (Session.FindTownDialogue(SuneShop.OwnerName) is { } dialogue)
            Open(dialogue, ShowPhones);
        else if (KnowsAboutPhones)
            ShowPhones();
        else
            Session.Say("Sune is counting umbrellas, very loudly. The conversation seems to be over.");
    }

    private static bool KnowsAboutPhones => Session.SeenDialogues.Contains(SuneShop.MeetingDialogue);

    // To everybody else he only sells umbrellas.
    private void ShowPhones()
    {
        if (KnowsAboutPhones)
            _sunePanel.Open();
    }

    protected override void BuildRoom()
    {
        ArtStyle.AddRoom(this, "rooms/sune");

        AddChild(new CharacterSprite(SuneShop.OwnerName, inTown: false)
        {
            // He stands on a box, or he wouldn't be seen behind the counter.
            Position = new Vector2(SuneX, FloorY - 46),

            // Turned towards the customer.
            Scale = new Vector2(-1, 1)
        });

        ArtStyle.AddPicture(this, "rooms/sune_counter", new Rect2(702, 400, 144, 120));
    }
}
