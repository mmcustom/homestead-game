# Buried Utilities, Part 1: Conduit and Panels in Trenches - Design

Date: 2026-12-27. Status: approved by Mike for the electrical part ("lets finish the conduit first"); water pipe in trenches is the next round.
Decisions marked *(Mike)* are his; the rest are Claude's calls, open to correction.
Builds on: free digging and trenches (2026-12-27-free-digging-and-trenches-design.md), the power system (E1-E4: Power_System.md, PowerRules, PowerManager,
ElectricianSite) and the powered upgrades (E2: PoweredRules, the Drilled Well's pump).

## 1. Intent

Power already works, but a run is a click: R at the Power Shed, E on a building, cable taken from the pack by the straight-line foot, and a flat brown
strip painted on the grass. Trenches were built so this becomes real work you can see *(Mike)*: dig the trench, lay conduit and wire in it, fill it in,
and only then is the building powered. It follows real practice *(Mike, with a reference photo of grey PVC conduit sweeping out of a trench up a wall into
panels)*.

## 2. Decisions

| Decision | Choice |
|---|---|
| Does a new run need a trench? | **Yes, always** *(Mike)*. Dug end to end, conduit laid and connected, wire pulled, filled; live when wired and filled. |
| Order of work | Panels and conduit with both sweeps mounted and connected **before** the wire is pulled *(Mike, after Playtest A)*; the wire is pulled at either panel, and power waits for the breaker (a switch for now) at both panels *(Mike)*. |
| Where parts come from | The pack, then the barns *(Mike, after Playtest A)*, by the existing build rule (barns within 50 m). |
| How wire travels | In **grey Schedule 40 PVC conduit** laid on the trench floor, with a **long sweep 90** up out of the trench at each end *(Mike's photo)*. |
| What a building gets | **One conduit run per building**, from the Power Shed's main panel to **a panel in that building**; everything powered in the building runs off its panel *(Mike)*. |
| Where the panel goes | **Inside** on a wall where there is room, or a **weatherproof (NEMA 3R) panel outside** on the building's wall where there isn't *(Mike)*. |
| Breakers and amps | **Not this round** *(Mike: "lets just get this first part done")*. The panel is the connection point; the battery and solar budget stays the only limit. Groundwork kept (2.1). |
| Water | **Next round** *(Mike: "lets finish the conduit first")*. PEX from the Drilled Well keeps working exactly as today. |
| Sewer and septic | Not now: nothing in the game makes wastewater yet (the outhouse is a pit). |
| The electrician crew | Digs, lays and fills its own trenches; billed as now plus the new parts. |
| Old saves | Every existing wire run counts as already buried and keeps working; every wired building gets its panel free. |
| Measuring "near" | Within 3 m of a building means of its walls, not its centre; trenches may lie side by side within 3 m of a shared shed (the 1.6 m keep-apart applies away from it); the Kitchen (no walls) takes an outdoor panel on a post. |

### 2.0 Where power comes from *(Mike, after Playtest A)*

A run starts at the Power Shed's main panel **or at the panel of a building that already has power** (its own run): the cabin's panel can feed the
barn's, like a house panel feeding a barn subpanel. The fed building has power only while its source does, and its breaker sits in the source's panel.
A Drilled Well's disconnect feeds nothing. A trench between two buildings neither of which has power yet says so.

**Later, not this round** *(Mike: "i intend on being able to mount solar panels on most of the rooftops for now and eventually on field mounts that
track the sun later")*: rooftop solar arrays on most buildings, and sun-tracking field mounts after that. The runs built here should carry that power
back toward the Power Shed's batteries, so a run is not to be treated as one-way in anything that would block it.

### 2.1 Groundwork for breakers later (Claude's call)

The panel records which loads it feeds (lights, controller, heater, fan, charger, pump) and each run records its length, so a later round can work out
amps per circuit, panel size, wire gauge and voltage drop without redoing this.

## 3. How it plays

### The parts (Trading Post; prices are Claude's working numbers, checked against real 2026 prices when built)

- **PVC Conduit** (1 in, Schedule 40), by the 10 ft stick, about $8.
- **Conduit Sweep** (1 in long sweep 90), about $6; a run takes two.
- **Building Wire**: the existing Buried Cable item, kept by the foot at $1.50 and renamed for what it now is (wire pulled through conduit). Same id, so packs and stores keep it.
- **Load Center** (indoor panel) about $90; **Outdoor Load Center** (NEMA 3R) about $120; **Fused Disconnect** (for the well pump) about $45.

### Fitting a panel

- With the Hammer and the panel in the pack, at the building (as cabin add-ons are laid out): a ghost on the chosen wall, inside or outside. Buildings with
  room inside offer both; small or open ones (greenhouses, hoop houses, the Kitchen) offer outside only (Claude's list, open to change).
- The Power Shed has its **main panel** already (drawn on its wall); runs start there.
- The Drilled Well gets a **Fused Disconnect** on a short post beside it instead of a panel.
- A building's panel feeds everything powered in it: its lights, a greenhouse's controller, heater and fan, and a Battery Charger plugged in within 6 m.

### Where the parts come from *(Mike, after Playtest A: "all of the materials should pull from the barn if its not in my pack")*

Every part of a run (panels, the disconnect, conduit, sweeps, wire) comes from the pack first, then from the barns, by the game's existing build rule
(`WoodManager.Have` / `Spend`: barns within 50 m of the player). The Hammer stays a tool carried in the pack.

### Laying a run, in order *(Mike: "all of the conduit and panels should be mounted and connected, including the sweeps before pulling in the wire")*

1. **Fit the building's panel** (or the well's disconnect). The Power Shed's main panel is already there.
2. Lay out a trench (cable 0.6 m, or a 1.0 m pipe trench, which may carry a conduit run too) from within **3 m** of the Power Shed to within **3 m** of the
   building or the well's disconnect. Several trenches may leave the same shed, side by side, as in the photo.
3. Dig it end to end.
4. **Lay the conduit:** E on one of the dug trench's stakes. The run is worked out from its two ends (shed to a building with its panel fitted, or shed
   to the well's disconnect); it needs both ends' panels in place. It lays the conduit sticks (feet / 10, rounded up) along the whole trench floor and a
   sweep at each end, and connects them up a strut rail into the shed's main panel and into the building's panel (through the wall to an inside panel; up
   the post to the disconnect). No wire yet. The prompt says what is missing and how much.
5. **Pull the wire** at **either panel** (E on the shed's main panel where the run comes in, or on the building's panel) *(Mike: "we should click on the
   either panel to pull in the wire")*, once the conduit is laid and connected at both ends. The wire goes through the conduit from the main panel to the
   building's panel, by the foot (trench length plus the rise at each end).
6. **Fill the trench** (R with the Shovel, as now). Filling can start once the conduit is in, before or after the wire is pulled (Claude's call: real
   conduit is often backfilled and the wire pulled later). Once the trench is back-filled its **stakes and string are gone** *(Mike)*. The stub-ups
   stay on the walls.
7. **Turn on both breakers** *(Mike: "power shouldn't come on until you turn both breakers (or switches for now) on at each panel")*: the run's breaker
   in the shed's main panel and the main breaker in the building's panel, E on each. A new run and a newly fitted panel start **off**. The building is
   powered when the wire is pulled, the trench filled and both are on; turning either off cuts it. (Breaker sizes and amps are still for later: for now
   each is a plain on/off switch.) Runs and panels from older saves count as on.

- A trench with a run laid in it can't be filled over a stretch where nothing is laid; a trench with nothing laid fills as before.
- Taking down a building's panel isn't possible while a run is connected to it.
- One run per building: a building already fed says so.
- The 150 m limit stays (now on the trench's length, not the straight line).

### Taking things away

- Taking down a building takes its panel with it; its run goes dead and stays in the ground.
- A filled run can't be dug up this round.

### The crew

When the electrician wires the homestead (E4), it lays its own trenches, conduit, panels and disconnect, and fills them in. They show as settling ridges
and stub-ups like the player's.

### Old saves

Every existing wire run is kept as buried along its straight line (no trench, nothing to dig), and its painted strip goes. Every building already wired
gets an outdoor panel and stub-up drawn; the well gets its disconnect. Pipe runs are untouched. Nothing stops working.

## 4. Goals, non-goals, anti-goals

- **Goals:** a powered homestead you dug and laid yourself; conduit, sweeps, strut and panels that look right to an electrician; one feeder to a panel per
  building; runs that survive save and load.
- **Non-goals:** water pipe in trenches (next round); breakers, amps, wire gauge or voltage drop; sewer and septic; junction boxes or branching runs;
  digging up a filled run; powering the coop or rabbitry.
- **Anti-goals (fails even if it works):** anything powered in an existing save stops working; a building is powered before its trench is filled; conduit
  or panels float, sink into walls or face the wrong way; the crew leaves open trenches; a run costs parts it didn't use.

## 5. Approaches

- **A (chosen): runs live on trenches.** A trench records the conduit run laid in it, and PowerManager's wire list points at the trench that carries each
  run. Wiring is worked out from the trench's ends. Reuses all of trenches and keeps the power hour as it is.
- B: keep straight-line runs and require a trench "near" them. Simpler, but the trench and the run could disagree, and the conduit couldn't follow the bends.
- C: free-form conduit placed piece by piece, like real work. Most realistic, but far more building and fiddling than the game needs now.

## 6. Art (Claude builds in Blender to real size; one swap point each under Resources/Art)

`util_conduit` (1 in Schedule 40, a 10 ft stick, grey), `util_sweep90` (long sweep), `util_strut` (strut rail with straps), `util_panel_indoor`,
`util_panel_outdoor` (NEMA 3R), `util_disconnect` (with its post). Primitive stand-ins until the models are in.

## 7. Left to the builder

The exact strut and stub-up heights, where on each building's wall the panel spots are, how the conduit follows the ramped trench ends, the prompts'
wording, and the Know-how text.
