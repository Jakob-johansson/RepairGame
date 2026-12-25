using Godot;
using RepairGame.Core.Story;

/// <summary>The shelf above the bookcase in the flat, with everything that can't be bought. Each thing is 10 pixels wide.</summary>
public partial class KeepsakeShelf : Node2D
{
    /// <summary>Where the player stands to look at it.</summary>
    public const float StandAt = 162f;

    private const float Left = 128f;
    private const float Top = 122f;

    public override void _Ready()
    {
        var things = GameSession.Instance.Workshop.Keepsakes;
        if (things.Count == 0)
            return;

        var shelf = new PixelCanvas();
        AddChild(shelf);
        shelf.Wood(Left - 6, Top, 176, 8, "#7a4a44");
        for (var i = 0; i < things.Count; i++)
            DrawThing(shelf, things[i], Left + i * 12, Top);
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
            default:
                // A frame with a picture in it.
                var (sky, ground) = id switch
                {
                    "lake_postcard" => ("#8fc4e8", "#3b6e9e"),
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
