using RepairGame.Core.Devices;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Story;

/// <summary>Something that can't be bought. It stands on the shelf in the flat.</summary>
public record Keepsake(string Id, string Name, string Text);

public static class Keepsakes
{
    public static IReadOnlyList<Keepsake> All { get; } =
    [
        new("thumb_photo", "A framed thumb", "From the Tuesday club. It's a good thumb."),
        new("football", "A signed football", "Eleven names. One of them is upside down."),
        new("buzzer", "Buzzer number four", "Ralf says it doesn't work. It does. At night."),
        new("cake_sign", "The cake sign", "\"RepairTech: chocolate, with a screw of orange peel.\""),
        new("whistle", "A lifeguard's whistle", "You have promised not to."),
        new("library_card", "Library card number 1", "No limit. No fines. No talking."),
        new("songbook", "The choir's songbook", "Page nine is your opening hours."),
        new("drawing", "A drawing from class 3B", "Six fingers, one cape. The likeness is there."),
        new("front_page", "Page four", "You, and a pumpkin. The pumpkin got the bigger picture."),
        new("lake_postcard", "A postcard from the lake", "\"We went back. Same bench. Thank you.\""),
        new("wrong_song", "A cassette", "\"The whole song this time. I practised.\""),
        new("recipe", "A recipe for bread", "In somebody else's handwriting. It works."),
        new("youth_sign", "The first sign", "\"Open Wednesdays. Bring something broken.\" Painted by three people at once."),
        new("year_photo", "Everybody, in the snow", "Taken on the last evening of the year. Someone blinked. It was Kevin."),
        new("pumpkin_seeds", "Nine seeds in a jar", "\"Somewhere secret. Don't tell me where.\""),
        new("novel", "A book by Fatima", "Page five: \"To the shop that got her through the door.\""),
        new("small_robot", "Bolt's little brother", "He only waves. But he means it."),
        new("far_postcard", "A postcard from an airport", "\"I'm not there yet. But I'm going.\" - Goran"),
        new("chess_piece", "A white queen", "She has been taken so many times that nobody owns her."),
        new("first_shoe", "A very small shoe", "Worn for one week. The other one lives with Oskar."),
        new("lost_letter", "The last letter", "\"My robot works again. He says hi.\" Thirty years late."),
        new("old_tape", "The tape from 1994", "It played for thirty years. It has earned some rest."),
        new("town_plaque", "A small brass sign", "\"Paid for by everybody.\" There is one spelling mistake, and nobody will say where.")
    ];

    public static Keepsake Get(string id) => All.Single(k => k.Id == id);
}

/// <summary>Something that was left on an old phone, and somebody who is still looking for it.</summary>
/// <param name="Found">What the player finds when the phone starts.</param>
public record PhoneMemory(string Id, string Owner, string Found, string Thanks, string? Keepsake = null);

/// <summary>About every tenth used phone still has somebody's life on it.</summary>
public static class PhoneMemories
{
    public const double Chance = 0.12;
    public const int ReputationBonus = 3;

    public static IReadOnlyList<PhoneMemory> All { get; } =
    [
        new("lake", "Sonja", "43 photos of the same bench by the lake, one every summer. Two people. In the last ones, one.",
            "Sonja looks at them for a long time. \"I thought they were gone. I'm going back this year.\"", "lake_postcard"),
        new("song", "Tariq", "A recording. Somebody sings half a song, laughs, and starts over. Eleven times.",
            "\"Oh no,\" says Tariq. \"You listened to it.\" He is already humming.", "wrong_song"),
        new("list", "Bengt", "One single note, called \"Bread\". It ends with \"and call Bengt when it's done\".",
            "\"That's my mother's,\" says Bengt. \"She always called. Even when it wasn't done.\"", "recipe"),
        new("calendar", "Ellen", "A calendar with one thing in it, on the third of every month: \"Beat Ellen at chess\".",
            "\"He never did,\" says Ellen, very pleased. \"He tried for six years. I'll tell him you said hi.\""),
        new("messages", "Otto", "A message that was never sent. \"Otto, you were right about the boat.\"",
            "Otto reads it twice. Then he asks if he can borrow the door to walk out of. \"I knew it,\" he says outside, loudly."),
        new("steps", "Maja", "A step counter. 31 204 steps in one night, and a photo of a sunrise.",
            "\"The night I decided to stay here,\" says Maja. \"I walked around the lake until I was sure.\"")
    ];

    /// <summary>Nobody writes notes on a console, or on a watch.</summary>
    internal static bool CanHave(DeviceModel model) => model.Category is not (DeviceCategory.Console or DeviceCategory.Watch);

    public static PhoneMemory? Find(string? id) => All.FirstOrDefault(m => m.Id == id);

    /// <summary>The first one that nobody has found yet, or null.</summary>
    internal static PhoneMemory? Next(Workshop workshop) =>
        All.FirstOrDefault(m => !workshop.FoundMemories.Contains(m.Id) && workshop.OwnPhones.All(p => p.MemoryId != m.Id));
}
