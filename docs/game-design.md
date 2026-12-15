# Game Design

Living document with the design direction for RepairGame. Updated as the game evolves.

## Pitch

You take over your dad's small, run-down phone repair shop and move into the apartment above it. Repair devices by hand, keep customers happy and grow the shop into a real business: stock the shelves, renovate, buy better tools, hire staff and move to bigger locations. Outside the shop there is a town to explore and a life to build.

The mood is a mix of **cozy** (hands-on repairs, a warm little shop, a home above it) and **a little stressful** (promised pickup times, limited money, stock and time). The stress should come from planning, never from being rushed while thinking.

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

Side view was chosen over top-down because movement is simpler (left/right), fewer sprite directions are needed, and the shop can grow sideways with new rooms.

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

## Core loop

1. A customer arrives at the counter with a problem
2. Quick fixes are done while the customer waits; real repairs are dropped off with a promised pickup time
3. Diagnose dropped-off devices at the bench
4. Check the shelf for the right part, or order it at the computer for the next day
5. Unpack deliveries in the storage room
6. Repair the device by hand, step by step with the right tools
7. Hand the device back when the customer returns, and get paid
8. At closing time, review the day and spend money on upgrades

## Progression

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

## Roadmap

In the order they will be built.

### 1. Selling things

A second way to earn money alongside repairs.

**Refurbished devices**
- Buy broken phones cheaply: at a second-hand market in town, or from customers who don't want to pay for a repair
- Repair them at the bench like any other device
- Sell them in the shop at a profit. Condition and price affect how fast they sell

**Accessories**
- A shelf with cases, chargers, cables and screen protectors
- Sells passively to people passing by
- Upsell at the counter: "Want a screen protector for that new screen?"
- Restocked by ordering at the computer, like parts

### 2. Online bookings

Customers book a time in advance and skip the queue when they arrive. Tomorrow's bookings are shown in the end-of-day summary so the player can plan the day and order parts ahead.

This connects directly to [RepairDesk](https://github.com/YOUR-USERNAME/RepairDesk), where bookings and inventory are core concepts, and is a natural point to start sharing domain code between the two projects.

## World and story (vision)

The long-term direction is a more story-driven game where the shop is the heart of a living town.

### Living above the shop

- The player moves into the small apartment upstairs after taking over dad's shop
- Evenings become something the player does: go upstairs, eat, sleep, read dad's old notes
- The end-of-day summary could become a scene at the kitchen table, going through the receipts
- The apartment can be upgraded alongside the shop

### Dad's notebook

- Works as the tutorial and as progression: each page teaches a repair technique
- New pages are found or unlocked over time
- Dad's sticky notes around the shop become real hints ("never replace a battery without disconnecting it first!!")

### Rent and stakes

- Rent is due every week, giving a clear goal and a reason to plan ahead
- The landlord knocks on the door if it's late, which is a natural story moment

### A living town

- Streets outside the shop with other places to visit: a café, the second-hand market, the supplier, the park
- **NPC schedules:** people in town have routines (the baker opens at 07:00, the neighbour walks the dog every evening)
- People become regular customers, friends or rivals
- **Regular customers with their own stories:** Grandma Inga who drops her phone every week, a teenager with a cracked screen after every football match, a business owner who offers a contract to repair the whole staff's phones
- **FixItFast**, a big chain that opens across the street and becomes the antagonist

### Cutscenes and dialogue

In the style of Stardew Valley: no video clips, everything plays in the game engine.

- Characters walk, talk in dialogue boxes, the camera pans and the screen fades
- **Dialogue system:** boxes with name, portrait and text, sometimes with choices
- **Cutscenes as data:** a list of commands like `move Dad to counter`, `say "..."`, `wait 1s`, `fade out`, so story can be written without changing code
- Triggered by events: a certain day, reputation level, first motherboard repair, rent paid

### Seasons and weather

- Rain brings water-damaged phones, icy winter days bring cracked screens
- Town events and festivals on certain days

### The player's phone

Style reference: [cozy pixel art phone UI](LINK-TO-PAGE) (purchasable asset, not included in the repo)

The player's own phone works as an in-game menu, shown close-up over a cozy background.

- **Alarm** that wakes the player in the apartment and starts the day
- **Apps** as the interface for game systems: messages from customers and dad, online bookings, a map of the town, the bank, the parts supplier
- **A review app** where customers leave ratings, making reputation visible in a fun way
- Fits the theme: a repair shop owner whose most important tool is a phone

### Rooms as separate scenes

- Walking through a door transitions to another scene
- The storage room and the repair bench are already their own scenes
- The apartment upstairs, new shop rooms and town locations follow the same pattern

### Technical foundation

- **`GameSession` autoload** holds all game state (workshop, day, time) and survives scene changes. Scenes only read from it and draw themselves
- **Scene transitions** fade to black, change scene and fade back, placing the player at the right door
- **Still to do:** save and load, a dialogue system, data-driven cutscenes, NPC schedules. Inventory already uses model ids instead of names so that renaming models does not break saves

## Decisions

- **No fixed repair durations.** An earlier plan gave each repair a fixed time (e.g. screen = 40 min) while the player clicked a single button. It was dropped in favour of hands-on procedures.
- **Drop-off by default.** Real-time pressure while working at the bench felt bad in playtesting. Most repairs are now dropped off with a promised pickup time, so the pressure comes from planning instead of from a growing queue.
- **Services unlock over time.** On day one, customers asked for motherboard repairs the shop could neither afford nor do. Now customers only bring what the shop offers, and new services become goals to work towards.
- **Fictional device brands.** Models like Qelvo and Pomelo X are made up to avoid trademark issues. Each model has a stable id separate from its display name.
- **Inventory per model.** Parts are tracked per model and component (e.g. "Pomelo X Screen"), since a battery for one phone does not fit another. This also prepares for tablets and laptops.
- **Risk-based mistakes.** Small mistakes only give a message; dangerous ones (like forgetting to disconnect the battery) have a chance to cause real damage.

## Backlog

Ideas that are not scheduled yet.

### Repairs and diagnosis

- [ ] Devices with more than one fault
- [ ] Used parts: cheaper, but sometimes faulty
- [ ] Customers who lie about what happened ("I never dropped it in water…")
- [ ] Tablets and laptops (with their own components like keyboard, hinge and fan), unlocked later
- [ ] More tools: microscope for motherboard work, better heat gun
- [ ] A service sign where the player chooses which services to offer

### Business

- [ ] Employees with skills (fast but sloppy, slow but careful), wages and moods
- [ ] Separate roles at the counter and the bench
- [ ] Let staff handle routine jobs so the player can focus on the hard ones
- [ ] Move to a bigger location: more customers, higher rent
- [ ] Multiple shops / a chain

### Atmosphere

- [ ] Problem icons in speech bubbles instead of text
- [ ] Reputation shown as stars in the HUD
- [ ] Dad visiting and commenting on how the shop is doing

## Art direction

The target look is **cozy pixel art**: warm wood tones, soft lighting, plants, clutter that feels lived-in, and a soft pastel UI with rounded shapes (see the phone style reference above).

The concept art is AI-generated and used only as reference and mood board. In-game art starts as simple placeholders and will be replaced with consistent pixel art (base resolution 640×360, characters 32×48, icons 16×16) or licensed assets.