using Godot;
using RepairGame.Core.Story;

/// <summary>The shelf above the bookcase in the flat, with everything that can't be bought. Each thing is 10 pixels wide.</summary>
public partial class KeepsakeShelf : Node2D
{
    /// <summary>Where the player stands to look at it.</summary>
    public const float StandAt = 162f;

    private const float Left = 128f;
    private const float Top = 122f;
    private const int PerShelf = 14;
    private const float BetweenShelves = 34f;

    public override void _Ready()
    {
        var things = GameSession.Instance.Workshop.Keepsakes;
        if (things.Count == 0)
            return;

        var shelf = new PixelCanvas();
        AddChild(shelf);
        for (var i = 0; i < things.Count; i++)
        {
            // Another shelf when the first one is full.
            var (row, column) = (i / PerShelf, i % PerShelf);
            if (column == 0)
                shelf.Wood(Left - 6, Top - row * BetweenShelves, 176, 8, "#7a4a44");
            DrawThing(shelf, things[i], Left + column * 12, Top - row * BetweenShelves);
        }
    }

    /// <summary>What it says when the player looks at the shelf.</summary>
    public static string Describe()
    {
        var text = "";
        foreach (var id in GameSession.Instance.Workshop.Keepsakes)
        {
            var thing = Keepsakes.Get(id);
            text += $"{(text == "" ? "" : "\n\n")}{thing.Name}. {thing.Text}";
        }

        return text;
    }

    // y is where it stands.
    private static void DrawThing(PixelCanvas c, string id, float x, float y)
    {
        switch (id)
        {
            case "football":
                c.Blob(x + 5, y - 5, 5, 5, "#f0ece4").Rect(x + 4, y - 6, 4, 4, "#2a2430");
                break;
            case "buzzer":
                c.Box(x, y - 6, 10, 6, "#5d5d5d").Rect(x + 2, y - 10, 6, 4, "#d2412f");
                break;
            case "whistle":
                c.Box(x, y - 8, 10, 8, "#e6bd5a").Rect(x + 6, y - 6, 2, 2, "#2a2430");
                break;
            case "wrong_song":
                c.Box(x, y - 8, 10, 8, "#373636").Rect(x + 2, y - 5, 2, 2, "#e8dcc8").Rect(x + 6, y - 5, 2, 2, "#e8dcc8");
                break;
            case "songbook":
                c.Box(x, y - 18, 8, 18, "#a0432f").Rect(x + 2, y - 14, 4, 2, "#e6bd5a");
                break;
            case "library_card" or "recipe" or "front_page" or "cake_sign":
                c.Box(x, y - 16, 10, 16, id == "cake_sign" ? "#8a5638" : "#f0e2c2").Rect(x + 2, y - 12, 6, 2, "#8a7a6a").Rect(x + 2, y - 8, 4, 2, "#8a7a6a");
                break;
            case "pumpkin_seeds":
                c.Box(x, y - 14, 10, 14, "#a8c8d8").Rect(x + 2, y - 8, 6, 6, "#f0e2c2").Rect(x + 4, y - 6, 2, 2, "#c89868").Rect(x, y - 16, 10, 4, "#d07a3a");
                break;
            case "novel":
                c.Box(x, y - 18, 10, 18, "#3c5a78").Rect(x + 2, y - 14, 6, 2, "#f0e2c2").Rect(x + 4, y - 10, 4, 6, "#e6bd5a");
                break;
            case "small_robot":
                c.Box(x, y - 10, 10, 10, "#9a9aae").Box(x, y - 18, 10, 8, "#b8b8c8").Rect(x + 2, y - 15, 2, 2, "#4ad0e8").Rect(x + 6, y - 15, 2, 2, "#4ad0e8")
                    .Rect(x + 4, y - 22, 2, 4, "#d2412f");
                break;
            case "chess_piece":
                c.Box(x, y - 4, 10, 4, "#e8e0d0").Box(x + 2, y - 14, 6, 12, "#f4ecdc").Rect(x + 1, y - 18, 2, 4, "#f4ecdc").Rect(x + 4, y - 20, 2, 6, "#f4ecdc").Rect(x + 7, y - 18, 2, 4, "#f4ecdc");
                break;
            case "first_shoe":
                c.Box(x, y - 10, 6, 10, "#e88aa0").Box(x, y - 6, 10, 6, "#e88aa0").Rect(x + 2, y - 2, 8, 2, "#f4ecdc").Rect(x + 4, y - 8, 2, 2, "#f4ecdc");
                break;
            case "lost_letter":
                c.Box(x, y - 12, 10, 12, "#e8d8b0").Rect(x + 2, y - 9, 2, 2, "#8a7a58").Rect(x + 4, y - 7, 2, 2, "#8a7a58").Rect(x + 6, y - 9, 2, 2, "#8a7a58").Rect(x + 6, y - 4, 2, 2, "#c8483e");
                break;
            case "old_tape":
                c.Box(x, y - 10, 10, 10, "#4a3a50").Rect(x + 2, y - 8, 6, 2, "#e8dcc8").Rect(x + 2, y - 5, 2, 2, "#e8dcc8").Rect(x + 6, y - 5, 2, 2, "#e8dcc8");
                break;
            case "town_plaque":
                c.Box(x, y - 14, 10, 14, "#d0a04c").Rect(x + 2, y - 11, 6, 2, "#7a5a28").Rect(x + 2, y - 7, 6, 2, "#7a5a28").Rect(x + 2, y - 4, 4, 2, "#7a5a28");
                break;
            default:
                // A frame with a picture in it.
                var (sky, ground) = id switch
                {
                    "lake_postcard" => ("#8fc4e8", "#3b6e9e"),
                    "far_postcard" => ("#f4b890", "#c8d0e0"),
                    "drawing" => ("#fff4c4", "#7fae68"),
                    "year_photo" => ("#6a6c9e", "#eef2fa"),
                    "youth_sign" => ("#3b6e9e", "#e8d27a"),
                    _ => ("#e0a458", "#e8b890")
                };
                c.Box(x, y - 20, 10, 20, "#bb8350").Rect(x + 2, y - 18, 6, 8, sky).Rect(x + 2, y - 10, 6, 8, ground);
                break;
        }
    }
}
