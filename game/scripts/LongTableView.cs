using System.Linq;
using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>One evening in the shop, with the counter pushed aside and a long table in its place.</summary>
public partial class LongTableView : PlaceView
{
    private const float IngaX = 716f;
    private const float FirstGuestX = 130f;
    private const float GuestSpacing = 66f;
    private const float TableLeft = 100f;
    private const float TableRight = 684f;
    private const float TableTop = 268f;

    protected override string Hint => LongTable.IsDone(Session.SeenDialogues) ? "Nobody wants to go home. Stay as long as you like."
        : LongTable.HasGreetedEverybody(Session.SeenDialogues) ? "Inga is waving at you."
        : "They came. Go around and say hello.";
    protected override TownPlace Place => TownPlace.Home;
    protected override float DoorX => 52f;
    protected override float MaxX => 744f;

    // The table takes most of the floor, so the player walks in front of it.
    protected override float FloorY => 344f;

    protected override void BuildBackground()
    {
        var room = ShopView.CreateRoom(Session.Workshop.Upgrades.ShopStage);
        room.IsNight = true;
        AddChild(room);
    }

    protected override void BuildPlace()
    {
        // Everybody stands behind the table, turned towards each other in pairs.
        var guests = LongTable.Guests(Session.SeenDialogues);
        for (var i = 0; i < guests.Count; i++)
            AddPerson(guests[i], FirstGuestX + i * GuestSpacing, 304, facesLeft: i % 2 == 1);

        AddPerson(IngaStory.CustomerName, IngaX, 320, facesLeft: true);
        BuildTable();

        if (Session.Workshop.Golfen.HasMovedIn)
            AddChild(ParkView.CreateCat(Session.Workshop.Golfen, "sitting", new Vector2(84, 318)));
        if (Session.Workshop.Balder.HasMovedIn)
            AddChild(ParkView.CreateCat(Session.Workshop.Balder, "sitting", new Vector2(36, 326)));
    }

    protected override void BuildInteractions()
    {
        AddInteraction("Go home", DoorX, GoHome);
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

        for (var x = TableLeft + 30; x < TableRight; x += 132)
            table.Wood(x, TableTop + 10, 10, 40, "#68402b").Wood(x + 40, TableTop + 10, 10, 40, "#68402b");
        table.Wood(TableLeft, TableTop, TableRight - TableLeft, 14, "#a66e43");

        // Lamp, radio, toaster, robot and phones.
        const float top = TableTop;
        table.Box(142, top - 26, 6, 26, "#a67c09").Box(130, top - 42, 30, 18, "#ffe08a").Rect(132, top - 40, 26, 4, "#fff4c4");
        table.Wood(192, top - 26, 48, 26, "#875535").Inset(198, top - 20, 20, 14, "#4a3025").Rect(224, top - 18, 10, 2, "#f0c878").Box(224, top - 12, 8, 8, "#e8dcc8");
        table.Phone(262, top - 6, 22, 8, "#373636", "#6296c4").Phone(292, top - 6, 22, 8, "#797979", "#305e8a");
        table.Box(340, top - 22, 40, 22, "#b8b2b2").Rect(346, top - 24, 28, 4, "#373636").Rect(378, top - 14, 6, 4, "#373636");
        table.Box(432, top - 22, 18, 16, "#6296c4").Box(435, top - 34, 12, 12, "#9c9fa0").Rect(438, top - 30, 2, 2, "#a00a0a").Rect(442, top - 30, 2, 2, "#a00a0a")
            .Rect(424, top - 20, 8, 4, "#9c9fa0").Rect(450, top - 20, 8, 4, "#9c9fa0").Rect(450, top - 12, 8, 4, "#a67c09").Rect(436, top - 6, 10, 6, "#9c9fa0");
        table.Box(506, top - 10, 60, 10, "#e8dcc8");
        for (var x = 510; x < 562; x += 16)
            table.Box(x, top - 18, 14, 10, "#c08a58");
        table.Box(604, top - 22, 44, 22, "#a0432f").Rect(608, top - 18, 36, 2, "#e6bd5a").Rect(600, top - 24, 52, 4, "#c94a3a");

        // The warm light in the middle of it all.
        AddLight(145, 0.5f);
        AddLight(390, 0.9f);
        AddLight(620, 0.6f);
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
