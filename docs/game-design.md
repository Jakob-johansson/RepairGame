# Game Design

Living document with the design direction for RepairGame. Updated as the game evolves.

> **Build a business, find your place in the town, and continue the legacy your father left behind.**

## Pitch

RepairGame is a cozy business and life simulator. You take over your dad's small, run-down phone repair shop and move into the apartment above it. Repair devices by hand, keep customers happy and grow the shop into a real business. Outside the shop there is a small town to explore, people to get to know, and a family story to uncover.

The mood is a mix of **cozy** (hands-on repairs, a warm little shop, a home above it) and **a little stressful** (promised pickup times, limited money, stock and time). The stress should come from planning, never from being rushed while thinking.

**Inspiration** (not to copy, but to learn from what makes them engaging):
- **Stardew Valley** – relationships, everyday life and progression
- **Moonlighter** – running a shop, buying and selling
- **Good Pizza, Great Pizza** – hands-on work and customer interactions
- **Travellers Rest** – growing a business and building a cozy place

The unique combination: **a cozy little repair shop, a living community and a real repair system.**


## The three pillars

| Pillar | What it is |
|---|---|
| **Business & Repairs** | Run the shop, diagnose and repair devices, manage stock, hire staff, grow the business |
| **Life & Exploration** | Explore the town, visit the café, shop, meet people, discover places |
| **Story & Relationships** | Dad's history, the townspeople's personal stories, rivals and the player's own growth |

**The pillars should feed into each other.** Example: the player repairs an elderly customer's phone, gets to know her, hears about an old electronics shop, and through her finds a supplier who later offers rare parts. A repair leads to a relationship, which leads to a story, which leads back to the business.

## Scope guardrails

The vision below is big. To actually finish something fun, these rules apply:

- **Build one thread deep before building wide.** Prove that the pillars work together with one NPC before adding many.
- **Keep the town small for a long time.** Main Street with the shop and the café first. Every new place and character needs art, and art is the biggest bottleneck.
- **Don't add empty time.** Evenings and new areas are only added when there is something fun to do there.
- **Start simple, split later.** One relationship value before three, one reputation before four categories, until there is a real need.
- **Placeholders are fine.** Game logic lives in `RepairGame.Core`; the look can be replaced later without touching gameplay.

## Views

### 1. Shop view (side view)

![Shop side view](concept-art/shop-side-view.jpg)

A cross-section of the shop, like a dollhouse. The player walks left and right between stations (A/D) and interacts with **E**.

- **Door** on the left where customers enter
- **Queue** where customers wait with a patience bar
- **Counter** – take new jobs, hand back repaired devices, explain delays
- **Parts shelf** – see what is in stock
- **Computer** – order parts
- **Workbench** – opens the repair bench scene
- **Storage room** at the back – its own scene where deliveries are unpacked onto the shelf, one model at a time or all at once
- HUD at the top: clock, day, cash and reputation

Side view was chosen over top-down because movement is simpler (left/right), fewer sprite directions are needed, and the shop can grow sideways with new rooms. Only the town is seen from above.

### 2. Repair bench (close-up scene)

![Repair bench](concept-art/repair-bench.jpg)

Its own scene, entered with **E** at the bench and left with **Esc**.

- A list of every device in the shop (the quick fix at the counter and the repair shelf), with pickup times
- The selected device lies on a big repair mat, with the tools and the parts around it
- To the left of the bench, in the same scene, is the shelf with every device (its name, pickup day and progress) and the TV: **A** slides there and **D** slides back. A TV console that is screwed together is plugged into the TV and shows what is wrong, or a game when it works. Without a console the TV knows what the weather will be tomorrow
- A customer ticket shows the complaint, what is known about each component and how many spare parts are in stock
- Tools (keys 1-6): heat gun, pry tool, screwdriver, multimeter, glue, brush

Every step is a movement:

- Hold the heat gun and follow the edge until it glows, run the pick along all four sides, and hold the screwdriver on each screw
- Drag parts out of the device and new ones in from a drawer above the mat. Cables come along with the part. Old parts end up in a box that Nilla buys
- Then it goes together again: the shield with its four screws, a line of glue around the edge, and the screen dragged on top. Then it either starts or it doesn't
- The meter shows a number, and Dad's journal says what is normal. At the bench the journal is one small page that can be dragged around and stay open next to the device. An open screen hangs in its cable, with lights in it while the battery is in, and a board that was fried by sparks is marked as broken at once. After three repairs of the same kind, or with the Smart meter upgrade, the answer is given directly
- A dropped device has visible cracks in the glass, on phones, tablets and laptops. Other screen faults have to be measured
- Some customers only know that something is wrong. Swapping a part that worked costs the part
- Laptops have no glue: six screws in the cover. The keyboard is dragged back last, and then the screws go in again

**Help with apps:** some customers have a phone, tablet or laptop that isn't broken. They wait at the counter while the player taps around in it.

- Slow: a full storage (empty the trash, remove a forgotten game) or an app that is stuck
- Strange ads: the ad tells who sent it, and the app from the same maker has to go
- Can't read anything: the text size or the brightness is wrong
- Handing it back too early lowers the price. Removing an app they use costs reputation
- Sometimes it's the photos that fill it up. Deleting them is quick and free, but the player has to ask first: some customers don't care, and for others it costs 6 reputation (sending them home costs 2)
- With the USB adapter (400 kr) the photos can be moved to a USB stick instead. It takes 15 minutes and one stick, which costs 30 kr on the computer and is sold to the customer for 79 kr
- After three problems of the same kind, or with the app scanner upgrade, suspicious apps are marked

**A quick fix:** brush the lint out of the charging port. No need to open the device.

**Mistakes have risk-based consequences:**

| Mistake | Consequence |
|---|---|
| Wrong tool, wrong order, cold adhesive | Message only |
| Disconnecting a part while the battery is still connected | 30% chance to fry the motherboard |

## Core loop (today)

1. A customer arrives at the counter with a problem
2. Quick fixes are done while the customer waits; real repairs are dropped off with a promised pickup time. Pickups on a later day are ten minutes apart, from 10:00 to 11:00, so everybody doesn't come at once
3. Diagnose dropped-off devices at the bench
4. Check the shelf for the right part, or order it at the computer for the next day
5. Unpack deliveries in the storage room
6. Repair the device by hand, step by step with the right tools
7. Hand the device back when the customer returns, and get paid
8. At five the shop closes, but whoever is waiting stays until their patience runs out. The day is summed up at the bed

## Progression (today)

Customers only bring repairs the shop actually offers. New services unlock as the shop grows:

| Service | Offered when |
|---|---|
| Battery, charging port, quick fixes | Always (dad left parts for these) |
| Screen | Day 3, or 35 reputation |
| Camera | 45 reputation |
| Motherboard | The **Micro-soldering station** upgrade (6 000 kr, needs 50 reputation) |
| Tablets | The **Tablet kit** upgrade (4 500 kr, needs 50 reputation) |
| Laptops, with keyboard and fan | The **Laptop bench** upgrade (9 000 kr, needs 60 reputation) |
| Game consoles, with stick, slot, disc drive, fan and power supply | The **Console corner** upgrade (6 500 kr, needs 52 reputation) |
| Watches, with crown and sensor | The **Watchmaker's kit** upgrade (5 500 kr, needs 50 reputation) |

There are twenty-two models. Nine are there from day 1, and thirteen are released during the first month, at most one a day.
A new model is in the morning news, and its first battery and port are included. Tablets, laptops, consoles and watches wait until the shop has the tools for them.

| | Budget | Mid | Flagship |
|---|---|---|---|
| Phones | Qelvo 3, Pomelo Mini (day 5) | Pomelo X, Lumo Kite (day 9) | Qelvo 4 Pro, Pomelo Royal (day 15) |
| Tablets | Qelvo Tile (day 12) | Pomelo Slate, Pomelo Petal (day 28) | Lumo Sketch (day 20) |
| Laptops | Qelvo Brick (day 17) | Lumo Book, Lumo Quill (day 32) | Pomelo Leaf (day 24) |
| Handheld consoles | Qelvo Pip | | Lumo Dash (day 22) |
| TV consoles | Qelvo Block (day 16) | Pomelo Hearth | Lumo Crest (day 30) |
| Watches | Qelvo Dot | Pomelo Wink | Lumo Orbit (day 26) |

**Consoles** have faults of their own, and not all of them need a new part:

| Fault | How it's fixed |
|---|---|
| Crumbs in the game slot, dust in the vents | The brush, without opening it |
| The stick has lost its middle | Drag it until the dot stays in the ring. A worn stick never does, and needs a new one |
| A disc is stuck | Pull it out with the pick, slowly |
| Too hot, but every number is fine | The paste below the fan has dried: wipe it off, press out a drop as big as a pea, and put the fan back |

Every console can be tested on the bench with a small game, *Cat Fish*. TV consoles use Dad's old TV for it.

**Watches** are repaired under a magnifying glass. Tiny screws open the back, and a rubber seal goes around the edge. The old seal is pulled out,
the new one is laid in its groove and pressed down all the way around. Before it's handed back it is dipped in a glass of water: bubbles mean that it leaks.

**White lies:** from day 6 some customers leave out what really happened. The inside of the device shows it (a trace on the bench), and at the pickup
the player chooses: say nothing (+1 reputation), tell them gently, or ask for 15% extra. Most are relieved to be asked (+2), some are offended (-2).
Everything about it is in `WhiteLie`.

**Used parts** are sold by Nilla for 40% of the price, when she has any. One in five is dead, which only the meter shows. They work like new ones,
but the customer notices: 1 reputation less, and no tip.

**The look of the shop** is changed on the builders' page Decor: paint, rugs, signs with a name of the player's own, and two posters (150 to 1 800 kr).
The picture on the page shows what the mouse is over before it's bought. It earns nothing.

**Apps for the player's phone** are downloaded from the AppShop:

| App | Price | What it does |
|---|---|---|
| Scanner | 99 kr | Finds cheap ads on Rummage, also ones posted during the day. It only knows prices, so a scam can look like a bargain |
| Stockr | 49 kr | Every part that has run out, with a button to order it |
| TownMap | Free | Where people the player has met are, and opening hours |
| CatCam | 19 kr | What Golfen and Balder are doing |

The **Booking page** upgrade (1 200 kr, 35 reputation) brings one or two requests every morning, for one of the next two days. There is room for three a day. When a day is full, the next free one can be offered instead.
At most three a day can be accepted, and they pay 10% more. Saying no is free.

**Soldering** is what the micro-soldering station is for. A broken motherboard has one bad chip out of four
(power, charging, memory, sound). Take the board out, drag it to the station, and find the chip that shows less than what is printed next to it.
Melt its six legs loose, lift it off, and solder a new one in its place. Let go of the iron when the solder shines: too short does nothing.
The thick leg takes longer, and the dot on the new chip has to be by the white mark. **A board can take two mistakes, and the third one kills it.**
Then only a new board helps. The mistakes are: holding on until it smokes, soldering while the board glows (it needs a few seconds of rest),
and tearing off a chip that is still stuck. A chip that lies the wrong way around can't be soldered until it's turned. There is 0.8 seconds between shiny and smoke, and the window grows a little with every board that is mended. A chip costs 150 kr, and a new board 630-1 440 kr or more, so the station pays for itself.
Two of each chip are included. More are ordered on the Chips page and arrive the next morning. Swapping the whole board still works.
A broken board that was swapped out isn't thrown away: it waits at the station, and when it's mended it's a spare part in the drawer. That can be done
any evening, also with nothing on the bench. Every model has a board of its own, with the same shape and colour as the one in the device.

**Used devices** can be bought in three places: from Sune, at the flea market, and from ads on the computer (**Rummage**, from day 3, four new ads every
morning). Honest sellers write what's wrong. About one ad in three is a scam: an empty box, a printed picture, a plastic shop dummy, a copy, or nothing at all.
The list only shows the title and the price, but the ad itself always has the words that give it away, and the price never does. What was bought comes in the
mail the next morning, and after a scam the page quotes what the ad did say.

**Accessories** are ordered at the computer and stand on the shelf behind the counter the next morning, where the stock can be seen. The hint follows from the repair:

| Repair | Suggest | Costs | Sells for |
|---|---|---|---|
| Battery | Power bank | 110 kr | 249 kr |
| Laptop: screen, keyboard, fan or board | Laptop sleeve | 75 kr | 199 kr |
| Watch | Watch strap | 40 kr | 119 kr |
| Laptop: help with apps | Mouse | 60 kr | 149 kr |
| TV console | Controller | 95 kr | 229 kr |
| Screen, or a phone from the window | Screen guard | 25 kr | 79 kr |
| Charging port | Cable | 35 kr | 99 kr |
| Everything else | Case | 45 kr | 129 kr |

The right thing sells 75% of the time, the wrong one 10%. Every customer is asked once, and a no costs nothing.

**FixItFast** is built from day 8 and opens on day 10, at the end of Main Street:

- Up to 40% longer between customers. The better the reputation, the smaller the loss, and at 100 there is none.
- One customer in four has seen a price that is 25% lower. The player can match it, or explain why a proper repair costs more.
  That works 35% of the time with no reputation, and 95% with a perfect one. Whoever isn't convinced leaves, but isn't angry.
- On **Fast Thursdays** every second customer compares prices, and there are fewer of them.
- Now and then somebody comes in with a device that FixItFast has made worse. It has two faults, but the customer only knows about one.
  It pays 15% more and gives 3 extra reputation.
- **Viggo** runs the place. Whoever gets to know him and repairs his old phone gets a truce: he sends customers over, and the days are no longer quieter.

The shop itself grows in three steps, and each one changes how it looks inside and from the street:

| Upgrade | Cost | Needs | Gives |
|---|---|---|---|
| Renovation | 8 000 kr | 60 reputation | New walls and floor, customers pay 10% more |
| The shop next door | 20 000 kr | 70 reputation, Renovation | Room for 2 more devices for sale, 5% more customers. Rent +1 000 kr |
| Grand reopening | 40 000 kr | 75 reputation, The shop next door | The final look and a new sign, customers pay 10% more and wait 20% longer. Rent +2 000 kr |

A **market stall** (8 000 kr, 60 reputation) has room for 3 more phones and brings more buyers. Rent +400 kr.

The **youth workshop** is the long goal once the shop is finished. It earns nothing: a room behind the shop (30 000 kr, needs the Renovation),
tools (50 000 kr) and open doors (70 000 kr), all at 60 reputation. After that it's open on Wednesday evenings, and gives 2 reputation each time.
Somebody who has finished the shop by day 18 and earns about 8 000 kr a day can have all of it around day 36. It takes longer without evening work.

**Upgrades are offered over time**, on top of what they cost. What isn't out yet is only "????" in the builders' list, with the day when it's less than a week away, and the paper says when it's out:

| Day | New at the builders |
|---|---|
| 1 | Waiting chairs, USB adapter, sign, smart meter |
| 4-7 | Booking page, app scanner, tablet kit, bulk supplier |
| 9-17 | Soldering station (9), watchmaker's kit (10), console corner (12), market stall (13), laptop bench (15), renovation (17) |
| 19-24 | The shop next door (19), youth workshop 1 (21), grand reopening (24) |
| 27-37 | Youth workshop 2 (27) and 3 (32), a second bench (37) |

The **second bench** (25 000 kr, needs the youth workshop) is for Linnea. On weekdays she does up to two simple phone repairs before the shop opens,
if the parts are in the drawer, for 120 kr each.

**The jar on the notice board** is what the money is for when the shop is finished. One thing for the whole town at a time, from day 18
(15 000 to 180 000 kr). The neighbours put in 1% every night, so it gets there in the end even without the player. When it's full it is built during the night,
stays in the street for good, and gives 6 reputation. In a simulation the last one is ready around day 60 with evening work, and around day 90 to 100 without.

**Days in town:** twice a week from day 11, once before Thursday and once after, something happens (photo day at the school, a power cut, a big match...). The paper says what,
and it changes who comes in and what is broken. `TownDays` has them all. They follow from the day number, never come twice in a year,
and a day that needs tools the shop doesn't have is an ordinary day. They never punish anybody.

**The year** is 56 days, four seasons of two weeks. The story of the first year has an end on the last evening, and the game goes on after it.
About three repairs in ten belong to the season:

| Season | What comes in | What else |
|---|---|---|
| Spring | Batteries that spent the winter in a drawer, dust | The calm start |
| Summer | Sand in ports, overheated batteries, cameras and fans | |
| Autumn | Moisture: green contacts that need a brush and not a new part. Keyboards when school starts | Rains the most |
| Winter | Batteries that die in the cold, screens that hit the ice | Snow, and a Christmas market the last week |

**Moisture** is the third kind of fault, beside broken and dirty. The meter shows a little less than normal, and the contacts are green.
The part gets the tag BRUSH (what to do, since GREEN sounds like it's fine), and Dad's journal has a page about it (Water).
Swapping the part works too, but wastes it. One ordinary repair in ten can have it all year, from day 5.

**Flawless repairs:** nothing broken by accident and no part wasted. When the fault was hard to find (a vague complaint, a wrong guess or moisture)
the customer pays 10% extra. An ordinary mistake costs nothing more than before.

**Big orders** hang on the notice board from day 8, one a week: several devices of the same model, six days to do them, 15% better paid
and 4 reputation. Saying no is free, and whoever runs out of time is paid for what is done.

**Small jobs in town** are the reason to go out. They start and end in the street, and those people never come to the shop:
- Somebody in the street with a phone in their hand, about every other day from day 3. They call out when the player comes close.
- A new note on the board every other day from day 4. It hangs for two days. Whoever wrote it waits by the lake, in the cafe, in the bar...
- Lost phones, also from the board. They glitter somewhere in town until the player finds them.

The device goes to the bench at home, and is given back out in town within three days. It pays like the counter plus 60 kr for the walk.
At most three at a time. When it rains everybody waits in the cafe. A promise that isn't started costs nothing, an unfinished phone costs 1 reputation.
The board has a red mark over it when there is something the player hasn't read, and the morning paper tells about new notes.

**The clock** goes one minute a second, but only 0.4 at the bench. Real hands are slow, and a few screws shouldn't eat half the morning.

**Furniture** for the flat is bought at the computer upstairs (600 to 12 000 kr). It earns nothing.

**Rent** starts at 500 kr and is paid on Sunday night. If the money isn't there, it becomes a debt with a 100 kr fee,
and no upgrades can be bought until the landlord has been paid. There is no game over.

## Implemented

- [x] Component testing and replacement
- [x] Repair jobs generated with a random fault and a complaint
- [x] Wallet, part costs and repair prices
- [x] A part can only be replaced once per job
- [x] Work days (09:00–17:00) with a customer queue and patience
- [x] End-of-day report
- [x] Shop view with customers walking in, queuing and leaving
- [x] Reputation affecting customer flow and prices
- [x] Shop upgrades, bought from the builders on the computer
- [x] Device models with categories and price tiers (3 phones to start)
- [x] Per-model inventory, part orders and next-day delivery
- [x] Player walks between stations (counter, shelf, computer, bench), E to interact
- [x] Storage room where deliveries arrive and are unpacked onto the shelf
- [x] GameSession autoload holds game state across scenes, with fade transitions
- [x] Hands-on repairs at the bench: tools, device assembly and risky mistakes, in its own scene
- [x] Hold F to fast-forward time in debug builds
- [x] Drop-off with promised pickup times, repair shelf, pickups and quick fixes (lint in the charging port)
- [x] Repair services unlock by day, reputation and upgrades
- [x] Cozy UI theme (dark wood panels, warm buttons, pixel font)
- [x] Main Street seen from above, with a notice board, Inga on her bench and Sune's umbrella shop in the alley
- [x] Weekdays (day 1 is a Monday)
- [x] Broken phones from Sune: buy with clues, repair at the bench, put in the shop window and sell at the counter
- [x] Tablets and laptops, with their own look on the bench. Laptops are screwed together instead of glued
- [x] Three stages of renovating and expanding the shop
- [x] Weekly rent, with a debt instead of a game over
- [x] The market square (from day 6): Nilla's parts shop, a flea market on Saturdays and a stall to rent
- [x] Errands on the notice board: find a phone for Lisa, Mehmet, Kevin or Agneta
- [x] Sound effects (M turns them off)
- [x] Portraits, softer light in the rooms and a first polish of the bench art
- [x] A second look for the whole game (evening light, purple and warm lamps) based on `concept-art/main-character.png` and `concept-art/world-vision.png`. The people in town come, from the side and the back, from my references in `tools/modern_art/reference/`. The fronts of the townspeople are read from `people-1` and `people-2` in `concept-art/`. `shop`, `cafe` and `lake` there are only inspiration. It is the only look now
- [x] The cafe (from day 3): Emelie, and a thermos of coffee that makes customers more patient
- [x] Ralf's bar (from day 5, evenings) with a pub quiz on Fridays
- [x] The park (from day 2) by the lake, in all four seasons, with a bench by the water, somebody out with a dog, and the cats Golfen and Balder, who each move in after three visits
- [x] Golfen and Balder live a life of their own: they come up to the player, nap in the wrong places, follow along to the shop and the storage room, and keep busy at night
- [x] A walk where both legs and arms take turns, in step with how fast people move
- [x] New tools on the bench, and every phone model looks different, both outside and inside
- [x] Rain now and then: fewer customers, but more patient ones
- [x] Three asking prices for phones in the window: cheap, fair or steep
- [x] Customers with two faults at once (from day 5)
- [x] Speech bubbles showing the symptom, and the reputation as stars
- [x] Accessories at the counter: customers drop a hint while paying, and the player may suggest one thing
- [x] FixItFast opens on day 10: customers compare prices, some come to have a bad repair fixed, and Viggo has a story of his own
- [x] A title screen (continue, new game, settings, quit) and a menu behind Esc that pauses the game
- [x] The game saves when the player goes to bed, and only then. Leaving in the middle of a day asks first, because that day is lost
- [x] Room for four games, with name, day and money on the title screen
- [x] A character creator: name, gender, hair, clothes, hat and height. The mirror in the flat changes the look later
- [x] A grown-up player, read from `concept-art/main-character-adult.png`, with the hairstyles, beards and hats from `main-character-hair.png` and `main-character-hats.png`. All choices in the character creator work from every side
- [x] Ready-made players from PixelLab to choose between in the character creator, instead of hair and clothes: two men and two women. A player from an old save gets the figure that is most like their old look
- [x] Everybody in town drawn again with PixelLab (64x64, eight directions), with a walk from all sides made from PixelLab's own animations
- [x] New portraits that match the figures
- [ ] Different expressions in the portraits
- [x] Soldering: broken motherboards are saved with a new chip at the soldering station
- [x] Footsteps for wood, stone, grass and snow, and new sounds for doors, money, the brush, boxes, pages and buttons
- [x] The guides for heat, prying and glue are drawn along the edge of the device, and the brush is thin enough for a port
- [x] Habits for the townspeople: Agneta, Lisa, Mehmet, Kevin and Ralf are in different places every morning and evening of the week, and stay in when it rains
- [x] Evening work: the bench works after closing time, and the day report waits at the bed
- [x] The parts in stock for the customer's model are shown while they say what's wrong
- [x] The computer is a browser with websites (parts, extras, calendar, builders, the flat, bookings), and the phone has a home screen with apps
- [x] Days off, planned in the calendar on the computer or decided in the morning
- [x] Repairs can be promised up to six days ahead
- [x] Notes behind N: parts to order (all bought with one click at the computer) and free text
- [x] Goals, hints and news as notices in the top right corner that fade away, and the player's own phone behind Tab with a to do list and old messages
- [x] Shelves next to the bench, a box for old parts, and tags for new and broken parts
- [x] Rooms drawn from the front in people's scale, with the player behind the counter
- [x] Swapped motherboards are kept and can be soldered later, on a board that looks like the one in the device
- [x] Ads for used devices on the computer, where careful reading keeps the money safe
- [x] Furniture for the flat, bought at the computer upstairs
- [x] A side story, and a weekly event at home that reacts to what has happened (see `story-spoilers.md`)
- [x] Four seasons with their own faults, looks and weather, in both looks
- [x] What happens in front of the player is said at the bottom of the screen without a box. Only news becomes a notice. Neither is ever in the way of an open panel: they wait, or move beside it
- [x] "Your order" on the parts website: take things out of tomorrow's delivery and get the money back (a bulk order that gets small loses its discount)
- [x] Moisture as a fault: green contacts that need a brush
- [x] Customers with a theory of their own ("I think it's the battery"). They are right about half of the time
- [x] Customers remember the last visit. After three good ones they are regulars, who wait longer and never haggle
- [x] Weekly orders on the notice board
- [x] Small jobs that start and end out in town, lost phones, and a notice board that shows when there is something new
- [ ] People in the street who can be talked to, and remember what the player has done. Those who got help tell others
- [x] A diary that writes itself, and a log of the player's own repairs, in the journal
- [x] About one used phone in ten still has somebody's memories on it. Give it back, or erase it and sell it
- [x] A shelf in the flat for things that can't be bought
- [x] Small surprises outside the door from people who like the player
- [x] The youth workshop, as the long goal
- [x] Upgrades that come later, and a second bench where Linnea helps
- [x] Things the whole town saves for, that stay in the street
- [x] Days when something happens in town
- [x] Everyday customers with stories of their own, all the way into the second year
- [x] People who come by the shop just to say something
- [x] A third chapter of the story (see `story-spoilers.md`)
- [x] A Christmas market, and an end to the first year (see `story-spoilers.md`)
- [x] A shelf behind the counter that shows the extras that are left
- [x] A day report with a receipt, what happened in the shop, and what to remember for tomorrow
- [x] A paper with the news on mornings when something has happened
- [x] An app shop in the phone, with a market scanner and three more apps
- [x] Nine more models: three phones, three tablets and three laptops
- [x] Game consoles: two handhelds and three for the TV, with faults of their own and a small game to test them with
- [x] Harder soldering, where a board can die
- [x] The stock list at the shelf is a table, with one tab for each kind of device and one for the player's own
- [x] Parts for one kind of device at a time on the parts website and in the notes
- [ ] Repairs by hand, with diagnosis that gets easier over time. Playable next to the old way, to be compared
- [x] Help with apps on phones, tablets and laptops. Ideas for later: a battery drained by an app, and photos in the wrong folder
- [x] Settings for sound, picture, keys, gamepad and the game (language, speed of the text, pace of the day)
- [x] Keys that can be changed
- [x] Music, one song for each kind of place, which can be turned down on its own
- [x] Watches, with seals and a water test
- [x] Customers who don't tell the whole truth
- [x] Paint, rugs, signs and posters for the shop
- [x] Used parts
- [x] The whole game with a gamepad, with letters on the screen for writing
- [x] Swedish as a language, chosen in the settings
- [x] Phones and tablets for sale stand in the window, and are seen from both the shop and the street. Watches, consoles and laptops lie in a lit display case in the front of the counter
- [x] A corner with a TV at the bench, where consoles are tested
- [x] A line in the morning paper when the flea market is open
- [x] Online bookings: customers book a time and say what's wrong, so parts can be ordered in advance

## Roadmap (next steps)

In the order they will be built. The goal is to prove that all three pillars work together with **one complete thread**, before building wide.

### 1. Save and load

Necessary for a longer game. The whole game state (workshop, wallet, reputation, inventory, orders, repair shelf, upgrades, day number) must be saved to a file and loaded back. Inventory already uses model ids instead of names, so renaming models does not break saves.

### 2. Dialogue system

The foundation for story and relationships.

- Dialogue boxes with name, portrait and text, sometimes with choices
- **Data-driven:** dialogue is written in data files, not in code, so new content can be added without touching game logic

### 3. Grandma Inga – the first complete thread

A vertical slice that touches all three pillars with a single NPC:

- She comes in with a phone that won't charge properly (a repair)
- After the repair, she starts chatting (dialogue)
- She comes back, sometimes without a repair, and a relationship value grows
- She tells stories about how the town used to be, and that she knew the player's dad
- She unlocks a page in dad's notebook, or introduces a supplier with rare parts

If this thread feels good, the whole vision holds.

### 4. The apartment and the day rhythm

- Wake up in the apartment above the shop
- Go downstairs and open the shop
- After closing, go upstairs: the end-of-day summary at the bed, then sleep
- Kept simple at first; evenings grow when there is content for them

### 5. Main Street and the café

The first place outside the shop. The street is done, and the café, market hall and park are there with closed doors. Reasons to go out:

- **Sune** sells broken phones that change from evening to evening, to repair and sell in the shop (done)
- **The notice board** has small jobs, like finding a cheap phone for someone's son (done)
- **The market square** has a parts dealer and a flea market (done)
- **Inga** and later others can be talked to once a day
- The café, market hall and park open one at a time

### Later

- **Selling things:** an accessory shelf with upsell at the counter, and buying broken phones cheaply to refurbish and sell (done)
- **Online bookings:** (done, as the **Booking page** upgrade) customers book a time in advance; ties into [RepairDesk](https://github.com/Jakob-johansson/RepairDesk) where bookings and inventory are core concepts
- **NPC schedules** and more townspeople (first part done: five people with a weekly routine, see `Townspeople.cs`, and people who are only out and about, see `Passersby.cs`. Everybody can be talked to, see `StreetTalk.cs`)
- **Dad's story** chapter by chapter (chapter 2 has its first big event, see `docs/story-spoilers.md`)
- **FixItFast** and the competition chapter (first part done: the shop, the prices and Viggo)
- **Staff**

## Long-term vision

Everything below is direction, not a promise. It is built piece by piece, following the scope guardrails.

### The Legacy – dad's story

Dad ran the shop for many years and has handed it over. There is a lot the player doesn't know about his history. The story is told in chapters and discovered through notes, conversations, old customers and places, never all at once.

| Chapter | Content |
|---|---|
| **1. A Fresh Start** | The player moves in above the shop. The business is run-down and money is tight. The first customers arrive. The goal: get the shop on its feet |
| **2. Old Connections** | Old regulars who knew dad appear. Old photos, notes and stories start to surface |
| **3. Competition** | FixItFast opens across the street with cheaper and faster repairs. The player must find the shop's own identity |
| **4. The Past** | The player discovers that dad had plans to expand. Something got in the way. Old business contacts and relationships become important |
| **5. Your Own Legacy** | The business is established. The player decides what the future holds: expansion, specialization, or staying the small beloved shop |

### Dad's notebook

The game's most important collection and story system, not just a tutorial.

- Repair techniques, sketches and diagrams
- Old customer notes and personal thoughts
- Phone numbers to suppliers
- Photographs and small tips about the town
- Some pages unlock through progression, others through exploration and relationships

Dad's sticky notes around the shop become real hints ("never replace a battery without disconnecting it first!!").

### A living town

A compact town split into connected areas and separate scenes, not a huge open world.

| Area | Places and purpose |
|---|---|
| **Main Street** | The repair shop, café, grocery store, apartment buildings. The main meeting place with recurring NPCs |
| **Market District** | Second-hand market, used electronics, flea market. Cheap phones, parts and finds |
| **Town Park** | Benches, a fountain, dog owners. Spontaneous meetings and stories |
| **Industrial District** | Parts supplier, electronics wholesaler, warehouses, the competitor's larger operation. Business opportunities and conflicts |

**NPC schedules:** people have daily routines and react to weather, weekdays and special events.

| Time | NPC | Activity |
|---|---|---|
| 07:30 | The baker | Opens the café |
| 09:00 | Grandma Inga | Goes shopping |
| 12:00 | Erik | Has lunch |
| 15:00 | Alex | Hangs out in the park |
| 18:00 | The baker | Goes home |

### Relationships

Not a simple heart meter where gifts are traded for points. Starts with **one value per person**, with a possible split into three later:

| Value | Meaning |
|---|---|
| Familiarity | How well the person knows the player |
| Trust | How much the person trusts the player |
| Friendship | How close friends they have become |

Someone can know the player well without trusting them. Features: friendships, personal story quests, recurring dialogue, unique events, memorable interactions and different endings to some personal stories.

**Regular customers with their own stories:** Grandma Inga who drops her phone every week, a teenager with a cracked screen after every football match, a business owner who offers a contract to repair the whole staff's phones.

### Days and weeks

The no-real-time-countdown rule for repairs stays. Each day can instead contain different kinds of activities. An example, not a locked schedule:

| Time | Activity |
|---|---|
| 07:00 | Wake up in the apartment |
| 07:30 | Breakfast, read messages, check the weather and today's bookings |
| 09:00 | Open the shop |
| 09–17 | Customers and repairs (with a lunch break) |
| 17:00 | Closing. Nobody new comes in, but those who wait can still be helped |
| Bedtime | The day report |
| 17–21 | Free time in town: the café, friends, shopping, exploring |
| 21–23 | At home: renovating, reading dad's notebook, preparing for tomorrow |

**Weekly rhythm** gives natural reasons to plan:
- Rent due every week (the landlord knocks if it's late)
- Flea market on Saturdays
- Deliveries on weekdays
- Music quiz at the café on Fridays
- The town market once a month

### Growing the business

**Reputation categories** (built on data the game already tracks):

| Category | Affected by |
|---|---|
| Repair Quality | Damage and mistakes at the bench |
| Customer Service | Turned away customers, waiting times |
| Reliability | Keeping promised pickup times |
| Pricing | Whether customers find prices fair |

A shop can be great at repairs but have a bad reputation for overcharging.

**Supplier relationships** instead of a single anonymous computer order:
- A cheap supplier with slow deliveries
- A premium supplier with high quality
- A local supplier with a limited range
- An old electronics dealer with rare parts

Better relationships give better prices, faster deliveries and access to rare components.

**FixItFast** is not an evil antagonist but a big chain with strengths and weaknesses:

| FixItFast | The player |
|---|---|
| Lower prices | Personal service |
| Faster standard repairs | Regular customers |
| Bigger stock | Specialized skills |
| More staff | Flexibility and local roots |

There must be a reason customers choose the player's shop even when the competitor is cheaper.

**Shop departments** built out as modules:

| Department | Purpose |
|---|---|
| Reception | Customers and drop-offs |
| Repair Bench | Standard repairs |
| Advanced Lab | Motherboards and micro-soldering |
| Retail | Accessories and refurbished devices |
| Storage | Parts and deliveries |
| Office | Finances, staff and orders |

### Life events

Things happen in town that the player can influence:

| Event | Possible effect |
|---|---|
| Summer festival | More customers and activities |
| Heavy rain | More water-damaged phones |
| Power outage | The shop can't work normally |
| Local market | Chance to buy used electronics |
| FixItFast opens | Customers split between the shops |
| Christmas market | Unique items and relationships |

Also spontaneous events: walking through the park and seeing someone drop their phone in a puddle. The player can help, but it's never mandatory.

### Systems that give the game its own identity

- **The apartment above the shop** – renovate, buy furniture, change wallpaper, cook, and make it feel like home
- **The player's phone** – the in-game menu: alarm, messages from customers and dad, bookings, a map, the bank, the supplier, a review app. Style reference: [cozy pixel art phone UI](https://assetstore.unity.com/packages/2d/gui/pixel-pocket-phone-social-media-ui-pack-100-icons-385608) (purchasable asset, not included in the repo)
- **Collections** – old phone models, rare components, tools and gadgets, some displayed in the shop
- **A shop mascot** – a cat or dog that starts showing up outside and becomes part of everyday life
- **Hobbies** – fishing, an arcade, café activities. Optional and simple
- **Seasons and weather** – water damage after rain, cracked screens on icy days

### Long-term progression

Not everything is locked behind a number of days. Progression mixes story events, reputation, relationships and money.

| Phase | Content |
|---|---|
| **Early game – Starting Over** | Inherit and fix up the shop, learn the basics, meet the first customers, explore Main Street, get to know the neighbours, discover dad's notebook |
| **Mid game – Building a Business** | Expand the shop, unlock advanced repairs, hire staff, sell refurbished phones, build relationships, meet FixItFast, explore more of the town |
| **Late game – Your Own Legacy** | Run an established business, specialize, develop staff, uncover dad's whole story, take part in big town events, decide the shop's future |

## Technical principles

- **Game logic in `RepairGame.Core`**, presentation in Godot. Core never knows about Godot
- **Separate systems**, each with one responsibility:

| System | Responsibility |
|---|---|
| `GameSession` | Overall game state, survives scene changes (exists) |
| `WorldSystem` | Time, weather, weekdays and NPC schedules |
| `RelationshipSystem` | Relationships and friendships |
| `QuestSystem` | Quests and story events |
| `BusinessSystem` | Economy, stock and staff (today: `Workshop`) |
| `DialogueSystem` | Dialogue and choices |

- **Data-driven content:** dialogue, quests and cutscenes are written as data, so new content can be added without rewriting game code
- **Cutscenes in the Stardew style:** no video, everything plays in the engine. Characters walk, talk in dialogue boxes, the camera pans and the screen fades. Written as a list of commands like `move Dad to counter`, `say "..."`, `wait 1s`, `fade out`
- **Scene transitions** fade to black, change scene and fade back, placing the player at the right door (exists)

## Open decisions

| Decision | Options | Current leaning |
|---|---|---|
| **Romance** | Yes · No · Maybe, but not central | Not now. Focus on friendship, family and community. Can be added later |
| **The business end goal** | Expansion · Community · Specialization · Player chooses | The player chooses their own path, decided in chapter 5 |

## Decisions

- **English is written in the code, Swedish is looked up.** Every text on the screen goes through one place (`Language`), so no panel has to know about languages. A test fails when a text has no Swedish.
- **A gamepad moves a pointer at the bench.** The repairs are made for a hand with a tool, so a pointer keeps them the same. Everywhere else the buttons do the work.
- **A lie is never a trap.** The meter and the bench always show what is wrong. What the player says at the counter is a choice between kindness and money.
- **Decor earns nothing.** Like the furniture in the flat: it's for the player, not for the numbers.
- **There is always something left to look forward to.** Everything could be bought within three weeks, and after day 56 nothing was new. Upgrades now come out over 50 days, and stories and goals last until about day 100.
- **The town is the late goal.** Bigger prices on the shop would only have made the same thing slower. What the jar pays for can be seen by everybody, and the player isn't alone in paying for it.
- **A year is 56 days.** Long enough for four seasons, short enough to finish. The story of the first year ends there, and the player can keep going.
- **Seasons change the work, not only the picture.** Each one has its own faults, otherwise they would only be paint.
- **The late money goes to somebody else.** With every upgrade bought there was nothing to save for. The youth workshop costs more than all the rest and gives nothing back but evenings.
- **Good work is a reward, never a demand.** A flawless repair can give a little extra. An ordinary one is still a good repair.
- **Gender never changes how the game plays.** It decides the build of the figure, and whether people say son, daughter or kid. All clothes and hair are for everybody.
- **Sleeping is the only save.** A day is played from morning to bed, so its choices count. A new game gets a place of its own, and its first morning is saved at once so the new character isn't lost.
- **Many faces, few stories.** Twenty everyday customers take turns, and nobody comes back until eight others have been in, or while the shop still has their device. Only a few of them have a life in town.
- **New parts are fetched by hand.** A part used to be swapped automatically if it was in stock, and it was hard to tell the new one from the old. Now the player drags the new part from the drawer. The tray that came in between was one step too many.
- **Evenings are free time at the bench.** The clock stands still after closing, so working late costs nothing and is never required.
- **A day off costs trust, not money.** Everybody who was promised that day comes on the next open day instead, for -1 reputation each. Planned in advance it costs nothing.
- **Waiting is worth a discount.** Two days are free, after that the price drops 5% per extra day, so a long queue is a choice with a price.
- **Parts today cost more.** Nilla sells parts over the counter for 25% more than the computer. Planning ahead stays the cheap way, but a forgotten battery is no longer a lost day.
- **FixItFast is a rival, not a villain.** The chain is cheaper and faster, the player is better. Viggo is a nice person with a bad job, and he isn't tied to Dad's secret.
- **Growing takes weeks, not days.** A simulation of 100 games showed that even a slow player owned every upgrade by day 10, and then had nothing to save for. Upgrades cost more, rent grows with the shop, and a well-known shop gains reputation more slowly. A normal player now gets the last upgrade around day 21, and one who never works evenings around day 31.
- **A famous shop isn't a money machine.** Everything grew at the same time: more customers, and 57% more paid by each of them. A perfect reputation now pays 20% more instead of 30%, the sign and the shop next door bring half as many extra customers, and a motherboard costs 1 299 kr instead of 1 599. Fewer evening repairs, and fewer people turned away. Rent three times as high was tried too, and hardly made a difference.
- **Fewer customers are lost.** The queue used to grow faster than anybody could work, and ten or more gave up every day. High reputation now brings fewer extra customers, and one that gives up costs 3 reputation instead of 4.
- **Furniture earns nothing.** Everything else in the game is an investment. This is only for the player.
- **Rent is a nudge, not a threat.** It gives the week a goal. Missing it blocks upgrades but never ends the game.
- **One way to repair.** The clicking way and the tray are gone. Doing the work by hand is what makes a repair feel like a repair, and two ways had to be explained and tested twice.
- **A scam can always be read.** Losing money to pure luck would only be annoying. The sign is in the text every time, there is always an honest ad, and a test checks both.
- **The hand-drawn originals are kept.** They live untouched in `docs/original-art/sprites`, and the pictures from the game's first look are in `docs/original-art/first-look`.
- **One look.** The first, brown look was removed. Two looks meant that everything had to be drawn and tested twice.
- **Sune gives clues, not facts.** He says what he has noticed, some clues fit more than one fault, and friends get a second clue. He takes any phone back for half the price, so a bad buy hurts but never blocks.
- **The town is open before and after work.** The clock stands still there, so no customers are missed. Sune is only in on Tuesday, Thursday and Saturday evenings, and his umbrellas are a front.
- **The town needs the player.** It used to be a pretty backdrop: people without lines, and nothing that needed the player to go out. The jobs there use the same repairs as the shop, because that's what is fun. Whoever stays at home still gets by, but misses them.
- **Dad is retired, with a secret.** He is alive and has handed over the shop, but there is something he doesn't talk about. A red thread without making the game dark, and dad can visit the shop. First clue: he used to buy phones from Sune every Thursday, and then stopped.
- **Friendship grows through dialogue choices.** Rude answers only delay the story, they never lock it.
- **No fixed repair durations.** An earlier plan gave each repair a fixed time (e.g. screen = 40 min) while the player clicked a single button. It was dropped in favour of hands-on procedures.
- **Drop-off by default.** Real-time pressure while working at the bench felt bad in playtesting. Most repairs are now dropped off with a promised pickup time, so the pressure comes from planning instead of from a growing queue.
- **Services unlock over time.** On day one, customers asked for motherboard repairs the shop could neither afford nor do. Now customers only bring what the shop offers, and new services become goals to work towards.
- **Gameplay before art.** The game is built with placeholders while the loop is made fun. Art can come later from free CC0 assets, a collaborator or the player's own drawings.
- **One thread deep before building wide.** The vision is large, so the next steps prove the three pillars with one NPC (Grandma Inga) before adding a whole town.
- **Fictional device brands.** Models like Qelvo and Pomelo X are made up to avoid trademark issues. Each model has a stable id separate from its display name.
- **Inventory per model.** Parts are tracked per model and component (e.g. "Pomelo X Screen"), since a battery for one phone does not fit another.
- **Risk-based mistakes.** Small mistakes only give a message; dangerous ones (like forgetting to disconnect the battery) have a chance to cause real damage.

## Backlog

Smaller ideas that are not scheduled yet.

### Repairs and diagnosis

- [x] Devices with more than one fault
- [x] Used parts: cheaper, but sometimes faulty
- [x] Customers who lie about what happened ("I never dropped it in water…")
- [x] Tablets and laptops (with their own components like keyboard and fan), unlocked later
- [ ] A hinge that breaks on laptops (waits for the choice between the two ways to repair)
- [ ] More tools: microscope for motherboard work, better heat gun
- [ ] A service sign where the player chooses which services to offer

### Business

- [ ] Employees with skills (fast but sloppy, slow but careful), wages and moods
- [ ] Let staff handle routine jobs so the player can focus on the hard ones
- [x] A bigger location: the shop next door, with more customers and higher rent

### Atmosphere

- [x] Problem icons in speech bubbles instead of text
- [x] Reputation shown as stars in the HUD
- [ ] Dad visiting and commenting on how the shop is doing

## Art direction

The target look is **cozy pixel art**: warm wood tones, soft lighting, plants, clutter that feels lived-in, and a soft UI with rounded shapes.

The concept art is AI-generated and used as reference and mood board. The townspeople in `tools/modern_art/reference/people/` are made with PixelLab and are in the game as they are, with a walk made in code. In-game art starts as simple placeholders and will be replaced with consistent pixel art (base resolution 640×360, characters 32×48, icons 16×16), free CC0 assets, or both.

## Credits

- Font: Kenney Pixel by Kenney (kenney.nl), CC0, with Swedish letters added by `tools/make_font.py`
- Music: made for the game with `tools/make_music.py`
- Sounds: made for the game with `tools/make_sounds.py`