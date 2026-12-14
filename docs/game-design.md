# Game Design

Living document with the design direction for RepairGame. Updated as the game evolves.

## Pitch

You take over your dad's small, run-down phone repair shop and move into the apartment above it. Repair devices by hand, keep customers happy and grow the shop into a real business: stock the shelves, renovate, buy better tools, hire staff and move to bigger locations. Outside the shop there is a town to explore and a life to build.

The mood is a mix of **cozy** (hands-on repairs, a warm little shop, a home above it) and **stressful** (a growing queue, impatient customers, limited money, stock and time).

## Views

### 1. Shop view (side view)

![Shop side view](concept-art/shop-side-view.jpg)

A cross-section of the shop, like a dollhouse. The player walks left and right between stations (A/D) and interacts with **E**.

- **Door** on the left where customers enter
- **Queue** where customers wait with a patience bar
- **Counter** – take jobs, hand back repaired devices, turn customers away
- **Parts shelf** – see what is in stock
- **Computer** – order parts
- **Workbench** – diagnose and repair
- **Storage room** at the back – deliveries arrive here and are unpacked onto the shelf
- HUD at the top: clock, day, cash and reputation

Side view was chosen over top-down because movement is simpler (left/right), fewer sprite directions are needed, and the shop can grow sideways with new rooms.

### 2. Repair bench view (close-up)

![Repair bench](concept-art/repair-bench.jpg)

Opens when working on a device. This is where the hands-on repair happens.

- The device lies on a repair mat and is taken apart step by step
- A customer ticket shows the complaint and test results per component
- Tools: screwdrivers, heat gun, plastic pry tool, spudger, tweezers, multimeter, soldering station, adhesive

## Core loop

1. A customer arrives and waits in line with limited patience
2. Take the job at the counter
3. Diagnose the device at the bench
4. Check the shelf for the right part, or order it at the computer for the next day
5. Unpack deliveries in the storage room
6. Repair the device by hand, step by step with the right tools
7. Hand the device back at the counter and get paid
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

## Roadmap

In the order they will be built. Each step builds on the previous ones.

### 1. Hands-on repair procedures

Each repair is a sequence of steps, and each step needs the right tool.

> **Replacing a screen:** heat the edges with the heat gun → pry with a plastic pick → scrape off the old adhesive → disconnect the flex cable → fit the new screen → apply new adhesive → press it in place

- Repairs take time because the player is actually doing the work, not because of a fixed duration
- The wrong tool or the wrong order can cause damage (a cracked new screen, a torn flex cable)
- Better tools make steps faster or safer, e.g. a better heat gun or a microscope for motherboard work
- Some steps involve waiting the player does not control, like adhesive curing or the heat gun warming up

### 2. Drop-off and pickup

At the counter, the player chooses how to handle each job:

- **Wait for it** – quick fixes done while the customer waits
- **Drop it off** – the device goes on a shelf and the player promises a pickup time ("come back at 15:00" or "tomorrow")

The customer returns at the promised time. A finished device gives payment and reputation; an unfinished one gives an unhappy customer and lost reputation. This pairs naturally with ordering: "I don't have that screen in stock, leave it and it'll be ready tomorrow."

### 3. Online bookings

Customers book a time in advance and skip the queue when they arrive. Tomorrow's bookings are shown in the end-of-day summary so the player can plan the day and order parts ahead.

This connects directly to [RepairDesk](https://github.com/YOUR-USERNAME/RepairDesk), where bookings and inventory are core concepts, and is a natural point to start sharing domain code between the two projects.

## World and story (vision)

The long-term direction is a more story-driven game where the shop is the heart of a bigger world.

### Living above the shop

- The player moves into the small apartment upstairs after taking over dad's shop
- Evenings become something the player does: go upstairs, eat, sleep, maybe read dad's old notes
- The end-of-day summary could become a scene at the kitchen table, going through the receipts
- The apartment can be upgraded alongside the shop

### Rooms as separate scenes

- Walking through a door transitions to another scene instead of everything living in one view
- The storage room, the apartment upstairs and later new shop rooms become their own scenes
- The repair bench close-up can become its own scene or overlay

### The player's phone

Style reference: [cozy pixel art phone UI](https://indigolay.itch.io/pixel-pocket-phone-social-media-ui-pack-100-icons) (purchasable Media UI pack, not included in the repo)

The player's own phone works as an in-game menu, shown close-up over a cozy background.

- **Alarm** that wakes the player in the apartment and starts the day
- **Apps** as the interface for game systems: messages from customers and dad, online bookings, a map of the town, the bank, the parts supplier
- Fits the theme: a repair shop owner whose most important tool is a phone

### A town to explore

- Streets outside the shop with other places to visit
- People in town who become regular customers, friends or rivals
- A competitor's shop across the street
- Suppliers, a market for used parts, places to spend money outside the business

### Technical foundation needed

- **`GameSession` autoload:** today `ShopView` owns all game state (workshop, day, time). With several scenes that state must live in an autoload node that survives scene changes, and each scene reads from it. `RepairGame.Core` does not need to change, since game logic is already separate from Godot
- **Scene transitions:** fade out → change scene → fade in, with the player placed at the right door
- **Save and load:** a story-driven game must be savable. Inventory already uses model ids instead of names so that renaming models does not break saves

Whether `GameSession` comes before or after the hands-on repairs is still open.

## Decisions

- **No fixed repair durations.** An earlier plan gave each repair a fixed time (e.g. screen = 40 min) while the player clicked a single button. It was dropped in favour of hands-on procedures, where time passes naturally while the player works. Waiting time is only added for things the player does not do themselves.
- **Fictional device brands.** Models like Qelvo and Pomelo X are made up to avoid trademark issues. Each model has a stable id separate from its display name.
- **Inventory per model.** Parts are tracked per model and component (e.g. "Pomelo X Screen"), since a battery for one phone does not fit another. This also prepares for tablets and laptops.

## Backlog

Ideas that are not scheduled yet.

### Repairs and diagnosis

- [ ] Devices with more than one fault
- [ ] Used parts: cheaper, but sometimes faulty
- [ ] Customers who lie about what happened ("I never dropped it in water…")
- [ ] Tablets and laptops (with their own components like keyboard, hinge and fan), unlocked later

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