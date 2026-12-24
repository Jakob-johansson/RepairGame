using Godot;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>The path along the lake. There is nothing to earn here, and that is the point.</summary>
public partial class ParkView : PlaceView
{
    private const float BenchX = 576f;
    private const float CatX = 720f;
    private const float WalkerX = 960f;

    // The boards and legs of the bench in the picture. They are drawn again in front of whoever sits there.
    private static readonly Rect2[] BenchParts =
        [new(246, 184, 84, 7), new(246, 193, 84, 7), new(242, 202, 92, 6), new(250, 182, 5, 38), new(322, 182, 5, 38)];

    private Node2D? _cat;
    private Node2D _sitting = null!;

    protected override string Picture => TownHours.IsEvening(Session.Day) ? "town/park_evening" : "town/park_day";
    protected override string Hint => _cat is null ? "The path along the lake. Take your time." : "Somebody small is sitting by the bench.";
    protected override TownPlace Place => TownPlace.Park;
    protected override float DoorX => 110f;
    protected override float MinX => 60f;
    protected override float MaxX => 1090f;
    protected override bool IsIndoors => false;

    // Somebody out for a walk, on the days they do that.
    private static string? Walker =>
        Townspeople.FindAt(TownPlace.Park, Session.DayNumber, TownHours.IsEvening(Session.Day));

    protected override Node2D Pose => _sitting;

    protected override void BuildPlace()
    {
        BuildSitting();

        if (Walker is { } walker)
            AddPerson(walker, WalkerX, facesLeft: true);

        if (!Session.Workshop.Biscuit.IsInPark(Session.Day))
            return;

        _cat = CreateCat("biscuit_sitting", new Vector2(CatX, FloorY + 6));
        AddChild(_cat);
    }

    protected override void BuildInteractions()
    {
        AddInteraction("Main Street", DoorX, () => GoToTown(GameSession.FromPark));
        AddInteraction("Bench", BenchX, SitDown);
        AddInteraction("Sign", 800, () => Session.Message =
            "\"Please don't feed the ducks. They have started to bring friends.\"");

        if (Walker is { } walker)
            AddInteraction(walker, WalkerX - 30, () => Talk(walker, () => Session.Message = $"{walker} is looking at the water. You look too."));

        if (_cat is not null)
            AddInteraction("The cat", CatX - 40, PetCat);
    }

    private void SitDown()
    {
        _sitting.Visible = true;
        Session.Message = Park.ThoughtOnTheBench(Session.DayNumber);
    }

    // Seen from behind, looking out over the water: head and shoulders, with the bench in front.
    private void BuildSitting()
    {
        _sitting = new Node2D { Visible = false };
        AddChild(_sitting);

        if (CharacterArt.ForTown(CharacterLook.Player, Facing.Up)[0] is AtlasTexture { Region: var region } back)
            _sitting.AddChild(ArtStyle.CreatePicture(
                new AtlasTexture { Atlas = back.Atlas, Region = region with { Size = new Vector2(region.Size.X, 47) } },
                new Vector2(BenchX - region.Size.X, 372)));

        if (ArtStyle.FindInAnyStyle(Picture) is not { } picture)
            return;

        foreach (var part in BenchParts)
            _sitting.AddChild(ArtStyle.CreatePicture(
                new AtlasTexture { Atlas = picture, Region = part }, part.Position * PixelCanvas.Pixel + new Vector2(0, 80)));
    }

    /// <summary>Biscuit, with his paws at <paramref name="position"/>.</summary>
    public static Node2D CreateCat(string name, Vector2 position)
    {
        var cat = new Node2D { Position = position };
        cat.AddChild(new PixelCanvas().Ellipse(0, -1, 18, 4, new Color(0, 0, 0, 0.28f)));

        if (ArtStyle.FindInAnyStyle($"characters/{name}") is { } texture)
        {
            var corner = new Vector2(-texture.GetWidth(), -texture.GetHeight() * PixelCanvas.Pixel);
            cat.AddChild(ArtStyle.CreatePicture(texture, corner));
        }
        else
        {
            cat.AddChild(new PixelCanvas().Box(-14, -20, 28, 20, "#ece6ee").Box(6, -32, 16, 16, "#ece6ee"));
        }

        return cat;
    }

    private static void PetCat()
    {
        var cat = Session.Workshop.Biscuit;

        if (!cat.CanPet(Session.DayNumber))
        {
            Session.Message = "He has had enough for today. He looks away, but he doesn't leave.";
            return;
        }

        cat.Pet(Session.DayNumber);
        Session.Sounds.Play("purr");
        Session.Message = cat.Visits switch
        {
            1 => "A white cat with grey patches. The collar says \"Biscuit\". He lets you pet him, exactly twice.",
            2 => "Biscuit remembers you! He leans on your leg and leaves half of his fur there.",
            _ => "Biscuit gets up, stretches, and starts walking towards the shop. It seems you have a cat now."
        };
    }
}
