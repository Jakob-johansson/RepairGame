using System.Linq;
using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>One evening in the shop, with the counter pushed aside and a long table in its place.</summary>
public partial class LongTableView : PlaceView
{
    private const float IngaX = 1000f;
    private const float FirstGuestX = 215f;
    private const float GuestSpacing = 82f;
    private const float TableLeft = 190f;
    private const float TableRight = 940f;
    private const float TableTop = 474f;

    protected override string Picture => "rooms/shop_0";
    protected override string Hint => LongTable.IsDone(Session.SeenDialogues) ? "Nobody wants to go home. Stay as long as you like."
        : LongTable.HasGreetedEverybody(Session.SeenDialogues) ? "Inga is waving at you."
        : "They came. Go around and say hello.";
    protected override TownPlace Place => TownPlace.Home;
    protected override float DoorX => 95f;
    protected override float MaxX => 1070f;

    protected override void BuildBackground()
    {
        ShopView.AddRoom(this, Session.Workshop.Upgrades.ShopStage);
        AddChild(new RoomWindow(new Vector2(200, 180), new Vector2(180, 128)) { IsNight = true });
    }

    protected override void BuildPlace()
    {
        // Everybody stands behind the table, turned towards each other in pairs.
        var guests = LongTable.Guests(Session.SeenDialogues);
        for (var i = 0; i < guests.Count; i++)
            AddPerson(guests[i], FirstGuestX + i * GuestSpacing, FloorY - 10, facesLeft: i % 2 == 1);

        AddPerson(IngaStory.CustomerName, IngaX, facesLeft: true);
        BuildTable();

        if (Session.Workshop.Golfen.HasMovedIn)
            AddChild(ParkView.CreateCat(Session.Workshop.Golfen, "sitting", new Vector2(150, FloorY + 6)));
        if (Session.Workshop.Balder.HasMovedIn)
            AddChild(ParkView.CreateCat(Session.Workshop.Balder, "sitting", new Vector2(196, FloorY + 6)));
    }

    protected override void BuildInteractions()
    {
        AddInteraction("Go home", 95, GoHome);
        AddInteraction(IngaStory.CustomerName, IngaX - 20, TalkToInga);

        var guests = LongTable.Guests(Session.SeenDialogues);
        for (var i = 0; i < guests.Count; i++)
        {
            var guest = guests[i];
            AddInteraction(guest, FirstGuestX + i * GuestSpacing, () =>
            {
                if (Session.Dialogues.FindById(LongTable.EveningDialogue(guest), Session.SeenDialogues) is { } dialogue)
                    Open(dialogue);
                else
                    Session.Say($"{guest} is busy, and holds up something that didn't work an hour ago.");
            });
        }
    }

    private void TalkToInga()
    {
        var seen = Session.SeenDialogues;

        if (!LongTable.HasGreetedEverybody(seen))
            Session.Say("\"Say hello to everybody first, dear. They came for you.\"");
        else if (Session.Dialogues.FindById(LongTable.ToastDialogue, seen) is { } toast)
            Open(toast, AnswerPhone);
        else if (!LongTable.IsDone(seen))
            AnswerPhone();
        else
            Session.Say("\"Listen,\" says Inga. \"He's humming.\"");
    }

    private void AnswerPhone()
    {
        Session.Sounds.Play("bell");
        if (Session.Dialogues.FindById(LongTable.CallDialogue, Session.SeenDialogues) is { } call)
            Open(call, FinishEvening);
    }

    private static void FinishEvening()
    {
        Session.RememberTalkingToDad();
        var thanks = LongTable.Finish(Session.Workshop, Session.SeenDialogues);
        Session.Sounds.Play("purr");
        Session.Announce($"The phone lies on the table all evening. Somebody has left a jar with {thanks.Tips} kr in it."
            + (thanks.Coffee ? " Emelie leaves a thermos for tomorrow." : "")
            + (thanks.Parts ? " Nilla forgets three batteries. On purpose." : ""));
    }

    private static void GoHome()
    {
        if (!LongTable.IsDone(Session.SeenDialogues))
        {
            Session.Say("Not now. The shop is full of people!");
            return;
        }

        Session.ChangeScene(GameSession.ApartmentScene, GameSession.FromShop);
    }

    // Dad's table: three old doors on trestles, and everything that people have carried here.
    private void BuildTable()
    {
        var table = new PixelCanvas();
        AddChild(table);

        for (var x = TableLeft + 30; x < TableRight; x += 170)
            table.Wood(x, TableTop + 10, 10, 40, "#68402b").Wood(x + 40, TableTop + 10, 10, 40, "#68402b");
        table.Wood(TableLeft, TableTop, TableRight - TableLeft, 14, "#a66e43");

        // Lamp, radio, toaster, robot and phones.
        const float top = TableTop;
        table.Box(250, top - 26, 6, 26, "#a67c09").Box(238, top - 42, 30, 18, "#ffe08a").Rect(240, top - 40, 26, 4, "#fff4c4");
        table.Wood(330, top - 26, 48, 26, "#875535").Inset(336, top - 20, 20, 14, "#4a3025").Rect(362, top - 18, 10, 2, "#f0c878").Box(362, top - 12, 8, 8, "#e8dcc8");
        table.Phone(420, top - 6, 22, 8, "#373636", "#6296c4").Phone(452, top - 6, 22, 8, "#797979", "#305e8a");
        table.Box(520, top - 22, 40, 22, "#b8b2b2").Rect(526, top - 24, 28, 4, "#373636").Rect(558, top - 14, 6, 4, "#373636");
        table.Box(622, top - 22, 18, 16, "#6296c4").Box(625, top - 34, 12, 12, "#9c9fa0").Rect(628, top - 30, 2, 2, "#a00a0a").Rect(632, top - 30, 2, 2, "#a00a0a")
            .Rect(614, top - 20, 8, 4, "#9c9fa0").Rect(640, top - 20, 8, 4, "#9c9fa0").Rect(640, top - 12, 8, 4, "#a67c09").Rect(626, top - 6, 10, 6, "#9c9fa0");
        table.Box(700, top - 10, 60, 10, "#e8dcc8");
        for (var x = 704; x < 756; x += 16)
            table.Box(x, top - 18, 14, 10, "#c08a58");
        table.Box(820, top - 22, 44, 22, "#a0432f").Rect(824, top - 18, 36, 2, "#e6bd5a").Rect(816, top - 24, 52, 4, "#c94a3a");

        // The warm light in the middle of it all.
        AddLight(250, 0.5f);
        AddLight(565, 0.9f);
        AddLight(860, 0.6f);
    }

    private void AddLight(float x, float strength)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, new Color(1, 1, 1));
        gradient.SetColor(1, new Color(0, 0, 0));
        AddChild(new Sprite2D
        {
            Position = new Vector2(x, TableTop - 30),
            Scale = new Vector2(1.6f, 0.9f),
            Modulate = new Color("#ffb060", 0.25f * strength),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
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
}
