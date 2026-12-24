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
- **Storage room** at the back – its own scene where deliveries are unpacked onto the shelf
- HUD at the top: clock, day, cash and reputation

Side view was chosen over top-down because movement is simpler (left/right), fewer sprite directions are needed, and the shop can grow sideways with new rooms. Only the town is seen from above.

### 2. Repair bench (close-up scene)

![Repair bench](concept-art/repair-bench.jpg)

Its own scene, entered with **E** at the bench and left with **Esc**.

- A list of every device in the shop (the quick fix at the counter and the repair shelf), with pickup times
- The selected device lies on a repair mat and is taken apart step by step
- A customer ticket shows the complaint, what is known about each component and how many spare parts are in stock
- Pick a tool (buttons or keys 1–8) and click the case or a component
- Tools: heat gun, pry tool, screwdriver, spudger, tweezers, multimeter, glue, brush

**A battery replacement:** heat → pry open → unscrew shield → disconnect battery → remove → install new → connect → screw shield on → seal.

**A quick fix:** brush the lint out of the charging port. No need to open the device.

**Mistakes have risk-based consequences:**

| Mistake | Consequence |
|---|---|
| Wrong tool, wrong order, cold adhesive | Message only |
| Disconnecting a part while the battery is still connected | 30% chance to fry the motherboard |
| Prying with the metal screwdriver | 50% chance to crack the screen |

## Core loop (today)

1. A customer arrives at the counter with a problem
2. Quick fixes are done while the customer waits; real repairs are dropped off with a promised pickup time
3. Diagnose dropped-off devices at the bench
4. Check the shelf for the right part, or order it at the computer for the next day
5. Unpack deliveries in the storage room
6. Repair the device by hand, step by step with the right tools
7. Hand the device back when the customer returns, and get paid
8. At closing time, review the day and spend money on upgrades

## Progression (today)

Customers only bring repairs the shop actually offers. New services unlock as the shop grows:

| Service | Offered when |
|---|---|
| Battery, charging port, quick fixes | Always (dad left parts for these) |
| Screen | Day 3, or 35 reputation |
| Camera | 45 reputation |
| Motherboard | The **Micro-soldering station** upgrade (3 000 kr, needs 40 reputation) |

## Implemented

- [x] Component testing and replacement
- [x] Repair jobs generated with a random fault and a complaint
- [x] Wallet, part costs and repair prices
- [x] A part can only be replaced once per job
- [x] Work days (09:00–17:00) with a customer queue and patience
- [x] End-of-day report
- [x] Shop view with customers walking in, queuing and leaving
- [x] Reputation affecting customer flow and prices
- [x] Shop upgrades bought between days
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
- After closing, go upstairs: the end-of-day summary, then sleep
- Kept simple at first; evenings grow when there is content for them

### 5. Main Street and the café

The first place outside the shop. The street is done, and the café, market hall and park are there with closed doors. Reasons to go out:

- **Sune** sells broken phones that change from day to day (next step), to repair and sell in the shop
- **The notice board** gets small jobs, like finding a cheap phone for someone's son
- **Inga** and later others can be talked to once a day
- The café, market hall and park open one at a time

### Later

- **Selling things:** an accessory shelf with upsell at the counter, and buying broken phones cheaply to refurbish and sell
- **Online bookings:** customers book a time in advance; ties into [RepairDesk](https://github.com/Jakob-johansson/RepairDesk) where bookings and inventory are core concepts
- **NPC schedules** and more townspeople
- **Dad's story** chapter by chapter
- **FixItFast** and the competition chapter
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
| 17:00 | Closing and the day report |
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

- **The town is open before and after work.** The clock stands still there, so no customers are missed. Sune is only in on Tuesday, Thursday and Saturday evenings, and his umbrellas are a front.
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

- [ ] Devices with more than one fault
- [ ] Used parts: cheaper, but sometimes faulty
- [ ] Customers who lie about what happened ("I never dropped it in water…")
- [ ] Tablets and laptops (with their own components like keyboard, hinge and fan), unlocked later
- [ ] More tools: microscope for motherboard work, better heat gun
- [ ] A service sign where the player chooses which services to offer

### Business

- [ ] Employees with skills (fast but sloppy, slow but careful), wages and moods
- [ ] Let staff handle routine jobs so the player can focus on the hard ones
- [ ] Move to a bigger location: more customers, higher rent

### Atmosphere

- [ ] Problem icons in speech bubbles instead of text
- [ ] Reputation shown as stars in the HUD
- [ ] Dad visiting and commenting on how the shop is doing

## Art direction

The target look is **cozy pixel art**: warm wood tones, soft lighting, plants, clutter that feels lived-in, and a soft UI with rounded shapes.

The concept art is AI-generated and used only as reference and mood board. In-game art starts as simple placeholders and will be replaced with consistent pixel art (base resolution 640×360, characters 32×48, icons 16×16), free CC0 assets, or both.

## Credits

- Font: Kenney Pixel by Kenney (kenney.nl), CC0