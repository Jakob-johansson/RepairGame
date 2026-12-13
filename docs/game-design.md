# Game Design

Living document with the design direction for RepairGame. Updated as the game evolves.

## Pitch

You take over your dad's small, run-down phone repair shop. Repair devices, keep customers happy and grow the shop into a real business: renovate, buy better tools, hire staff and move to bigger locations.

The mood is a mix of **cozy** (hands-on repairs, a warm little shop) and **stressful** (a growing queue, impatient customers, limited money).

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
6. At closing time, review the day: earnings, part costs, profit, lost customers

## Implemented

- [x] Component testing and replacement
- [x] Repair jobs generated with a random fault and a complaint
- [x] Wallet, part costs and repair prices
- [x] A part can only be replaced once per job
- [x] Work days (09:00–17:00) with a customer queue and patience
- [x] End-of-day report
- [x] Reputation affecting customer flow and prices
- [x] Shop upgrades bought between days

## Ideas from concept art

- [ ] Problem icons in speech bubbles instead of text
- [ ] Devices with more than one fault
- [ ] An assemble step before handing back
- [ ] Multimeter as a diagnostic tool
- [ ] Separate roles at the counter and the bench (fits hiring staff)
- [ ] Reputation shown as a star bar


## Art direction

The concept art is AI-generated and used only as reference and mood board. In-game art starts as simple placeholders and will be replaced with consistent pixel art or licensed assets.
