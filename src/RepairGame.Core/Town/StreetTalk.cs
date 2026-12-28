using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Town;

/// <summary>
/// What people say when the player stops them in town: first about their own phone, then something that only they would say, and last
/// about the day, the weather or the place. It follows from the day number and what the shop has done, so nothing has to be saved.
/// </summary>
public static class StreetTalk
{
    /// <summary>How many days somebody goes on about their last visit to the shop.</summary>
    private const int RemembersFor = 10;

    /// <param name="IsEvening">Everybody has something new to say in the evening.</param>
    private sealed record Moment(int DayNumber, bool IsEvening);

    // What they have to say one by one, and it's the same if the player asks again after loading the game.
    internal static IReadOnlyList<string> Lines(string person, Workshop workshop, WorkDay day)
    {
        var now = new Moment(day.DayNumber, TownHours.IsEvening(day));
        return new[] { AboutTheShop(person, workshop, now), OwnWords(person, now), AboutTheDay(person, day.Event, now) }.OfType<string>().ToList();
    }

    // --- The shop ---

    private static string? AboutTheShop(string person, Workshop workshop, Moment now)
    {
        if (workshop.Customers.Find(person) is not { } card || now.DayNumber - card.LastDay > RemembersFor)
            return null;

        var part = card.Part is { } type ? type.Name() : "phone";
        var model = DeviceCatalog.Get(card.ModelId).Name;
        string[] lines = card.LastEnd switch
        {
            VisitEnd.NotReady => ["I'm not angry that it took so long. I just mention it to everybody I meet."],
            VisitEnd.TurnedAway => ["You couldn't help me last time. It's all right. The phone and I have agreed to wait."],
            VisitEnd.GaveUp => ["I'm sorry I left your queue. My feet decided."],
            _ when card.IsRegular && now.IsEvening => ["There you are! I was just telling somebody that you're my repair shop. Mine, I said."],
            VisitEnd.Helped => ["I found the settings all by myself yesterday! I haven't found my way out again."],
            VisitEnd.CleanJob =>
            [
                $"You went straight to the {part}. How did you know? No, don't tell me.",
                $"I can't even see that you've opened my {model}. It's like a magic trick."
            ],
            _ =>
            [
                $"The {part} still works! I've stopped holding my breath.",
                $"Not one complaint from my {model} since you had it. I listen every morning.",
                $"I told my whole family about the {part}. They were polite about it."
            ]
        };
        return lines[(NumberOf(person) + card.LastDay) % lines.Length];
    }

    // --- Themselves ---

    private static string? OwnWords(string person, Moment now) =>
        Own.TryGetValue(person, out var lines) ? lines[(now.DayNumber * 2 + (now.IsEvening ? 1 : 0) + NumberOf(person)) % lines.Length] : null;

    // --- The day ---

    /// <summary>No two people outside say the same thing, so some of them have nothing to add.</summary>
    private static string? AboutTheDay(string person, TownDay? town, Moment now)
    {
        var (day, isEvening) = now;
        if (Passersby.WithDog(day, isEvening) == person)
            return Dog[day % Dog.Length];
        if (PickIn(Passersby.InCafe(day, isEvening), Cafe) is { } cafe)
            return cafe;
        if (isEvening && PickIn(Passersby.InBar(day), Bar) is { } bar)
            return bar;

        var outside = Passersby.OnMainStreet(day, isEvening).Concat(Passersby.AtMarket(day, isEvening)).Concat(Townspeople.Names).ToList();
        return Subjects(town, now).ElementAtOrDefault(outside.IndexOf(person) is var place and >= 0 ? place : int.MaxValue);

        string? PickIn(IReadOnlyList<string> guests, string[] lines) =>
            guests.Contains(person) ? lines[(day + guests.ToList().IndexOf(person)) % lines.Length] : null;
    }

    // What everybody talks about comes first. The first two are the ones who stand and chat.
    private static IEnumerable<string> Subjects(TownDay? town, Moment now)
    {
        if (town is not null && Events.TryGetValue(town.Id, out var news))
            yield return news;

        var isRainy = Weather.IsRainy(now.DayNumber);
        string[] weather = isRainy
            ? [.. Rain]
            : [
                .. Weather.IsSnowy(now.DayNumber) ? Snow : [],
                .. ChristmasMarket.IsSeason(now.DayNumber) ? Christmas : [],
                .. Seasonal[Seasons.Of(now.DayNumber)],
                .. now.IsEvening ? Evening : Morning
              ];
        new Random(now.DayNumber * 2 + (now.IsEvening ? 1 : 0)).Shuffle(weather);
        foreach (var line in weather)
            yield return line;
    }

    // Always the same number for the same name. GetHashCode is a new one every time the game starts.
    private static int NumberOf(string person) => person.Sum(letter => letter);

    /// <summary>Everything without a hole in it, for the tests.</summary>
    internal static IEnumerable<string> All =>
        Own.Values.Concat(Seasonal.Values).Concat([Rain, Snow, Christmas, Morning, Evening, Cafe, Bar, Dog]).SelectMany(l => l).Concat(Events.Values);

    internal static readonly Dictionary<string, string[]> Own = new()
    {
        ["Oskar"] =
        [
            "I ran for the bus. It was a parked bus. I still missed it.",
            "I came out to buy one thing. I've bought four, and none of them is the thing.",
            "My wife says I walk too fast. I say she's far away.",
            "We lost on Sunday. But we lost less than last Sunday."
        ],
        ["Fatima"] =
        [
            "I listen to people on the bus. Don't worry, I change their names.",
            "What's a good word for somebody who looks innocent? No reason.",
            "That man has walked past the cafe four times. Either he's hungry, or it's a plot.",
            "I had a great first sentence this morning. Then I had breakfast."
        ],
        ["Hugo"] =
        [
            "That lamp post leans two degrees. Now you'll see it too. You're welcome.",
            "I always carry a tape measure. You'd be surprised how seldom anybody asks.",
            "It's four hundred and twelve steps from my door to yours. Four hundred and ten if I'm in a hurry.",
            "I built a shelf last night. It's level. I looked at it for an hour."
        ],
        ["Ellen"] =
        [
            "The street is a different colour every hour. Nobody else seems to be upset about it.",
            "I have eleven blues at home, and none of them is that one up there.",
            "I paint slowly. The pigeon left before I got to the feet.",
            "I think three moves ahead. Then I forget what I was going to buy."
        ],
        ["Goran"] =
        [
            "At my age you don't go for a walk. You inspect the town.",
            "I said good morning to a statue today. It was a man waiting for a taxi.",
            "My knee says rain. My other knee says it's nonsense.",
            "A good coat lasts for thirty years. This one is on its second thirty."
        ],
        ["Amina"] =
        [
            "Do you throw away small motors? If you do, can you throw them at me?",
            "I took the doorbell apart. Now it only rings when nobody is there.",
            "My teacher says that not everything needs wheels. I made a list of what does.",
            "What's inside a street lamp? I'm only asking. I'm not carrying a screwdriver."
        ],
        ["Nils"] =
        [
            "You didn't see me here. If you did see me, I was buying soap.",
            "That bush looks thirsty. I'll come back when nobody is watching.",
            "There's a very good worm by the park gate. Leave it where it is.",
            "People talk to their plants. Mine talk to me. We've agreed not to mention it."
        ],
        ["Maja"] =
        [
            "I held the door for somebody who was very far away. We both had to run.",
            "I'm fine! That's just how my face looks when it's thinking.",
            "I waved back at somebody who wasn't waving at me. I live somewhere else now.",
            "Today I'll walk without looking at my phone. I've met two lamp posts."
        ],
        ["Tariq"] =
        [
            "Listen to that wire. That's an F. Nobody appreciates it.",
            "I've got a song in my head, and it isn't even mine. I should charge it rent.",
            "Somebody whistled my tune back at me yesterday. They'd improved it.",
            "Your door bell and the mailbox together make a chord. Not a happy one."
        ],
        ["Sonja"] =
        [
            "I count the swallows every year. They count me too, I think.",
            "Sit down for a while when you can, dear. The street does very well without help.",
            "I brought two sandwiches. One is for whoever looks hungry. You look busy.",
            "The best part of a walk is when you've forgotten where you were going."
        ],
        ["Elliot"] =
        [
            "I'm not late. School is early.",
            "If I step on the lines, I lose. I've lost nine times since the bus stop.",
            "Do you get to keep the screws that are left over? That's what I'd want to know.",
            "I'm allowed to be out until it gets dark. It's never been this light."
        ],
        ["Ines"] =
        [
            "Forty houses, and nine dogs. Eight of them love me.",
            "I know everybody's street number. I'm bad at names. Hello, number two!",
            "I'm off today, and I've still checked every letter box on the way here.",
            "Nobody writes letters any more. But they do write on the parcels. 'Careful.' 'Please.'"
        ],
        ["Bengt"] =
        [
            "You look thin. I say that to everybody. It's good for the bread.",
            "You can hear when a loaf is done. You knock on it. Sometimes it answers.",
            "I got up at four. There's nobody to argue with at four.",
            "My sourdough is older than the bus stop, and has better manners."
        ],
        ["Linnea"] =
        [
            "I like this end of the street. It hums a little.",
            "I'm not lonely. I'm just listening.",
            "There's a gap between two houses where you can hear the lake. I won't say where.",
            "You don't have to say anything. That's what I like about you."
        ],
        ["Otto"] =
        [
            "Good day! I'm not lost. I'm looking at the town from another direction.",
            "Never trust a man who moves his bishop too early. Or his furniture.",
            "I was at sea once. For an afternoon. It leaves its marks.",
            "I've worn this jacket since before it was in fashion, and all the way through, and after."
        ]
    };

    private static readonly Dictionary<Season, string[]> Seasonal = new()
    {
        [Season.Spring] =
        [
            "Everything is dripping, and everybody is smiling. It's a little suspicious.",
            "I've taken off my scarf. I'm going to regret it.",
            "Did you see the first flowers? Somebody has already stepped on them.",
            "The sun is out! I washed one window. That's enough for this year.",
            "I've cleaned out my drawer. Nine chargers. I don't know what any of them is for.",
            "The birds started at half past three this morning. All of them."
        ],
        [Season.Summer] =
        [
            "There's sand in my shoes, and I haven't even been to the lake.",
            "It's too hot to think. I've been standing here since I had a plan.",
            "I bought an ice cream. That's all. I just wanted to tell somebody.",
            "Don't leave your phone in the sun. I say that, and mine is a pancake.",
            "Half of the town is at the lake. The other half is waiting for them to come home and complain.",
            "A wasp followed me all the way from the square. I think we're friends now."
        ],
        [Season.Autumn] =
        [
            "I've stepped on every dry leaf since the park. It's the best thing about autumn.",
            "It smells of wet leaves and somebody's soup.",
            "I found a glove. It isn't mine, but it fits. I'm looking for the other one.",
            "Now you can wear a big jumper and stop pretending.",
            "The wind took my hat, and brought it back. I've never seen that before.",
            "It gets dark so early now. I had my evening tea at three."
        ],
        [Season.Winter] =
        [
            "My phone went from forty percent to nothing between two houses. It's the cold, isn't it?",
            "I can't feel my nose. Is it still there?",
            "I slipped, but I did it with style. Nobody saw it, of course.",
            "You can't answer the phone with mittens. I've started to use my nose.",
            "Somebody has built a snowman outside the bus stop. He's waited longer than I have.",
            "The light in your window is nice, this time of the year."
        ]
    };

    private static readonly string[] Rain =
    [
        "I'm not wet. I'm very wet.",
        "I had an umbrella this morning. Now somebody else has one.",
        "It's only water. That's what I say to my shoes.",
        "Keep your phone inside your jacket. You know that, of course. I just learned it.",
        "It's going to stop any minute. I've said that since eight."
    ];

    private static readonly string[] Snow =
    [
        "It's snowing! I'm too old to shout about it. IT'S SNOWING!",
        "Listen how quiet it is. You can hear the snow think."
    ];

    private static readonly string[] Christmas =
    [
        "I've bought all my presents already. They're all for me.",
        "The market smells of burnt almonds. I've walked through it four times, by accident.",
        "If somebody asks, I was at home wrapping something."
    ];

    private static readonly string[] Morning =
    [
        "Good morning! Or is it? I haven't had my coffee, so I can't decide.",
        "You're up early! I'm up late. We meet here.",
        "The town is at its best before it has started to talk."
    ];

    private static readonly string[] Evening =
    [
        "Closed for today? Good. The phones will still be broken tomorrow.",
        "I like it when the lamps go on, one after the other, like they're saying good night.",
        "I should go home. I've thought so since the last lamp post."
    ];

    private static readonly string[] Cafe =
    [
        "I'm only having one bun. This is the second one.",
        "Emelie knows what I want before I do. It's nice, and a little scary.",
        "This cup is just for show. I finished it an hour ago.",
        "You can hear everything from this table. Everything. Hello."
    ];

    private static readonly string[] Bar =
    [
        "I came for the peanuts. I stay for the peanuts.",
        "Ralf has said six words tonight. It's a talkative evening.",
        "Don't help me with the quiz. I want to be wrong on my own.",
        "This chair and I know each other by now."
    ];

    private static readonly string[] Dog =
    [
        "I'm not walking the dog. The dog is walking me.",
        "The dog isn't mine. We just happen to be going the same way every time.",
        "There's a stick at home that is bigger than the sofa. That's all I'm going to say.",
        "We've said hello to every tree. There are two left."
    ];

    /// <summary>By the id of the <see cref="TownDay"/>.</summary>
    internal static readonly Dictionary<string, string> Events = new()
    {
        ["photo_day"] = "It's photo day at the school. Everybody has the same comb.",
        ["bus_tour"] = "A tourist took a picture of me. I didn't know I was a sight.",
        ["update_day"] = "My phone updated itself last night. Now it's polite, and I don't trust it.",
        ["thunder"] = "Did you hear the thunder? I was under the bed. I was looking for something.",
        ["pay_day"] = "It's pay day! I'm rich until Thursday.",
        ["power_cut"] = "The power is out at my place. I've eaten everything in the freezer, to save it.",
        ["class_trip"] = "Class 3B asked me how old I am. All of them. One after the other.",
        ["football"] = "It's the big match tonight! I've got my lucky socks on. They haven't worked yet.",
        ["dog_show"] = "There's a dog show in the park. The one who won was only passing by.",
        ["old_treasures"] = "I found my first phone in a drawer. It still had a charge. It asked how I'd been.",
        ["fancy_party"] = "There's a wedding on the hill. I'm not invited, but I can hear the speeches.",
        ["exam_week"] = "It's exam week. I've seen three people talk to a bench.",
        ["game_weekend"] = "Everybody is at home with Frog Racer. I'm only out for snacks.",
        ["cooking_show"] = "I cooked like they do on TV. The fire brigade was very nice about it.",
        ["beach_day"] = "Everybody is at the lake today. I had the whole street to myself until you came.",
        ["concert"] = "The concert is tonight! I only know one of the songs, but I know it very loudly.",
        ["fog"] = "I said hello to a bin. In my defence, it's very foggy.",
        ["ice_rink"] = "The ice rink is open! I've got a blue knee, and no regrets."
    };
}
