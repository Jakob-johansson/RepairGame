using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>The path along the lake. There is nothing to earn here, and that is the point.</summary>
public partial class ParkView : PlaceView
{
    private const float BenchX = 540f;
    private const float WalkerX = 884f;
    private const float BoatX = 634f;

    private static bool HasBoat => TownProjects.IsBuilt(Session.Workshop, TownProjects.Boat);

    // In pixels of the picture, see bench() in tools/modern_art/lake.py. The boards are drawn again in front of whoever sits there.
    private static readonly Rect2[] BenchParts = [new(254, 186, 72, 6), new(254, 193, 72, 6), new(254, 200, 72, 6), new(252, 209, 76, 5)];
    private const int SittingFeet = 224;

    private const float DogX = 996f;
    private const float DogOwnerX = 1048f;
    private const float DogY = 520f;
    private const float CatY = 544f;

    // On the free grass between the gate and the first cat, and where somebody could drop a phone.
    private static readonly float[] WaitingAt = [250, 180, 316];
    private static readonly float[] LostAt = [460, 846, 944];

    private readonly List<TownJobPerson> _waiting = [];
    private readonly Dictionary<TownJob, Node2D> _lost = [];
    private Node2D _sitting = null!;

    private static string Picture => SeasonLook.PictureName(TownHours.IsEvening(Session.Day) ? "town/park_evening" : "town/park_day");
    protected override string Hint => new[] { Session.Workshop.Golfen, Session.Workshop.Balder }.Count(c => c.IsInPark(Session.Day)) switch
    {
        0 => "The path along the lake. Take your time.",
        1 => "Somebody small is sitting by the bench.",
        _ => "Two small somebodies are sitting by the bench."
    };
    protected override TownPlace Place => TownPlace.Park;
    protected override float DoorX => 110f;
    protected override float MinX => 60f;
    protected override float MaxX => 1090f;
    protected override bool IsIndoors => false;
    protected override float FloorY => 536f;
    protected override string Ground => SeasonLook.Ground("stone");

    // Somebody out for a walk, on the days they do that.
    private static string? Walker => YearEnd.IsLastEvening(Session.Day) ? null :
        Townspeople.FindAt(TownPlace.Park, Session.DayNumber, TownHours.IsEvening(Session.Day));

    private static string? DogOwner => Passersby.WithDog(Session.DayNumber, TownHours.IsEvening(Session.Day), Session.Day.BusyInTown());

    protected override Node2D Pose => _sitting;

    protected override void BuildBackground() => ArtStyle.AddPicture(this, Picture, new Rect2(0, 80, 1152, 568));

    protected override void BuildPlace()
    {
        if (HasBoat)
            AddChild(TownArt.Create("rowboat", new Vector2(BoatX, 446)));
        BuildSitting();

        if (Walker is { } walker)
            AddPerson(walker, WalkerX, DogY, facesLeft: true);

        if (DogOwner is { } owner)
        {
            AddPerson(owner, DogOwnerX, DogY - 4, facesLeft: true);
            AddChild(TownArt.Create("park_dog", new Vector2(DogX, DogY)));
        }

        foreach (var (job, x) in Session.Day.WaitingAt(MeetingPlace.Park).Zip(WaitingAt))
            _waiting.Add(AddJobPerson(job, new Vector2(x, DogY), isSitting: false, facesLeft: false));
        foreach (var job in Session.Day.LostAt(MeetingPlace.Park))
        {
            _lost[job] = new LostPhone(job.Model.Id) { Position = new Vector2(LostAt[job.DueDay % LostAt.Length], FloorY + 8) };
            AddChild(_lost[job]);
        }
    }

    protected override void BuildInteractions()
    {
        AddInteraction("Main Street", DoorX, () => GoToTown(GameSession.FromPark));
        AddInteraction("Bench", BenchX, SitDown);
        if (HasBoat)
            AddInteraction("The boat", BoatX, RowOut);
        AddInteraction("Sign", 802, () => Session.Say("\"Please don't feed the ducks. They have started to bring friends.\""));

        if (Walker is { } walker)
            AddInteraction(walker, WalkerX - 30, () => TalkOr(walker, $"{walker} is looking at the water. You look too."));

        if (DogOwner is { } owner)
        {
            AddInteraction(owner, DogOwnerX, () => SmallTalk(owner, $"{owner} is looking at the water. You look too."));
            AddInteraction("The dog", DogX - 20, () => Session.Say(Session.DayNumber % 2 == 0
                ? $"It leans on your leg with all its weight. {owner} says it does that to everybody. The dog says it doesn't."
                : $"A tail that could sweep the whole path. {owner} had other plans for the walk, but you can see who decides."));
        }

        foreach (var person in _waiting)
            AddJobTalk(person);
        foreach (var (job, phone) in _lost)
            AddInteraction("Something glitters", phone.Position.X, () => Find(job, phone));

        AddCats(CatPlace.Park, new Vector2(DoorX, CatY),
        [
            CatSpotAt(720, Session.Workshop.Golfen), CatSpotAt(660, Session.Workshop.Golfen), CatSpotAt(600, Session.Workshop.Golfen),
            CatSpotAt(384, Session.Workshop.Balder), CatSpotAt(420, Session.Workshop.Balder)
        ], sayHello: true, pet: PetCat);
    }

    private static CatSpot CatSpotAt(float x, Cat cat) => new(new Vector2(x, CatY), x, Only: cat);

    private void Find(TownJob job, Node2D phone)
    {
        TownJobPanel.Find(job);
        phone.QueueFree();
        RemoveInteraction("Something glitters");
    }

    private void RowOut()
    {
        if (Session.Dialogues.FindById(TownProjects.Get(TownProjects.Boat).Dialogue, Session.SeenDialogues) is { } dialogue)
            Open(dialogue);
        else
            Session.Say(TownHours.IsEvening(Session.Day)
                ? "You row out until you can't hear the street. Then you turn around, because you miss it."
                : "One circle, like always. The ducks have started to use you as a clock.");
    }

    private void SitDown()
    {
        _sitting.Visible = true;
        Session.Say(Park.ThoughtOnTheBench(Session.DayNumber));
    }

    // Seen from behind, looking out over the water: head and shoulders, with the bench in front.
    private void BuildSitting()
    {
        _sitting = new Node2D { Visible = false };
        AddChild(_sitting);

        if (CharacterArt.Frames(CharacterArt.Player, Facing.Up)[0] is AtlasTexture { Region: var region } back)
            _sitting.AddChild(ArtStyle.CreatePicture(back, new Vector2(BenchX - region.Size.X, 80 + (SittingFeet - region.Size.Y) * PixelCanvas.Pixel)));

        if (ArtStyle.Find(Picture) is not { } picture)
            return;

        foreach (var part in BenchParts)
            _sitting.AddChild(ArtStyle.CreatePicture(
                new AtlasTexture { Atlas = picture, Region = part }, part.Position * PixelCanvas.Pixel + new Vector2(0, 80)));
    }

    private static void PetCat(Cat cat)
    {
        if (!cat.CanPet(Session.DayNumber))
        {
            Session.Say("That was enough for today. The cat looks away, but it doesn't leave.");
            return;
        }

        cat.Pet(Session.DayNumber);
        Session.Sounds.Play("purr");
        var isGolfen = cat == Session.Workshop.Golfen;
        var hasOther = (isGolfen ? Session.Workshop.Balder : Session.Workshop.Golfen).HasMovedIn;
        Session.Say(cat.Visits switch
        {
            1 when isGolfen => "A spotted cat, brown and grey. The collar says \"Golfen\". You may pet it, exactly twice.",
            1 => "A cat as black as a phone that won't turn on. The collar says \"Balder\". Two yellow eyes think about you.",
            2 when isGolfen => "Golfen remembers you! A long lean on your leg, and half of the fur stays there.",
            2 => "Balder remembers you! The black fur shows up on everything you own.",
            _ when hasOther => $"{cat.Name} walks towards the shop, as if it had always been the plan. It seems you have two cats now.",
            _ => $"{cat.Name} gets up, stretches, and starts walking towards the shop. It seems you have a cat now."
        });
    }
}
