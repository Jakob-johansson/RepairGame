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
- **Counter** – take jobs, hand back repaired devices, turn customers away
- **Parts shelf** – see what is in stock
- **Computer** – order parts
- **Workbench** – opens the repair bench scene
- **Storage room** at the back – its own scene where deliveries are unpacked onto the shelf
- HUD at the top: clock, day, cash and reputation

Side view was chosen over top-down because movement is simpler (left/right), fewer sprite directions are needed, and the shop can grow sideways with new rooms.

### 2. Repair bench (close-up scene)

![Repair bench](concept-art/repair-bench.jpg)

Its own scene, entered with **E** at the bench and left with **Esc**.

- The device lies on a repair mat and is taken apart step by step
- A customer ticket shows the complaint, what is known about each component and how many spare parts are in stock
- Pick a tool (buttons or keys 1–7) and click the case or a component
- Tools: heat gun, pry tool, screwdriver, spudger, tweezers, multimeter, adhesive

**A battery replacement:** heat → pry open → unscrew shield → disconnect battery → remove → install new → connect → screw shield on → seal.

**Mistakes have risk-based consequences:**

| Mistake | Consequence |
|---|---|
| Wrong tool, wrong order, cold adhesive | Message only |
| Disconnecting a part while the battery is still connected | 30% chance to fry the motherboard |
| Prying with the metal screwdriver | 50% chance to crack the screen |

## Core loop

1. A customer arrives at the counter with a problem
2. Quick fixes are done on the spot; real repairs are dropped off with a promised pickup time
3. Diagnose dropped-off devices at the bench
4. Check the shelf for the right part, or order it at the computer for the next day
5. Unpack deliveries in the storage room
6. Repair the device by hand, step by step with the right tools
7. Hand the device back when the customer returns, and get paid
8. At closing time, review the day and spend money on upgrades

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

## Roadmap

In the order they will be built. Each step builds on the previous ones.

### 1. Drop-off, pickup and quick fixes

**Problem:** playtesting showed that working at the bench felt far too stressful, because the clock ran in real time while the queue kept growing and customers gave up. Thinking was punished, which goes against the whole point of hands-on repairs.

**Solution:** most customers leave their device and come back later, like in a real repair shop. Only quick fixes are done while the customer waits.

| | Quick fix | Drop-off |
|---|---|---|
| Examples | Lint in the charging port, an app acting up, a loose screen protector | Broken battery, screen, motherboard, camera |
| The customer | Waits at the counter | Leaves the device and goes |
| Requires | No opening, no new part | Opening, replacing a part, closing |
| Pays | A little | More |

**At the counter** the customer explains the problem, and the player chooses:
- **Fix it now** – for quick fixes, done while the customer waits
- **Drop it off** – the player promises a pickup time: *in two hours*, *before closing* or *tomorrow*

**Repair shelf:** dropped-off devices are stored on a repair shelf. At the bench, the player picks which device to work on, and several can be in progress at once.

**Pickup:** the customer returns at the promised time and joins the queue.
- **Ready** – payment and reputation
- **Not ready** – reputation drops and the customer comes back the next day. If it happens again, the customer is angry and reputation drops more

This creates real decisions: promise *tomorrow* and take it easy, or promise *before closing* and take on more work.

**New fault type – dirty, not broken:** lint in the charging port is cleaned with a tool without opening the device. This is the first quick fix.

**Open question:** should the clock pause in the bench view? With customers no longer waiting in line during repairs, the promised pickup time may give the right amount of pressure on its own. Try without pausing first and adjust after playtesting.

### 2. Online bookings

Customers book a time in advance and skip the queue when they arrive. Tomorrow's bookings are shown in the end-of-day summary so the player can plan the day and order parts ahead.

This connects directly to [RepairDesk](https://github.com/Jakob-johansson/RepairDesk), where bookings and inventory are core concepts, and is a natural point to start sharing domain code between the two projects.

## World and story (vision)

The long-term direction is a more story-driven game where the shop is the heart of a bigger world.

### Living above the shop

- The player moves into the small apartment upstairs after taking over dad's shop
- Evenings become something the player does: go upstairs, eat, sleep, maybe read dad's old notes
- The end-of-day summary could become a scene at the kitchen table, going through the receipts
- The apartment can be upgraded alongside the shop

### Rooms as separate scenes

- Walking through a door transitions to another scene instead of everything living in one view
- The storage room and the repair bench are already their own scenes
- The apartment upstairs and later new shop rooms follow the same pattern

### The player's phone

Style reference: [cozy pixel art phone UI](https://indigolay.itch.io/pixel-pocket-phone-social-media-ui-pack-100-icons) (purchasable asset, not included in the repo)

The player's own phone works as an in-game menu, shown close-up over a cozy background.

- **Alarm** that wakes the player in the apartment and starts the day
- **Apps** as the interface for game systems: messages from customers and dad, online bookings, a map of the town, the bank, the parts supplier
- Fits the theme: a repair shop owner whose most important tool is a phone

### A town to explore

- Streets outside the shop with other places to visit
- People in town who become regular customers, friends or rivals
- A competitor's shop across the street
- Suppliers, a market for used parts, places to spend money outside the business

### Technical foundation

- **`GameSession` autoload** holds all game state (workshop, day, time) and survives scene changes. Scenes only read from it and draw themselves. `RepairGame.Core` did not need to change when this was introduced
- **Scene transitions** fade to black, change scene and fade back, placing the player at the right door
- **Save and load** is still to do. Inventory already uses model ids instead of names so that renaming models does not break saves

## Decisions

- **No fixed repair durations.** An earlier plan gave each repair a fixed time (e.g. screen = 40 min) while the player clicked a single button. It was dropped in favour of hands-on procedures.
- **Drop-off by default.** Real-time pressure while working at the bench felt bad. Most repairs are now dropped off with a promised pickup time, so the pressure comes from planning instead of from a growing queue.
- **Fictional device brands.** Models like Qelvo and Pomelo X are made up to avoid trademark issues. Each model has a stable id separate from its display name.
- **Inventory per model.** Parts are tracked per model and component (e.g. "Pomelo X Screen"), since a battery for one phone does not fit another. This also prepares for tablets and laptops.
- **Risk-based mistakes.** Small mistakes only give a message; dangerous ones (like forgetting to disconnect the battery) have a chance to cause real damage. Dad's sticky-note advice becomes a rule the player learns.

## Backlog

Ideas that are not scheduled yet.

### Repairs and diagnosis

- [ ] Devices with more than one fault
- [ ] Used parts: cheaper, but sometimes faulty
- [ ] Customers who lie about what happened ("I never dropped it in water…")
- [ ] Tablets and laptops (with their own components like keyboard, hinge and fan), unlocked later
- [ ] More tools: soldering iron and microscope for motherboard work

### Business

- [ ] Employees with skills (fast but sloppy, slow but careful), wages and moods
- [ ] Separate roles at the counter and the bench
- [ ] Let staff handle routine jobs so the player can focus on the hard ones
- [ ] Move to a bigger location: more customers, higher rent
- [ ] Multiple shops / a chain

### Story and atmosphere

- [ ] Dad's old notes and sticky notes that teach the game ("never replace a battery without disconnecting it first!!")
- [ ] Regular customers who come back (the grandma who always drops her phone, the teen with a cracked screen every week)
- [ ] Dad visiting and commenting on how the shop is doing
- [ ] Problem icons in speech bubbles instead of text
- [ ] Reputation shown as stars in the HUD

## Art direction

The target look is **cozy pixel art**: warm wood tones, soft lighting, plants, clutter that feels lived-in, and a soft pastel UI with rounded shapes (see the phone style reference above).

The concept art is AI-generated and used only as reference and mood board. In-game art starts as simple placeholders and will be replaced with consistent pixel art (base resolution 640×360, characters 32×48, icons 16×16) or licensed assets.