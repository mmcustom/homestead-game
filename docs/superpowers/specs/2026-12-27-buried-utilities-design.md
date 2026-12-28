# Buried Utilities: Conduit, Panels and Pipe in Trenches - Design

Date: 2026-12-27. Status: written for Mike's review. Decisions marked *(Mike)* are his; the rest are Claude's calls, open to correction.
Builds on: free digging and trenches (2026-12-27-free-digging-and-trenches-design.md), the power system (E1-E4: Power_System.md, PowerRules, PowerManager,
ElectricianSite) and the powered upgrades (E2: PoweredRules, the Drilled Well's pump and PEX pipe).

## 1. Intent

Power and water already work, but a run is a click: R at the Power Shed, E on a building, cable taken from the pack by the straight-line foot, and a
flat brown strip painted on the grass. Pipe from the Drilled Well is the same. Trenches were built so these become real work you can see *(Mike)*: dig
the trench, lay conduit and wire (or PEX) in it, fill it in, and only then is the building powered or the fitting plumbed. The electrical side follows
real practice *(Mike, with a reference photo of grey PVC conduit sweeping out of a trench up a wall into panels)*.

## 2. Decisions

| Decision | Choice |
|---|---|
| Does a new run need a trench? | **Yes, always** *(Mike)*. Dug end to end, laid, filled; live when filled. |
| How wire travels | In **grey Schedule 40 PVC conduit** laid on the trench floor, with a **long sweep 90** up out of the trench at each end *(Mike's photo)*. |
| What a building gets | **One conduit run per building**, from the Power Shed's main panel to **a panel in that building**; everything powered in the building runs off its panel *(Mike)*. |
| Where the panel goes | **Inside** on a wall where there is room, or a **weatherproof (NEMA 3R) panel outside** on the building's wall where there isn't *(Mike)*. |
| Breakers and amps | **Not this round** *(Mike: "lets just get this first part done")*. The panel is the connection point; the battery and solar budget stays the only limit. Groundwork kept (2.1). |
| Water | **PEX in a pipe trench** (1.0 m, below frost), rising at the fitting. No conduit for water. |
| Sewer and septic | Not this round: nothing in the game makes wastewater yet (the outhouse is a pit). |
| The electrician crew | Digs, lays and fills its own trenches; billed as now. |
| Old saves | Every existing wire and pipe run counts as already buried and keeps working; every wired building gets its panel free. |

### 2.1 Groundwork for breakers later (Claude's call)

The panel records which loads it feeds (lights, controller, heater, fan, charger, pump) and each run records its length, so a later round can work out
amps per circuit, panel size, wire gauge and voltage drop without redoing this.

## 3. How it plays

### The parts (Trading Post; prices are Claude's working numbers, checked against real 2026 prices when built)

- **PVC Conduit** (1 in, Schedule 40), by the 10 ft stick, about $8.
- **Conduit Sweep** (1 in long sweep 90), about $6; a run takes two.
- **Building Wire**: the existing Buried Cable item, kept by the foot at $1.50 and renamed for what it now is (wire pulled through conduit). Same id, so packs and stores keep it.
- **Load Center** (indoor panel) about $90; **Outdoor Load Center** (NEMA 3R) about $120; **Fused Disconnect** (for the well pump) about $45.
- PEX Pipe stays as it is ($0.60 a foot).

### Fitting a panel

- Hammer, from the Build tab or R with the panel in the pack at the building (as cabin add-ons are laid out): a ghost on the chosen wall, inside or outside.
  Buildings with room inside offer both; small or crowded ones (greenhouses, hoop houses, the Kitchen's open roof) offer outside only (Claude's list,
  open to change).
- The Power Shed has its **main panel** already (drawn on its wall); runs start there.
- The Drilled Well gets a **Fused Disconnect** on a short post beside it instead of a panel.
- A building's panel feeds everything powered in it: its lights, a greenhouse's controller, heater and fan, and a Battery Charger plugged in within 6 m.

### Laying a run

1. Lay out a trench (cable 0.6 m or pipe 1.0 m) from within **3 m** of the Power Shed (or Drilled Well) to within **3 m** of the building (or fitting).
   Trenches may now **share an end**: several can leave the same shed or well, side by side, as in the photo.
2. Dig it end to end.
3. Stand in or beside it with the parts in the pack and press **R on the trench**: the run is worked out from its two ends (shed to a building with its panel
   fitted; well to a Hose Bib, Hose Reel or Sink; shed to the well's disconnect), and laid along the whole trench: conduit sticks (feet / 10, rounded up),
   two sweeps and the wire by the foot (trench length plus the rise at each end), or PEX by the foot. The prompt says what is missing and how much.
4. You see it on the trench floor: grey conduit, or PEX, sweeping up at each end. At each end the conduit rises a short way up the wall on a strut rail into
   the panel (or through the wall to an inside panel; up the post to the disconnect).
5. **Fill the trench** (R with the Shovel, as now). When the last stretch is filled the building is powered (or the fitting plumbed). The stub-ups stay on the walls.

- A trench meant for a run can't be filled over an empty stretch once laying has begun; a trench with nothing laid fills as before.
- A **pipe trench may carry a conduit run too** (shed to well, beside the PEX), one of each at most.
- One run per building: a building already fed says so.
- The 150 m limit stays (now on the trench's length, not the straight line).

### Taking things away

- Taking down a building or fitting takes its panel or riser with it; its run goes dead and stays in the ground.
- A filled run can't be dug up this round.

### The crew

When the electrician wires the homestead (E4), it lays its own trenches, conduit, panels and disconnect, and fills them in. They show as settling ridges
and stub-ups like the player's. Billing as now, plus the new parts.

### Old saves

Every existing run is kept as buried along its straight line (no trench, nothing to dig), and the painted strip goes. Every building already wired gets a
panel (outside, the weatherproof kind) and stub-ups drawn; the well gets its disconnect. Nothing stops working.

## 4. Goals, non-goals, anti-goals

- **Goals:** a powered or plumbed homestead you dug and laid yourself; conduit, sweeps, strut and panels that look right to an electrician; one feeder to a
  panel per building; runs that survive save and load.
- **Non-goals:** breakers, amps, wire gauge or voltage drop; sewer and septic; junction boxes or branching runs; digging up a filled run; powering the coop
  or rabbitry; indoor sinks.
- **Anti-goals (fails even if it works):** anything wired or plumbed in an existing save stops working; a building is powered before its trench is
  filled; conduit or panels float, sink into walls or face the wrong way; the crew leaves open trenches; a run costs parts it didn't use.

## 5. Approaches

- **A (chosen): runs live on trenches.** A trench gets what is laid in it (conduit run, pipe), and PowerManager's wire and pipe lists point at the trench
  that carries them. Wiring and plumbing are worked out from the trench's ends. Reuses all of trenches and keeps the power hour as it is.
- B: keep straight-line runs and require a trench "near" them. Simpler, but the trench and the run could disagree, and the conduit couldn't follow the bends.
- C: free-form conduit placed piece by piece, like real work. Most realistic, but far more building and fiddling than the game needs now.

## 6. Art (Claude builds in Blender to real size; one swap point each under Resources/Art)

`util_conduit` (1 in Schedule 40, a 10 ft stick, grey), `util_sweep90` (long sweep), `util_strut` (strut rail with straps), `util_panel_indoor`,
`util_panel_outdoor` (NEMA 3R), `util_disconnect` (with its post), and PEX (blue/red) drawn from the existing pipe colours. Primitive stand-ins until
the models are in.

## 7. Left to the builder

The exact strut and stub-up heights, where on each building's wall the panel spots are, how the conduit follows the ramped trench ends, the prompts'
wording, and the Know-how text.
