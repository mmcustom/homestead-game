# Inventory grid and HUD quick-key bar: design

Date: 2026-12-22. Status: **approved by Mike 2026-12-22** ("run it"). Decisions marked *(Mike)* are his; the rest is Claude's design, which he took whole.

## Why
Mike wants a grid inventory and a quick-key menu on the HUD *(Mike)*. Claude's reading: find and switch things at a glance, with pictures instead of small text (Mike has trouble reading small on-screen text).

## Today
- The Inventory screen (I) is a scrolling list: a two-line row per kind of item (name, quantity, weight; a quantity stepper; Drop and one action: Cook, Boil, Split, Refill or Salt; Cancel for queues; a "Key" button on tools). Carrying is by weight (Encumbered 30 kg, most 45 kg), not by slots.
- Keys 1-9 and 0 already hold Tools (InventoryManager hotkeys, saved). Nothing on the HUD shows them.
- Every item has an icon (ItemIcons.For).

## Goals
- **HUD quick-key bar:** ten squares along the bottom centre of the HUD, each the item's icon with its key number (1-9, 0). The equipped tool is outlined; a count shows when more than one is carried; a key whose item isn't carried is dimmed; empty keys are faint.
- **Keys hold food and water too** (Claude's design, approved): pressing a Tool's key equips it (again puts it away, as now); pressing a food's or water's key eats or drinks one (Food.Consume). Other items can't go on a key.
- **Inventory grid:** icons in rows of eight, each with a big count, sorted as now (category then name); the weight bar across the top. Clicking an item selects it; a panel on the right shows it large with its name, weight, details (freshness, fuel, seed age, food values) and the buttons it has today (the stepper, Drop, Cook/Boil/Split/Refill/Salt, Cancel). The selected item's main use (Equip/Put away, Eat, Drink, Wear/Take off, Sleep) is a button in the panel; double-clicking a square does the same.
- **Setting keys in the inventory:** the same ten squares along the bottom of the inventory screen. Drag an item onto a square to set that key (dragging a set square off the bar clears it); pointing at an item and pressing a number still works.
- Wearing panel and Craft and Build button stay.
- Nothing on screen under size 26 *(Mike's standing rule)*, except the small key number in a corner of a square.

## Non-goals
- Slot-limited carrying (weight stays the rule).
- Mouse-wheel cycling of the keys (the wheel turns things being placed).
- Containers/storage screens (unchanged).

## Anti-goals
- Losing any action the list rows have today.
- A key bar that covers the crosshair, the tool status line, the interaction prompt or the survival bars.
- Old saves losing their key setup.

## Approaches
- **A. Rebuild InventoryScreen's left side as a grid and move the row actions into a selected-item panel; one shared quick-key strip drawn by the HUD and by the inventory screen (chosen).** Keeps all the action logic, just moved.
- B. A new inventory screen beside the old one. Two screens to keep in step.
- C. Keep the list and only add the HUD bar. Not what Mike asked for.

## Left to the builder
Square size, exact panel layout, colours from UiKit's Ledger theme; where exactly the bar sits above the bottom edge (checked against the other HUD pieces in Play Mode).
