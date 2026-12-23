# Free-range livestock: design

Date: 2026-12-22. Status: **approved by Mike 2026-12-22**; plan in `docs/superpowers/plans/2026-12-22-free-range-livestock.md`. Decisions marked *(Mike)* are his; everything else is Claude's call, for Mike to correct. All numbers are a first pass and live in one rules file so they can be tuned after playtesting.

## Why

Today the chickens never leave their 2.4 m wire run, and the goats stay inside the fence ring around their shed unless one hops a wattle fence. Mike wants the animals out around the homestead the way they would be on a real place, finding part of their own food, with the real costs that come with it *(Mike: "as real as we can make it")*.

## Goals

- **Chickens and goats can free-range now** *(Mike)*. Rabbits do not *(Mike: "maybe not rabbits")*; they keep their rabbitry and fenced run as built.
- **Peafowl, sheep and cows will free-range later** *(Mike)*, so the system is shared and each animal is a row of settings, not new code.
- **Optional, day by day** *(Mike)*: some days you let them roam, other days you keep them in their run or pen.
- **They come home on their own in the evening** to their roost, nest or shed for shelter, food and water *(Mike)*. No herding chore.
- **The real trade-off** *(Mike)*: free-ranging saves bought feed, and costs more predator losses, garden damage, hidden eggs (chickens) and browsed young trees (goats).

## Non-goals

- Rabbits free-ranging.
- Herding, a dog, or calling animals by hand.
- Animals leaving the property, or getting lost for good.
- New things to buy at the Trading Post (nothing new is needed; if something is added later, it is sold there per the standing rule).
- Tree guards or fencing single saplings (worth noting for later; see Left for later).

## Anti-goals

- **A "kept in" day is exactly today's game.** With free range off, nothing about the coop, run, pen, predators or feed changes.
- **Never stuck.** An animal that can't find a path keeps to the ground near home; at dusk any animal that can't walk home is placed home.
- **No herding work required** to get them back each night.
- **No frame hitches.** Wandering animals use the same light movement code the run and pen already use; no pathfinding grid.
- **On-screen text stays short** (at most 3 lines, nothing under size 26), since Mike has trouble reading small text.

## Approaches considered

- **A. One shared free-range system (chosen by Mike).** One rules table (`FreeRangeRules`) with a row per animal kind, and one roaming behaviour that the flock and herd views use when free range is on. Goats' existing loose-goat wandering, garden nibbling and coming home become part of it. More work now; each later animal costs almost nothing.
- B. Extend the chickens and the goats separately. Quickest for two animals, but peafowl, sheep and cows would each need their own copy.
- C. Free range as a big invisible pen with its own forage. Cheapest, but no animal actually reaches the garden or the saplings, which loses the realism Mike asked for.

## How it plays

### The switch *(Mike: optional, day by day)*

- The coop screen and the goat shed screen each get a **Free range** button: *On* or *Off*. Claude's call: it stays as set until changed, so "let them out today" is one click and stays that way until you keep them in. The header says "Free range" or "In the run" / "In the pen".
- It acts in the morning: when the door opens (by hand or the Automatic Coop Door), free-range animals walk out of the run or pen into their range instead of staying in it. Turning it on mid-day lets them out within the hour; turning it off brings them back within the hour.
- A shut door still keeps everyone in, as now.

### The range

- Each animal wanders within its **range** of home: chickens 30 m from the coop, goats 40 m from the shed (Claude's numbers, roughly real behaviour).
- They walk to random spots on open ground in the range, then peck, graze, browse or stand (the same animations used now). They keep off water, out of buildings and off the cabin's footprint.
- **Fences stop them:** a closed fence ring is a wall to a free-range animal, so fencing off the garden or the woodlot works. Goats still hop wattle, as loose goats do now; deer fence stops them. Chickens are stopped by any closed ring (Claude's call: real hens rarely bother flying into a fenced bed when there is food outside).

### Who goes out (Claude's calls)

- **Stay home:** a sick or hurt animal, a hen sitting in the nest box, a goat on the Milk Stand or at the Gambrel, and anything being butchered.
- **Follow their mother:** chicks under 6 weeks and goat kids under 60 days go where she goes.
- **Worked out by the hour, not by where they're drawn:** food found, garden scratching, sapling browsing, hawks and hidden nests are worked out in the hourly livestock tick from home and the range (as the loose goat's nibbling already works from its spot). The drawn animals are only how it looks, so sleeping, time away and the player being far off all work the same.

### Coming home *(Mike)*

- **Chickens** head for the coop from 7 p.m. and are in by 7:30, as now. The Automatic Coop Door still shuts at 8 p.m.
- **Goats** head for the shed at 7 p.m. and stand in it by 7:30, as now.
- **If the door is shut on them** (you shut it early), they wait outside the door, and anything still out after dark is at risk from the night predator (fox for birds, coyote for goats). Open the door and they go in.
- A walking-home animal that can't reach home by 7:30 is placed home (never stuck).

### Food *(Mike: the trade-off)*

Free-range animals find part of their own food, so they eat less of what you buy or put by. The rest comes from the feeder, rack or pen as now.

| Season | Chickens: share of feed found outside | Goats: kg a day found by browsing (of 2 kg) |
|---|---|---|
| Spring | 1/3 | 1.6 |
| Summer | 1/3 | 1.8 |
| Fall | 1/3 | 1.2 |
| Winter | 1/10 | 0.2 |

On a free-range day goats are out of the pen, so they browse first and then eat Hay from the rack; pen grass isn't eaten that day and keeps growing. Water still comes from the waterer and trough (Claude's call: no natural water source counting yet).

### Trouble *(Mike: the trade-off, "as real as we can make it")*

**Chickens**
- **Hawks:** on a free-range day the hawk chance is 1 in 4 instead of 1 in 7. A grown rooster still halves it. Run Netting doesn't help birds out in the open. The hawk's banner says "from the yard" instead of "from the run".
- **Foxes:** none by day. At night, only birds still outside (door shut on them, or a hen sitting a hidden nest) are at risk; the closed coop is safe, as now.
- **Garden:** each daylight hour a free-range bird near an unfenced, planted garden bed has a chance to scratch it: a small bite (a quarter of a deer's), with a banner every few hours, as the loose goat's nibbling works. Fenced beds are safe.
- **Hidden nests:** on a free-range day each laying hen has a 1 in 10 chance to lay outside instead of in the nest box. Her hidden nest is a spot in the range (in long grass or under brush where there is some) holding up to 12 eggs. You find it by looking (a small clutch drawn on the ground), and E picks the eggs up. Eggs in a hidden nest age as they do in the nest box rules and spoil after 14 days, when the nest is gone.
- **Going broody outside:** in the broody season, a hidden nest with 6 or more eggs can get a sitting hen by the same rules as the nest box. She stays out at night on it, so the fox can take her. Chicks that hatch walk back to the coop with her.

**Goats**
- **Garden:** a free-range goat nibbles unfenced crops within reach each daylight hour exactly as a loose goat does now (half a deer's bite; deer fence keeps it out).
- **Young trees** *(Mike: as real as we can make it)*: once a day, each free-range goat has an even chance to browse one growing sapling (a regrowing tree in its range below half grown, before it swallows the stump). A small sapling (under day 35 of regrowth) is eaten back to a fresh sprout; a bigger one loses 14 days of growth. Trees past half grown are too tall to hurt. A banner says so once a day at most. Fence the woodlot to keep them out.
- **Coyotes:** none by day. At night only goats still outside are at risk; the closed shed or a goat-proof pen keeps the rest safe, as now.
- **Escapes:** a free-range goat is already out, so the hop-the-fence roll is skipped on free-range days.

### Screens and words

- Coop screen: the Free range button, the header state, and a line when a hen is laying out ("A hen is laying outside").
- Shed screen: the Free range button and header state.
- Journal know-how: a new entry, "Free-Ranging Your Animals", and updates to Keeping Chickens and the goat entries, per the standing rule that know-how stays current. Banners stay at most 3 short lines.

## Saving

- The switch: `cropFlags` bit 8 on the coop (bits 1, 2, 4 are taken) and bit 4 on the goat shed (1 and 2 are taken). Old saves load with free range off.
- Hidden nests: a new list in the livestock save (position, coop id, eggs with their ages, sitting hen id). Old saves load with none.
- Animal positions out in the range are not saved; on load, free-range animals start near home.

## For later animals

Each kind is one row in `FreeRangeRules`: range (m), home, come-home hour, food found by season, what it damages (garden bite, saplings, none), day predator and chance, night predator. Peafowl, sheep and cows add a row when they arrive, plus anything truly their own (peafowl roosting in trees, for instance) designed then.

## Build order (Claude's call)

1. **FR1, the shared system and chickens:** the rules table, the roaming behaviour, the switch, coming home, feed, hawks and night risk, garden scratching, hidden nests and sitting outside, saving, know-how.
2. **FR2, goats:** plug the goats in (moving the loose-goat wandering onto the shared behaviour), browse feeding, sapling browsing, night risk, skipped escapes, know-how.

Each slice is tested (EditMode tests for the rules) and playtested by Mike before the next.

## Left to the builder

- Exact animation choices and walking pace in the range (reuse the run and pen's).
- How the "open ground" spots are picked (sampled around home, rejected if on water, inside a building or a closed fence ring the animal can't enter).
- Banner wording, within the 3-line limit.
- Art: none needed. A hidden nest is drawn from the existing egg look; a swap point for a nest prefab is provided, per the standing rule.

## Left for later

- Tree guards or a fence ring around single saplings.
- Natural water (ponds, the creek) counting toward drinking.
- Peafowl, sheep and cows rows.
