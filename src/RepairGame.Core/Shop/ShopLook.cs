namespace RepairGame.Core.Shop;

public enum DecorKind
{
    Wall,
    Rug,
    Sign,
    Poster
}

/// <summary>A place in the shop where something can be changed.</summary>
public enum DecorSpot
{
    Wall,
    Rug,
    Sign,
    PosterByTheSign,
    PosterByTheStorage
}

/// <param name="Color">What a wall or a rug is painted in, or the letters of a sign.</param>
public sealed record DecorItem(string Id, DecorKind Kind, string Name, int Cost, string? Color = null);

/// <summary>Paint, rugs, signs and posters for the shop. They don't earn anything.</summary>
public static class DecorCatalog
{
    public static IReadOnlyList<DecorItem> All { get; } =
    [
        new("sage", DecorKind.Wall, "Garden sage", 350, "#adc09a"),
        new("sky", DecorKind.Wall, "Monday sky", 350, "#9dbcd4"),
        new("butter", DecorKind.Wall, "Butter", 350, "#e8d294"),
        new("rose", DecorKind.Wall, "Old rose", 350, "#dea09c"),
        new("lavender", DecorKind.Wall, "Lavender", 350, "#b9a8d0"),
        new("brick", DecorKind.Wall, "Flowerpot", 350, "#cc825e"),
        new("midnight", DecorKind.Wall, "Midnight", 600, "#5c6a96"),

        new("moss", DecorKind.Rug, "Moss", 450, "#5a7a48"),
        new("sea", DecorKind.Rug, "Deep sea", 450, "#3a6478"),
        new("plum", DecorKind.Rug, "Plum", 450, "#74447c"),
        new("mustard", DecorKind.Rug, "Mustard", 450, "#b8863a"),
        new("coal", DecorKind.Rug, "Coal", 450, "#4a4652"),

        new("wood", DecorKind.Sign, "Carved wood", 700, "#ffd595"),
        new("enamel", DecorKind.Sign, "White enamel", 900, "#34508a"),
        new("chalk", DecorKind.Sign, "Chalkboard", 500, "#eef0e6"),
        new("neon-pink", DecorKind.Sign, "Pink neon", 1800, "#ff9ac0"),
        new("neon-blue", DecorKind.Sign, "Blue neon", 1800, "#8fe0ff"),
        new("neon-green", DecorKind.Sign, "Green neon", 1800, "#a8f0a0"),

        new("cats", DecorKind.Poster, "The bosses", 150),
        new("catfish", DecorKind.Poster, "Cat Fish", 150),
        new("blueprint", DecorKind.Poster, "Inside a phone", 200),
        new("map", DecorKind.Poster, "Map of the town", 200),
        new("band", DecorKind.Poster, "Short Circuits", 150),
        new("coffee", DecorKind.Poster, "Coffee first", 150),
        new("rocket", DecorKind.Poster, "To the moon", 200),
        new("lighthouse", DecorKind.Poster, "Lighthouse", 200)
    ];

    public static DecorItem? Find(string? id) => All.FirstOrDefault(i => i.Id == id);
    public static IEnumerable<DecorItem> For(DecorSpot spot) => All.Where(i => i.Kind == KindOf(spot));

    public static DecorKind KindOf(DecorSpot spot) => spot switch
    {
        DecorSpot.Wall => DecorKind.Wall,
        DecorSpot.Rug => DecorKind.Rug,
        DecorSpot.Sign => DecorKind.Sign,
        _ => DecorKind.Poster
    };
}

/// <summary>What the player has made of the shop. Everything that is bought can be put up and taken down for free.</summary>
public class ShopLook
{
    public const string DefaultName = "PHONE REPAIRS";
    public const int MaxNameLength = 14;

    private readonly HashSet<string> _owned = new();
    private readonly Dictionary<DecorSpot, string> _used = new();

    public IReadOnlyCollection<string> Owned => _owned;
    public IReadOnlyDictionary<DecorSpot, string> Used => _used;

    /// <summary>What it says on the sign, in the shop and above the door.</summary>
    public string Name { get; private set; } = DefaultName;
    public bool HasOwnName => Name != DefaultName;

    public bool Has(DecorItem item) => _owned.Contains(item.Id);

    /// <summary>Null when it looks like the builders left it.</summary>
    public DecorItem? Get(DecorSpot spot) => DecorCatalog.Find(_used.GetValueOrDefault(spot));

    internal void Add(DecorItem item) => _owned.Add(item.Id);

    /// <summary>Null takes it down again.</summary>
    public void Use(DecorSpot spot, DecorItem? item)
    {
        if (item is null)
        {
            _used.Remove(spot);
            return;
        }

        if (!Has(item) || item.Kind != DecorCatalog.KindOf(spot))
            throw new InvalidOperationException($"{item.Name} can't be used there.");
        _used[spot] = item.Id;
    }

    /// <summary>An empty name gives the old one back.</summary>
    public void Rename(string name)
    {
        name = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Name = name.Length == 0 ? DefaultName : name[..Math.Min(name.Length, MaxNameLength)].TrimEnd();
    }

    /// <summary>The same look with one thing changed, for seeing it before buying it.</summary>
    public ShopLook With(DecorSpot spot, DecorItem? item)
    {
        var look = new ShopLook();
        look._owned.UnionWith(_owned);
        foreach (var (place, id) in _used)
            look._used[place] = id;
        look.Name = Name;
        if (item is not null)
            look.Add(item);
        look.Use(spot, item);
        return look;
    }
}
