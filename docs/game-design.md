# Game Design

Living document with the design direction for RepairGame. Updated as the game evolves.

## Pitch

You take over your dad's small, run-down phone repair shop. Repair devices by hand, keep customers happy and grow the shop into a real business: stock the shelves, renovate, buy better tools, hire staff and move to bigger locations.

The mood is a mix of **cozy** (hands-on repairs, a warm little shop) and **stressful** (a growing queue, impatient customers, limited money, stock and time).

## Views

The game has two views.

### 1. Shop view (side view)

![Shop side view](concept-art/shop-side-view.jpg)

A cross-section of the shop, like a dollhouse. The player character walks between stations.

- **Door** on the left where customers enter
- **Queue** where customers wait with a speech bubble and a patience bar
- **Counter** where jobs are taken in and devices handed back
- **Workbench** where repairs happen
- **Parts shelf** with the spare parts in stock
- **Computer** for ordering parts
- **Storage room** at the back where deliveries arrive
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
4. Check the shelf for the right part, or order it for the next day
5. Repair the device by hand, step by step with the right tools
6. Hand the device back and get paid
7. At closing time, review the day and spend money on upgrades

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

## Roadmap

In the order they will be built. Each step builds on the previous ones.

### 1. Inventory and ordering

- Parts are no longer bought at the moment of repair. They come from **stock** on the shelf
- If a part is missing, it has to be **ordered at the computer**
- Orders are delivered to the **storage room** the next morning
- Bulk orders are cheaper but tie up cash
- Running out of a part mid-day forces a choice: turn the customer away or ask them to leave the device

### 2. Player movement and stations

- The player is a character in the shop view
- Click to walk between stations: counter, bench, shelf, computer and storage room
- Walking takes time while the queue keeps moving, so shop layout matters
- Later, employees can be assigned to stations

### 3. Hands-on repair procedures

Each repair is a sequence of steps, and each step needs the right tool.

> **Replacing a screen:** heat the edges with the heat gun → pry with a plastic pick → scrape off the old adhesive → disconnect the flex cable → fit the new screen → apply new adhesive → press it in place

- Repairs take time because the player is actually doing the work, not because of a fixed duration
- The wrong tool or the wrong order can cause damage (a cracked new screen, a torn flex cable)
- Better tools make steps faster or safer, e.g. a better heat gun or a microscope for motherboard work
- Some steps involve waiting the player does not control, like adhesive curing or the heat gun warming up

### 4. Drop-off and pickup

At the counter, the player chooses how to handle each job:

- **Wait for it** – quick fixes done while the customer waits
- **Drop it off** – the device goes on a shelf and the player promises a pickup time ("come back at 15:00" or "tomorrow")

The customer returns at the promised time. A finished device gives payment and reputation; an unfinished one gives an unhappy customer and lost reputation. This pairs naturally with ordering: "I don't have that screen in stock, leave it and it'll be ready tomorrow."

### 5. Online bookings

Customers book a time in advance and skip the queue when they arrive. Tomorrow's bookings are shown in the end-of-day summary so the player can plan the day and order parts ahead.

This connects directly to [RepairDesk](https://github.com/YOUR-USERNAME/RepairDesk), where bookings and inventory are core concepts, and is a natural point to start sharing domain code between the two projects.

## Decisions

- **No fixed repair durations.** An earlier plan gave each repair a fixed time (e.g. screen = 40 min) while the player clicked a single button. It was dropped in favour of hands-on procedures, where time passes naturally while the player works. Waiting time is only added for things the player does not do themselves.

## Backlog

Ideas that are not scheduled yet.

### Repairs and diagnosis

- [ ] Devices with more than one fault
- [ ] Used parts: cheaper, but sometimes faulty
- [ ] Customers who lie about what happened ("I never dropped it in water…")
- [ ] More device categories: laptops, consoles, headphones

### Business

- [ ] Employees with skills (fast but sloppy, slow but careful), wages and moods
- [ ] Separate roles at the counter and the bench
- [ ] Let staff handle routine jobs so the player can focus on the hard ones
- [ ] Move to a bigger location: more customers, higher rent
- [ ] Multiple shops / a chain
- [ ] A big competitor opening across the street and pushing prices down

### Story and atmosphere

- [ ] Dad's old notes and sticky notes that teach the game ("never replace a battery without disconnecting it first!!")
- [ ] Regular customers who come back (the grandma who always drops her phone, the teen with a cracked screen every week)
- [ ] Dad visiting and commenting on how the shop is doing
- [ ] Problem icons in speech bubbles instead of text
- [ ] Reputation shown as stars in the HUD

## Art direction

The concept art is AI-generated and used only as reference and mood board. In-game art starts as simple placeholders and will be replaced with consistent pixel art (base resolution 640×360, characters 32×48, icons 16×16) or licensed assets.