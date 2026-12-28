using RepairGame.Core.Devices;
using RepairGame.Core.Economy;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Town;

/// <summary>
/// The small jobs out in town: somebody in the street about every other day, and a new note on the board every other day.
/// What comes follows from the day number, so only what the player has said yes to is saved.
/// </summary>
public static class TownRequests
{
    public const int StreetFromDay = 3;
    public const int NotesFromDay = 4;

    /// <summary>How long a note hangs before somebody else has helped them.</summary>
    public const int DaysPerNote = 2;

    public const int DaysToFinish = 3;
    public const int MostAtOnce = 3;

    /// <summary>On top of what the repair costs at the counter, because the player does the walking.</summary>
    public const int WalkingPay = 60;

    public const int FinderPay = 150;
    public const int FinderReputation = 2;

    private const double StreetChance = 0.5;

    public static IReadOnlyList<TownRequest> All { get; } =
    [
        // --- In the street ---
        new("street_bus", RequestKind.Street, "",
            "Excuse me! You're the one who fixes phones, right? My ticket is in this one, and it won't start.",
            "It starts! I've been walking for days. I have very good legs now.",
            MeetingPlace.Mailbox, MeetingPlace.Mailbox, ComponentType.Battery),
        new("street_pocket", RequestKind.Street, "",
            "You look like somebody with a small screwdriver. Mine doesn't charge. There was a biscuit in the same pocket.",
            "So it was the biscuit. I'll tell the biscuit.",
            MeetingPlace.Cafe, MeetingPlace.Mailbox, ComponentType.ChargingPort, FaultType.Dirty),
        new("street_curb", RequestKind.Street, "",
            "Did you see that? Right on the curb! It's still warm. Can you do something about the glass?",
            "I can see my own face again! Oh. Well. That's not your fault.",
            MeetingPlace.Park, MeetingPlace.Mailbox, ComponentType.Screen),
        new("street_shy", RequestKind.Street, "",
            "I walked past your shop four times, and then you had closed. It dies in the middle of every sentence, it just",
            "It lasted all the way here. And I walked slowly.",
            MeetingPlace.Park, MeetingPlace.Mailbox, ComponentType.Battery),
        new("street_choir", RequestKind.Street, "",
            "The cable falls out as soon as anybody sings. And I'm in a choir!",
            "It stays in! I tried with a high C. I'm sorry if you heard it.",
            MeetingPlace.Cafe, MeetingPlace.Mailbox, ComponentType.ChargingPort),
        new("street_work", RequestKind.Street, "",
            "I'm never free when you're open. Can you take it with you? I'm at the bar after work, every day. For the peanuts.",
            "Right on time. Have a peanut.",
            MeetingPlace.Bar, MeetingPlace.Mailbox, ComponentType.Screen),
        new("street_rain", RequestKind.Street, "",
            "It was in my back pocket when I sat down in the fountain. Don't ask. Now it only works when it wants to.",
            "Dry and working. More than I can say about my trousers that day.",
            MeetingPlace.Mailbox, MeetingPlace.Mailbox, ComponentType.Battery, FaultType.Corroded),
        new("street_market", RequestKind.Street, "",
            "I'm on my way to the square, and my phone just gave up. I had a list in it. I'm going to come home with nothing but leeks.",
            "The list! Milk, bread, and \"NOT leeks\". Oh no.",
            MeetingPlace.Market, MeetingPlace.Mailbox, ComponentType.Battery),
        new("street_sand", RequestKind.Street, "",
            "My niece buried it by the lake and drew a map. The map was wrong. It doesn't charge any more.",
            "She wants to bury it again. I said yes, but only with your phone number on it.",
            MeetingPlace.Park, MeetingPlace.Mailbox, ComponentType.ChargingPort, FaultType.Dirty),
        new("street_queue", RequestKind.Street, "",
            "There is always a queue at your place! I'm not complaining. Yes, I am. Can you look at the screen?",
            "No queue at all out here. You should work outdoors.",
            MeetingPlace.Cafe, MeetingPlace.Mailbox, ComponentType.Screen),

        // --- On the board ---
        new("note_cafe", RequestKind.Note, "Phone asleep",
            "It won't wake up, and neither do I without coffee. You'll find me in the cafe.",
            "We're both awake! This calls for another coffee.",
            MeetingPlace.Cafe, MeetingPlace.Cafe, ComponentType.Battery),
        new("note_ducks", RequestKind.Note, "Screen against duck",
            "The duck won. I'm by the lake, and so is the duck. Come alone.",
            "Hide it before the duck sees. It's not over.",
            MeetingPlace.Park, MeetingPlace.Park, ComponentType.Screen),
        new("note_no_time", RequestKind.Note, "Quiet since Monday",
            "My phone is dead and nobody has called for days. It's lovely, but I have a job. I pass the mailbox twice a day.",
            "Forty-one missed calls. Can you make it dead again?",
            MeetingPlace.Mailbox, MeetingPlace.Mailbox, ComponentType.Battery),
        new("note_grandson", RequestKind.Note, "It won't take the plug",
            "My grandson says it's full of lint. My grandson is six. I sit by the lake in the mornings and the evenings.",
            "So it was lint. He is going to be unbearable.",
            MeetingPlace.Park, MeetingPlace.Park, ComponentType.ChargingPort, FaultType.Dirty),
        new("note_bar", RequestKind.Note, "Dropped in a beer",
            "It was a good beer, too. Evenings at the bar, the table that smells of phone.",
            "It smells better than before. So does the table.",
            MeetingPlace.Bar, MeetingPlace.Bar, ComponentType.ChargingPort, FaultType.Corroded),
        new("note_square", RequestKind.Note, "Cracked, but proud",
            "I have cut two fingers on my own phone. I'm on the square, with plasters.",
            "Smooth as ice! I keep touching it. I'll stop now.",
            MeetingPlace.Market, MeetingPlace.Market, ComponentType.Screen),
        new("note_letters", RequestKind.Note, "Letters are too slow",
            "I'm writing this by hand, so you can see that it's serious. The cable does nothing. Come to the mailbox, then find me in the cafe.",
            "I wrote you a letter to say thank you. It comes on Thursday.",
            MeetingPlace.Cafe, MeetingPlace.Mailbox, ComponentType.ChargingPort),
        new("note_two_percent", RequestKind.Note, "Two percent",
            "It has two percent all day, and then none. I'm reading this note to you from memory. In the cafe, by the wall with the socket.",
            "A hundred percent! I didn't know it had that number.",
            MeetingPlace.Mailbox, MeetingPlace.Cafe, ComponentType.Battery),

        // --- Lost ---
        new("lost_lake", RequestKind.Lost, "Lost by the lake",
            "My phone, somewhere along the path. I had both hands full of bread. I'm waiting in the cafe, and I'm not feeding anybody.",
            "You found it! It has forty new pictures of a duck, from below.",
            MeetingPlace.Cafe, MeetingPlace.Park),
        new("lost_street", RequestKind.Lost, "Lost on Main Street",
            "It fell out of my jacket between the bus stop and the park gate. I've gone to the lake to calm down.",
            "That's the one! I walked past it twice, didn't I? Don't say it.",
            MeetingPlace.Park, MeetingPlace.Mailbox),
        new("lost_square", RequestKind.Lost, "Lost on the square",
            "I put it down to choose a tomato. It was a very good tomato. I'll be at the mailbox until I dare to go home.",
            "My phone! I still have the tomato. Do you want it?",
            MeetingPlace.Mailbox, MeetingPlace.Market),
        new("lost_dog", RequestKind.Lost, "Buried by a dog",
            "Not my dog. My phone, though. Somewhere by the lake, where the ground looks guilty. I'm on the square with my own shovel.",
            "There are teeth marks on it. I think it suits me.",
            MeetingPlace.Market, MeetingPlace.Park)
    ];

    public static TownRequest? Find(string id) => All.FirstOrDefault(r => r.Id == id);

    /// <summary>The first day is certain, so the player finds out that there is something to go out for.</summary>
    public static bool HasStreetDay(int dayNumber) =>
        dayNumber == StreetFromDay || dayNumber > StreetFromDay && Dice(dayNumber, 1).NextDouble() < StreetChance;

    /// <summary>The first day of the note that hangs on the board today, or 0 before there are any.</summary>
    public static int NoteStartsOn(int dayNumber) =>
        dayNumber < NotesFromDay ? 0 : dayNumber - (dayNumber - NotesFromDay) % DaysPerNote;

    internal static TownOffer? CreateStreetOffer(Workshop workshop, PriceList prices, int dayNumber, IReadOnlySet<string> busy) =>
        HasStreetDay(dayNumber)
            ? Create(workshop, prices, dayNumber, Dice(dayNumber, 2), busy, r => r.Kind == RequestKind.Street) : null;

    internal static TownOffer? CreateNote(Workshop workshop, PriceList prices, int dayNumber, IReadOnlySet<string> busy) =>
        NoteStartsOn(dayNumber) is > 0 and var start && workshop.LastNoteDay < start
            ? Create(workshop, prices, start, Dice(start, 3), busy, r => r.Kind != RequestKind.Street) : null;

    // Not the same request again until everything that fits has been asked once.
    private static TownOffer? Create(
        Workshop workshop, PriceList prices, int dayNumber, Random random, IReadOnlySet<string> busy, Func<TownRequest, bool> isRightKind)
    {
        // Shuffled first and sorted out afterwards, so a note stays the same note when something else changes overnight.
        var requests = Shuffled(All, random)
            .Where(r => isRightKind(r) && r.FirstDay <= dayNumber && workshop.TownJobs.All(j => j.Request != r)
                && (r.Part is not { } part || RepairServices.IsOffered(part, dayNumber, workshop)))
            .ToList();
        var request = requests.FirstOrDefault(r => !workshop.CompletedRequests.Contains(r.Id)) ?? requests.FirstOrDefault();
        var person = Shuffled(Passersby.Names, random).FirstOrDefault(n => !busy.Contains(n));
        var offered = RepairServices.OfferedModels(workshop);
        var model = Shuffled(DeviceCatalog.All, random).First(m => m.Category == DeviceCategory.Phone && offered.Contains(m));

        return request is null || person is null ? null
            : new TownOffer(request, person, model, PayFor(request, model, prices, workshop.PriceMultiplier));
    }

    private static T[] Shuffled<T>(IReadOnlyList<T> all, Random random)
    {
        var list = all.ToArray();
        random.Shuffle(list);
        return list;
    }

    private static int PayFor(TownRequest request, DeviceModel model, PriceList prices, double priceMultiplier)
    {
        if (request.Part is not { } part)
            return FinderPay;

        var price = request.Fault == FaultType.Dirty ? prices.QuickFixPrice
            : prices.GetRepairPrice(model, part) * (request.Fault == FaultType.Corroded ? RepairJobGenerator.MoisturePrice : 1);
        return (int)Math.Round((price * priceMultiplier + WalkingPay) / 10) * 10;
    }

    internal static TownJob Accept(TownOffer offer, int dayNumber)
    {
        var request = offer.Request;
        var device = request.Part is { } part ? Device.CreateWithFault(offer.Model, part, request.Fault) : Device.CreateWorking(offer.Model);
        return new TownJob(request, dayNumber + DaysToFinish, CreateJob(request, offer.Person, device, offer.Pay),
            isPickedUp: request.Kind == RequestKind.Street);
    }

    /// <summary>Never a quick fix, because nobody is waiting at the counter.</summary>
    internal static RepairJob CreateJob(TownRequest request, string person, Device device, int pay) =>
        RepairJob.Restore(person, request.Text, device, pay, isRescue: false, isQuickFix: false, request.Part,
            isTricky: request.Part is not null && request.Fault != FaultType.Broken);

    // The same number every time the player comes out on the same day.
    private static Random Dice(int dayNumber, int use) => new(dayNumber * 10 + use);
}
