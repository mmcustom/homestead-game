# The Trading Post board: neighbours' requests (part 1 of 2)

Approved by Mike 2026-12-23 ("i like your plan"). Part 2, Land for Sale (lots past the boundary that open new ground), is a later
project and is out of scope here; the board leaves room for it.

## Why

Money needs short-term goals beyond selling into the market. Requests are side jobs: a neighbour wants something you can make, pays more
than the market for it, and only for a few days.

## Stored tab (added 2026-12-23, Mike: "we'll need a screen to check the storage inventory")

- The Inventory screen (I) gets two tabs, **Pack | Stored**. Stored lists every item held in any store on the property (the kinds that
  open the take-and-put screen on E: barns, bins, caches, barrels, wood and rock storage, sheds, shelving, the cart, the root cellar,
  the Delivery Pad, the fence supply, tables, tool racks...), one row per item: name, total, and where, nearest store first
  ("Eggs 26: Pole Barn 20, Root Cellar 6"). Grouped by item category like the pack, with a Find box. Read-only.
- The board's Fill takes from the pack first, then from these same stores, nearest first (not only barns), so the numbers match.

## What the player sees

- The Trading Post screen (T) gets a **Board** button beside the Carry/Delivery switch. The Board view lists the open requests; a heading
  "Land for Sale" sits on the right with one line: "Nothing listed yet. Check back as you grow." (part 2 fills it).
- Each request: the neighbour's name and one line of reason, what is wanted and how many, what it pays, the days left, and **Fill**.
- **Fill** takes the items from the pack first, then from the stores on the property (the Stored tab's), nearest first; pays at once;
  the money shows in the ledger as **Requests** income. Fill is greyed with "You have n of m" when there isn't enough.
- A request past its deadline comes down with no penalty.

## Rules

- 3 to 5 requests open at a time. Each morning (day change) expired ones come down, and if fewer than 5 are open, one new request is
  posted with chance 50% (always posted when fewer than 3 are open). A new game starts with 3.
- A request is drawn from a fixed pool of templates (item id, quantity range, reason line). A template is eligible when its item is one the
  player has ever had in their pack (tracked from now on, saved), or it is on a short always-allowed list of starter goods (firewood,
  logs, stone, branches, cordage). No two open requests share an item.
- Pay = market base sell price × quantity × a multiplier from 1.3 to 1.6, rounded to whole dollars, at least $5.
- Deadline 3 to 7 days.
- Neighbours: a fixed list of eight invented names with a short reason line per template (written for the pool; no real people).
- Deterministic from a seeded random stream saved with the game, so a load doesn't reroll the board.

## Non-goals

- Penalties, reputation, repeat customers, story chains.
- Phone notifications (a possible follow-up).
- Land for Sale contents (part 2).

## Approaches

1. **Chosen:** engine-free `RequestRules` (pool, eligibility, pay, posting, expiry) + `RequestBoardManager` (state, saving, day change,
   fill) + a Board view inside `TradingPostScreen`. Tests cover the rules; the board reuses the store screen's look.
2. A separate screen for the board: more navigation for the player, no gain.
3. Requests as market price bumps: invisible to the player, loses the "neighbour" feel.

## Calls made (Claude)

- "Ever had in the pack" is the eligibility signal (there was no existing record of what the player has made); it starts empty in old
  saves, so they see starter-goods requests until new items pass through the pack.
- Barns are searched property-wide (the Trading Post is a menu, not a place).
