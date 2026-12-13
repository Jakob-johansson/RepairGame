# Game Design

Living document with the design direction for RepairGame. Updated as the game evolves.

## Pitch

You take over your dad's small, run-down phone repair shop. Repair devices, keep customers happy and grow the shop into a real business: renovate, buy better tools, hire staff and move to bigger locations.

The mood is a mix of **cozy** (hands-on repairs, a warm little shop) and **stressful** (a growing queue, impatient customers, limited money and time).

## Views

The game has two views.

### 1. Shop view (side view)

![Shop side view](concept-art/shop-side-view.jpg)

A cross-section of the shop, like a dollhouse.

- Customers enter through the door on the left and wait in line
- Each customer shows a speech bubble with an icon for their problem and a patience bar
- The counter in the middle is where jobs are taken in and devices handed back
- The workbench on the right is where repairs happen
- HUD at the top: clock, day, cash and reputation

Side view was chosen over top-down because movement is simpler (left/right), fewer sprite directions are needed, and the shop can grow sideways with new rooms.

### 2. Repair bench view (close-up)

![Repair bench](concept-art/repair-bench.jpg)

Opens when working on a device.

- The disassembled device lies on a repair mat with its parts laid out
- A customer ticket shows the complaint and test results per component
- Tools: screwdrivers, tweezers, multimeter, soldering station
- Actions: test, replace, assemble

## Core loop

1. A customer arrives and waits in line with limited patience
2. Take the customer and their device to the bench
3. Diagnose by testing components
4. Replace the broken part (each part costs money)
5. Hand the device back and get paid
6. At closing time, review the day and spend money on upgrades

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

## Roadmap

The next three features build on each other and should be done in this order.

### 1. Repairs take time

Every action at the bench takes game time. While working, the bench is busy and the clock keeps running, so the queue grows.

| Action | Time |
|---|---|
| Test a component | 5 min |
| Replace charging port | 20 min |
| Replace battery | 25 min |
| Replace screen | 40 min |
| Motherboard (micro-soldering) | 2 h |

- Diagnosis becomes a real trade-off: every test costs time
- A progress bar shows the current action
- Upgrades can speed things up, e.g. a multimeter that halves test time or a soldering station for faster motherboard work

### 2. Drop-off and pickup

At the counter, the player chooses how to handle each job:

- **Wait for it** – quick fixes done while the customer waits
- **Drop it off** – the device goes on a shelf and the player promises a pickup time ("come back at 15:00" or "tomorrow")

The customer returns at the promised time. A finished device gives payment and reputation; an unfinished one gives an unhappy customer and lost reputation. Long jobs like motherboards can be worked on when the shop is quiet or after closing.

### 3. Online bookings

Customers book a time in advance and skip the queue when they arrive. Tomorrow's bookings are shown in the end-of-day summary so the player can plan the day.

This connects directly to [RepairDesk](https://github.com/Jakob-johansson/RepairDesk), where bookings are a core concept, and is a natural point to start sharing domain code between the two projects.

## Backlog

Ideas that are not scheduled yet.

### Repairs and diagnosis

- [ ] Devices with more than one fault
- [ ] An assemble step before handing back
- [ ] Multimeter as a diagnostic tool instead of a button
- [ ] Used parts: cheaper, but sometimes faulty
- [ ] Customers who lie about what happened ("I never dropped it in water…")
- [ ] More device categories: laptops, consoles, headphones

### Business

- [ ] Inventory: buy parts in advance, cheaper in bulk but ties up cash, can run out mid-day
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

The concept art is AI-generated and used only as reference and mood board. In-game art starts as simple placeholders and will be replaced with consistent pixel art or licensed assets.