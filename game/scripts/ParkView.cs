using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>The path along the lake. There is nothing to earn here, and that is the point.</summary>
public partial class ParkView : PlaceView
{
    private const float BenchX = 576f;
    private const float GolfenX = 720f;
    private const float BalderX = 432f;
    private const float WalkerX = 960f;

    // The boards and legs of the bench in the picture. They are drawn again in front of whoever sits there.
    private static readonly Rect2[] BenchParts =
        [new(246, 184, 84, 7), new(246, 193, 84, 7), new(242, 202, 92, 6), new(250, 182, 5, 38), new(322, 182, 5, 38)];

    private readonly List<Cat> _cats = [];
    private Node2D _sitting = null!;

    private static string Picture => SeasonLook.PictureName(TownHours.IsEvening(Session.Day) ? "town/park_evening" : "town/park_day");
    protected override string Hint => _cats.Count switch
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
    protected override float FloorY => 520f;
    protected override string Ground => SeasonLook.Ground("grass");

    // Somebody out for a walk, on the days they do that.
    private static string? Walker =>
        Townspeople.FindAt(TownPlace.Park, Session.DayNumber, TownHours.IsEvening(Session.Day));

    protected override Node2D Pose => _sitting;

    protected override void BuildBackground() => ArtStyle.AddPicture(this, Picture, new Rect2(0, 80, 1152, 568));

    protected override void BuildPlace()
    {
        BuildSitting();

        if (Walker is { } walker)
            AddPerson(walker, WalkerX, FloorY, facesLeft: true);

        foreach (var cat in new[] { Session.Workshop.Golfen, Session.Workshop.Balder }.Where(c => c.IsInPark(Session.Day)))
        {
            _cats.Add(cat);
            AddChild(CreateCat(cat, "sitting", new Vector2(XOf(cat), FloorY + 6)));
        }
    }

    protected override void BuildInteractions()
    {
        AddInteraction("Main Street", DoorX, () => GoToTown(GameSession.FromPark));
        AddInteraction("Bench", BenchX, SitDown);
        AddInteraction("Sign", 800, () => Session.Say("\"Please don't feed the ducks. They have started to bring friends.\""));

        if (Walker is { } walker)
            AddInteraction(walker, WalkerX - 30, () => TalkOr(walker, $"{walker} is looking at the water. You look too."));

        // Golfen is reached from the bench, and Balder from the other side of it.
        foreach (var cat in _cats)
            AddInteraction(cat.Visits == 0 ? "The cat" : cat.Name, XOf(cat) + (cat == Session.Workshop.Golfen ? -40 : 40), () => PetCat(cat));
    }

    private static float XOf(Cat cat) => cat == Session.Workshop.Golfen ? GolfenX : BalderX;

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
            _sitting.AddChild(ArtStyle.CreatePicture(
                new AtlasTexture { Atlas = back.Atlas, Region = region with { Size = new Vector2(region.Size.X, 47) } },
                new Vector2(BenchX - region.Size.X, 372)));

        if (ArtStyle.Find(Picture) is not { } picture)
            return;

        foreach (var part in BenchParts)
            _sitting.AddChild(ArtStyle.CreatePicture(
                new AtlasTexture { Atlas = picture, Region = part }, part.Position * PixelCanvas.Pixel + new Vector2(0, 80)));
    }

    /// <summary>A cat with its paws at <paramref name="position"/>. The pose is sitting or sleeping.</summary>
    public static Node2D CreateCat(Cat who, string pose, Vector2 position)
    {
        var cat = new Node2D { Position = position };
        cat.AddChild(new PixelCanvas().Ellipse(0, -1, 18, 4, new Color(0, 0, 0, 0.28f)));

        if (ArtStyle.Find($"characters/{who.Name.ToLowerInvariant()}_{pose}") is { } texture)
        {
            var corner = new Vector2(-texture.GetWidth(), -texture.GetHeight() * PixelCanvas.Pixel);
            cat.AddChild(ArtStyle.CreatePicture(texture, corner));
        }
        else
        {
            cat.AddChild(new PixelCanvas().Box(-14, -20, 28, 20, "#8a7a6c").Box(6, -32, 16, 16, "#8a7a6c"));
        }

        return cat;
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
