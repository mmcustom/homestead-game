# Homestead
## Power System v1.0

Status: Design Draft — Future, not blocking Alpha 0.1

---

# Purpose

Covers electricity generation, storage, and consumption for the homestead: gas generators, solar, and wind as generation options; battery banks for storage; and the sizing math that ties them to whatever actually needs power.

**Added 2026-10-03 (Mike):** "here's where we need to do some research and math, to figure out the correct sizes of gas generators or solar or wind generators and battery banks to supply correct amounts of energy to use for everything that requires electricity, when we get to that point." Mike's own framing — "when we get to that point" — scopes this as research to have ready, not a build request. Nothing in Alpha 0.1 requires electricity today; this document exists so the sizing is already worked out, grounded in real numbers, by the time a system actually needs power.

---

# Core Philosophy

Electricity is a late-homestead upgrade, not a starting assumption — consistent with Housing progression (Building_Housing_System.md): a Small Cabin has none, a Large Cabin's indoor running water is already explicitly conditional on "equipment working properly" (a likely electric well pump), and a Workshop or Farmhouse is where real loads (power tools, refrigeration, a washing machine) would first make sense.

The player should face the same real trade-off an actual off-grid homesteader does: generation and storage both cost real money/materials and scale with how much is actually being run, not an abstract unlocked tier. Oversizing wastes resources; undersizing means a generator that can't start the well pump, or lights that go out overnight.

Three generation methods, not one, so the player chooses based on their situation — same way Weather_System.md already gives Wind a real mechanical role, Solar depends on clear skies, and a gas generator trades fuel consumption for reliability regardless of weather.

---

# When This Applies

Nothing today needs power. The first real electrical load in the existing design is the Large Cabin's indoor running water pump (Building_Housing_System.md: "it only works if water reserves are full and equipment is working properly" — "equipment" is that pump). Building_Housing_System.md's existing Utility Structures list already names **Well House, Windmill, and Solar Shed** — this document is what gives Windmill and Solar Shed (and a new Gas Generator option alongside them) their actual numbers once Building/Housing reaches that tier. A Workshop ("tool maintenance, equipment repair") would be the next real load (power tools), and a Farmhouse ("maximum comfort... large storage capacity") is where a full appliance set — refrigeration, a washing machine, full interior lighting — would land.

Nothing here is sent to Claude Code as a build task yet. This is design math to have ready.

---

# Load Tiers

Matched to Building_Housing_System.md's existing progression, using real-world off-grid load data as the anchor (see Sources):

| Homestead tier | Real-world equivalent | Daily load | What's drawing power |
|---|---|---|---|
| Large Cabin | Weekend/minimal cabin | ~1–2 kWh/day | Well pump (intermittent, ~1,500W peak), a few interior lights |
| Cottage / Workshop | Year-round cabin | ~6–8 kWh/day | Above, plus Workshop power tools, more lighting, device/Flashlight battery charging |
| Farmhouse | Full homestead | ~15–20 kWh/day | Above, plus refrigeration (~1,500 Wh/day for a compressor fridge), a washing machine, a fuller lighting circuit |

These are starting proposals for Claude Code's balancing pass, not locked numbers — same status as every other first-pass figure in this doc set.

---

# Sizing Methodology

Standard off-grid sizing math (see Sources for the real-world formulas this reuses directly):

**1. Daily load, in watt-hours (Wh):** for every powered item, `watts × hours/day = Wh/day`, summed across everything that might run. Add a 20–25% margin for system losses (inverter standby draw, wiring, battery round-trip inefficiency).

**2. Battery bank capacity:** `daily Wh × days of autonomy ÷ depth of discharge = usable Ah` at the system's battery voltage. 2–3 days of autonomy is the real-world standard for a grid-independent cabin — enough to ride out a cloudy stretch without needing the generator. Example at the Large Cabin tier: 1,500 Wh/day × 2.5 days = 3,750 Wh needed; at a 90% depth of discharge (lithium-type), that's about 4,170 Wh of rated battery capacity.

**3. Solar array sizing:** `daily Wh ÷ (peak sun hours × system efficiency) = panel wattage`. System efficiency is typically ~80% (wiring, inverter, dirty panels, imperfect angle). At 4 peak sun hours (a reasonable mid-latitude average) and the Large Cabin's 1,500 Wh/day: 1,500 ÷ (4 × 0.8) ≈ 470W of panels.

**4. Wind turbine sizing:** rated-power turbines produce roughly their capacity factor (~42% for a modern small turbine) of their rating, continuously. A 1 kW turbine averages ~307 kWh/month (~10 kWh/day) — far more than the Large Cabin tier needs on its own, meaning even a small turbine is oversized for an early homestead and makes more sense once the Farmhouse tier's bigger loads exist, or as a supplement alongside solar rather than the sole source. Wind also depends on the property actually being windy enough — tie turbine output to Weather_System.md's existing Wind value rather than a flat number, so a calm stretch produces less, same as a cloudy stretch cuts solar.

**5. Generator sizing (backup, not primary):** sized to the **peak simultaneous load**, not the daily total — the well pump's 1,500W starting surge matters more than its average draw. A 3–5 kW dual-fuel or propane generator covers every tier in the table above with headroom, used as backup for cloudy/calm stretches rather than running continuously (real-world rule of thumb: 30–60 generator-hours per year for a solar-primary system). This is the option that doesn't depend on weather at all, at the cost of needing fuel (a new consumable — Gasoline or Propane, sourced from the Trading Post, same pattern as Lumber).

**6. Inverter sizing:** sized to the highest load ever running at once (not the daily total), with headroom for a motor's starting surge — a well pump's ~1,500W running draw might briefly surge toward 3,000W on startup, so the inverter needs to cover the surge, not just the steady draw.

---

# Generation Options

## Gas Generator

Reliable regardless of weather, at the cost of a fuel supply chain (Gasoline/Propane, new consumables — not yet in Item_Data.md). Proposed as the default backup for whichever primary source (solar or wind) the player builds, sized per the methodology above (3–5 kW typical, covering every tier through Farmhouse with headroom). Fits the existing Trading Post pattern for a consumable the player can buy rather than produce.

## Solar (Solar Shed)

Already named as a Utility Structure in Building_Housing_System.md — this gives it real numbers. Output scales with Weather_System.md's existing weather state (less on an overcast day, consistent with how Weather already affects other systems) rather than a flat rate. Panel wattage sized per the methodology above for whichever tier the player is building toward.

## Wind (Windmill)

Also already named as a Utility Structure. Output tied to Weather_System.md's existing Wind value rather than a flat rate, same as Solar ties to cloud cover — a calm day produces little, a windy one produces more. Oversized relative to the Large Cabin tier's needs even at a small 1 kW rating, so most useful once Farmhouse-tier loads exist, or as a supplement running alongside Solar rather than the sole source.

---

# Battery Bank

A new storage structure (parallel to the existing primitive storage piles' "offload point" pattern, but for stored energy rather than physical goods), sized per the Sizing Methodology's battery formula above. Chemistry (lead-acid/AGM vs. lithium/LiFePO4) is a game-balance call for Claude Code when this is actually built — real lithium is lighter, more efficient, and more expensive, which is a natural fit for this project's existing tiered-quality pattern (the same ascending-quality shape as wood species: Pine → Birch → Oak → Walnut, or water quality Excellent → Unsafe) rather than a single fixed spec.

---

# What Draws Power (first-pass list)

Not locked — update as the systems they belong to get built:

- Large Cabin / Large Cabin+ indoor running water pump (Building_Housing_System.md) — the first real load, ~1,500W peak, intermittent.
- Interior lighting, once Building/Housing has a real interior (vs. the current single-collider-shell simplification noted for Small Cabin).
- Flashlight battery charging (Core_Survival_System.md's new Portable Lighting section — Flashlight is Future, gated on this doc defining a battery item).
- Workshop power tools, once Workshop is built.
- Refrigeration (an Icebox/Root Cellar upgrade), a washing machine, and similar Farmhouse-tier appliances.

---

# Design Rules

1. Nothing in Alpha 0.1 requires power — this system stays Future until Building/Housing reaches a tier (Large Cabin or above) that actually needs it.

2. Generation sizing always follows real consumption, not the other way around — figure out the load first (Sizing Methodology step 1), then size generation and storage to match, same as a real off-grid system.

3. Weather-dependent sources (Solar, Wind) tie into Weather_System.md's existing weather/wind state rather than producing a flat rate — a calm, overcast stretch should visibly affect output, giving the generator (or stored battery capacity) a real reason to exist.

4. A gas generator is backup, not a primary source, in every tier this doc covers — matches the real-world rule of thumb this research is grounded in (30–60 generator-hours/year for a solar-primary system).

5. Figures in this doc (load tiers, panel/battery/generator sizes) are a first-pass research baseline, not locked numbers — same propose-then-confirm status as every other number in this doc set, to be tuned once there's something in Unity to playtest against.

---

# Cross-References

- Building_Housing_System.md — Large Cabin's conditional indoor running water (the first real load), and the existing Utility Structures list (Well House, Windmill, Solar Shed) this doc gives real numbers to.
- Weather_System.md — Wind value (Windmill output) and cloud/weather state (Solar output).
- Core_Survival_System.md — Portable Lighting (Flashlight is gated on this doc defining a battery item).
- Item_Data.md — Gasoline/Propane and battery items are new-item gaps, not yet added (nothing buildable yet to need them).

---

# Sources

Real-world off-grid sizing data and formulas this document's numbers are grounded in:

- [Off-Grid Solar for Homesteads and Cabins: What You Actually Need (2026 Guide)](https://www.howtogosolar.org/off-grid-solar-homestead/)
- [Complete Off-Grid Cabin Power Setup (2026): Three Full Builds](https://www.offgridbenchmark.com/guides/complete-off-grid-cabin-power-setup/)
- [Off-Grid Daily Energy Needs: How to Calculate](https://voltcalcs.com/blog/off-grid-load-calculation-guide)
- [Small Wind Turbine Size by Power Rating (With Charts)](https://www.attainablehome.com/small-wind-turbine-size-by-power-rating/)

---

# Mike's answers (2026-11-28): the first power system

1. **What it runs first:** the Greenhouse Thermostat Controller, an electric pump on the Drilled Well, electric lights, Workshop power tools, and battery-powered (cordless) hand tools: a Chainsaw, an Impact Driver, a Circular Saw and a Work Light (a generic brand, no real names).
2. **Sources:** solar panels and a battery bank, with a gas generator as backup (Gasoline is already in the game). Wind comes in a later slice.
3. **Depth:** a real energy budget. Every game hour the panels make watt-hours by the sun and the cloud, the batteries store them, each powered thing draws its real watts, and the generator starts by itself when the batteries run low.
4. **Getting it:** buy the pieces and install them yourself, or hire an electrician by phone to do it all (more money, less work).
5. **Wiring:** run it yourself. Buried outdoor cable, bought by the foot: with a Wire Spool in hand, click the Power Shed, then the thing to power; a shallow trench line shows, and a longer run takes more cable.
6. **Panels:** ground racks on open, sunny ground (trees that shade them cut their output). Roof mounts on the Pole Barn come later.
7. **Buying:** pieces that add up, not kits: 400 W panels, 5 kWh battery modules, one inverter and a generator, sized to what is run; the Power panel shows whether it is enough.
8. **Cordless tools:** they take battery packs, which recharge in a Charger wired to the system (it shows as a load).
9. **Watching it:** both a Power app on the phone and a panel at the Power Shed (E): battery charge, what is making power and what is using it, and the generator's fuel.

# Real prices (checked 2026-11-28)

| Piece | Real price | Notes |
|---|---|---|
| 400 W solar panel | $200 to $350 each for small DIY jobs ($0.80 to $1.40 a watt) | game: $260 |
| 5.12 kWh LiFePO4 rack battery | $212 to $253 a kWh; one well-known 48 V 100 Ah module $1,199 | game: $1,200 |
| Off-grid inverter/charger | 3 kW about $700; 6 kW (8 kW of solar input) about $1,550 | game: one 6 kW, $1,550 |
| 10/2 UF-B buried cable | $1.20 to $2.71 a foot | game: $1.50 a foot |
| 5,000 W gasoline generator | about $1,100 to $1,800; 0.4 to 0.7 gal an hour at half load | game: $1,200, 0.55 gal (2.1 L) an hour at half load |
| Installed solar (an electrician) | small systems $2.50 to $3.50 a watt installed | the hire price is built from this |

# Slices (proposed)

- **E1, the power system:** the Power Shed (the inverter, with battery modules stored in it), Solar Panel Racks, the Generator, the Wire Spool and buried runs, the hourly energy budget, the Power app and the shed's panel, and the first load: electric lights in the cabin, the Pole Barn and the greenhouses, on from dusk.
- **E2, powered upgrades:** the Greenhouse Thermostat Controller and the Drilled Well's electric pump.
- **E3, power tools:** the Charger and battery packs, the cordless Chainsaw, Impact Driver, Circular Saw and Work Light, and Workshop power tools.
- **E4, the electrician:** hire the whole system by phone.
- **Later (after E3 and E4), cabin heat:** heat upgrades for the Small Cabin's campfire and hearth (Mike, 2026-11-28): a wood stove (fed with wood and relit by hand if it goes out), better hearth and campfire pieces, a Propane Heater and an Electric Heater. To be designed with Mike when it comes up.
- **Later, larger cabins and modern homes:** an indoor kitchen sink with running water belongs to those (Mike, 2026-11-28).
# As built: slice E1 (2026-11-28, awaiting Mike's play-test)

**The parts (Trading Post, Stocked, at the real prices above):** Solar Panel (400 W, $260), Battery Module (5.12 kWh, $1,200), Power Inverter (6,000 W, $1,550), Generator (5,000 W, $1,200) and Buried Cable ($1.50 a foot). Each has an Inventory tip, and buying them is booked under "Bought: building materials" in the ledger.

**The three structures (Build tab, under Other):**
- **Power Shed:** 1 Power Inverter + 12 Lumber, needs the Hammer. R installs Battery Modules from the pack (up to 8). E opens the shed's power panel. R with nothing to install starts or stops laying cable from it.
- **Solar Rack:** 6 Lumber, needs the Hammer. R mounts Solar Panels (up to 4; the rack shows each one). Trees within 12 m shade it, 15% a tree, at most 90%.
- **Generator:** placed from 1 Generator. R loads Gasoline cans (up to 5). It starts by itself below 20% charge and stops above 80%, burning 0.25 gal an hour idling up to 0.85 gal at full load.
- Dismantling returns what is inside, and the Inverter and Generator come back whole.

**Wiring:** start at the Power Shed (R), walk to a building and press E. The run takes Buried Cable from the pack by the foot (metres x 3.28, rounded up; 150 m at most), and a trench line is drawn. These buildings can be wired: the Cabin, the Pole Barns, the walk-in greenhouses, the Workshop, the Potter's Shed, the Smithy and the Kitchen.

**The hourly budget (PowerRules.Hour):** panels make panels x 400 W x 0.8 x sun height^2 x clear sky x (1 - shade) watt-hours. Batteries are kept above 10%. No inverter, or more than 6,000 W of load, means no power. When the batteries can't carry the load, the loads go off and whatever comes in still charges them.

**The first load, lights:** every wired building gets electric lights from dusk to 10:30 pm and from 5:30 am to sunrise, while the system has power.

**Watching it:** the phone's new Power app (after Market) and the shed's panel both show charge, solar, generator, load and fuel.

**Know-how:** entry 38, "Power: Solar, Batteries and the Generator", unlocked by placing a Power Shed.

**Art:** structure_powershed, structure_solarrack (Panel_1 to Panel_4), structure_generator, and the five item models; build and item icons rendered. The icon renderer now keeps the long Solar Rack in the usual front view (ItemIconRenderer.SeenAsBuilding).

**Tests:** PowerE1Tests (11), and the count tests: 100 PileKinds ending with Generator, 38 know-how entries, 170 market rows, 99 stocked, 91 sell back, 62 in the Stocked group, and the phone's ten apps.

**Not in E1 (the later slices):** the Thermostat Controller and well pump (E2), the cordless tools and Charger (E3), and hiring an electrician (E4).
# Mike's answers (2026-11-28): slice E2, powered upgrades

1. **Thermostat Controller:** both. Once wired, it runs the greenhouse's existing gear (opens and closes the Vent Openers, switches the stove or Propane Heater) AND it switches a new Electric Heater and a Circulation Fan.
2. **Settings:** simple targets. E opens a small panel: a heat-below and a vent-above temperature with +/- buttons, and on/off.
3. **Well pump:** running water plus a tap. With an electric pump and a pressure tank on the Drilled Well, the hose bibs, hose reels and drip lines run from the well with no hand pumping, and a Sink & Faucet gives clean drinking water.
4. **Plumbing:** lay a water line, like the power cable: buried PEX pipe bought by the foot, from the well to each bib or sink.
5. **The sink:** a Sink & Faucet you can install in the Cabin or the Kitchen.
6. **Power draw:** real figures. The pump about 1,000 W while it runs (only when water is used), the controller a few watts, the Electric Heater 1,500 W and the fan about 50 W.
7. **No power:** fall back to manual. The pitcher pump still works by hand, and the greenhouse gear goes back to hand control.
# As built: slice E2 (2026-11-28, awaiting Mike's play-test)

**The parts (Trading Post, Stocked):** Thermostat Controller ($180), Electric Heater ($90), Circulation Fan ($60), Well Pump with its pressure tank ($950), PEX Pipe ($0.60 a foot) and Sink & Faucet ($180). The greenhouse gear is booked as other goods, and the plumbing as building materials.

**Thermostat Controller (Build tab, Other; Hammer):** it snaps to the middle of the back wall inside any Hoop House or Glass Greenhouse, one per house. With the greenhouse wired from the Power Shed and the system powered:
- It opens the vents (or a Hoop House's sides) when the house would reach its vent setting with them shut, and shuts them 4 C below it. It runs after the wax Vent Openers each hour, so it has the last word.
- Every stove, Propane Heater and Electric Heater in the house that is lit or on holds the controller's heat setting instead of its own (8 C stove, 5 C propane, 5 C electric). The wood stove still needs its Firewood.
- E opens its panel, and the mouse is free while it is open: heat-below and vent-above, each with - and + buttons, and On/Off. Heat-below runs from 0 to 20 C (default 10), and vent-above from 15 to 35 C (default 27). The two stay at least 4 C apart. E, Esc or walking away closes the panel.
- R with a Circulation Fan fits the fan, which shows above the controller. It runs whenever the house is at or above the vent setting and cools the house 3 C more (50 W).
- It draws 5 W itself.

**Electric Heater (Build tab, Other; Hammer):** it goes in the heater spot, the same spot as the stove and the Propane Heater. E turns it on. It needs no fuel. While its greenhouse is wired and powered, it heats to 5 C, or to the controller's setting. It adds at most 8, 5 or 3 C in a small, medium or large house, a third to half what propane gives. It draws 1,500 W times the share of full output it uses.

**Well Pump:**
- R at a Drilled Well with a pump in your pack fits it. A blue pressure tank then stands beside the well, and the well can be wired from the Power Shed.
- R at the well then starts laying PEX Pipe, and E on a Hose Bib, a Hose Reel or a Sink & Faucet plumbs it. The pipe is bought by the foot, up to 150 m a run, and draws as a darker trench line than the cable.
- A plumbed fitting draws from the pumped well first, however far away it is, including its morning drip timer. The well's 1,000 L buffer and its recovery still limit how much there is.
- The pump uses 1,000 W while the water runs: 40 L a minute, about 0.42 Wh a litre.

**Outdoor Sink (built from a Sink & Faucet; Build tab, Other; Hammer):** a free-standing utility sink on open ground (Mike, 2026-11-28: an indoor kitchen sink waits for the larger cabins and modern homes). Plumbed from a powered, pumped well, E fills the Bucket or Canteen in hand with excellent water, or gives you a drink. The Kitchen's Slop Sink can be plumbed the same way, and then its E runs the tap; without power it is the plain slop sink again.

**No power:** the controller, the fan and the Electric Heater stop. The vents and other heaters stay as they are, for you to work by hand. Plumbed fittings fall back to any barrel or pump within 15 m. The pitcher pump on the Drilled Well still pumps by hand.

**The power hour:** things that run only part of the hour (the pump, the heater, the controller and the fan) add their watt-hours to the next hour's load (PowerState.pendingWh). The shed panel and phone show the last hour's total and list the plumbed fittings.

**Saves:** the pipes and pending load are saved with the power state. The controller's settings are saved on its pile: heat in litres and vent in hopperWater, offset by 50. The pump is a flag on the Drilled Well (cropFlags bit 256). Older saves load with no pipes and default settings.

**Know-how:** entry 39, "Powered Upgrades: Thermostat, Heater and Running Water", unlocked by building any of the three, fitting a pump, or laying pipe.

**Art:** structure_thermostatcontroller (with its Fan child), structure_electricheater (with State_Burning), structure_sinkfaucet, and the six item models. item_well_pump is also the tank beside the well. Build and item icons are rendered.

**Tests:** PoweredE2Tests (10), plus the count tests: 103 PileKinds ending with SinkFaucet, 39 know-how entries, 176 market rows, 105 stocked, 96 sell back, and 68 in the Stocked group.
# Mike's answers (2026-11-28): slice E3, cordless tools

1. **What they do:** faster versions of the hand tools. The Chainsaw fells and bucks far faster than the axe. The Impact Driver builds with fewer blows than the Hammer. The Circular Saw cuts Lumber from logs by hand. The Work Light is a bright light with no fuel.
2. **Batteries:** one shared pack type, like a real 18 V platform. Any pack fits any tool, each pack shows its charge, and you swap packs and recharge the empties at the Charger.
3. **The Charger:** set on a bench in a wired building (Workshop, Cabin or barn). It charges the packs left in it and shows as a load.
4. **Workshop power tools:** left for later. E3 is the cordless tools and the Charger only.
# As built: slice E3 (2026-11-28, awaiting Mike's play-test)

**Colours:** red bodies, black handles and packs (Mike, mid-slice). It is a made-up brand with no names or logos. A green strip on a pack shows it is charged, and a dark one shows it is empty.

**The parts (Trading Post, Stocked, all booked as tools):** Chainsaw ($250), Impact Driver ($130), Circular Saw ($200), Work Light ($90), Battery Pack ($130) and Battery Charger ($90). Each is the bare tool and the pack is sold separately, as real 18 V tools are. An empty pack is not bought back.

**One shared pack (18 V, 5 Ah, 90 Wh):**
- Any tool takes any pack. The pack in the tools is one charge, saved with the player (PortableLightSaveData.packWh).
- Each blow takes its share. The Chainsaw takes 4 Wh a blow (about 22 blows), the Impact Driver 1 Wh (90), the Circular Saw 3 Wh (30), and the Work Light 15 W (6 hours).
- When the pack runs flat it comes back as an empty Battery Pack, and the next charged one carried goes in by itself.
- With no charge there is no blow, and a message says to carry a charged pack.
- A cordless tool takes half the stamina of a swung hand tool.

**The tools:**
- **Chainsaw:** a felling tool at 0.25 times the Axe's blows (a broad hardwood about 3 instead of 10). It splits a wood pile at half the Axe's blows. Held two-handed.
- **Impact Driver:** counts as the Hammer everywhere (placing, building, taking down), and each building blow counts twice. Held one-handed.
- **Circular Saw:** hold click on a wood pile with 2 Logs to cut them into 3 Lumber in 6 cuts, left in the pile for E. That is the Saw Pit's yield, in 6 cuts instead of 20 strokes. Held two-handed.
- **Work Light:** equip and click to switch on. It is a white light, brighter and farther-reaching than the Lantern, and runs off the pack.

**Battery Charger (Build tab, Other; Hammer or Impact Driver):**
- It is a small bench with the charger, and must stand within 6 m of a building that can be wired: a Cabin, Workshop, Potter's Shed, Smithy or Kitchen, measured from its middle, or a barn or greenhouse, measured from its end wall.
- R puts up to 4 empty packs on it.
- With that building wired and powered it charges one pack an hour, adding about 106 Wh to the hour's load. E takes the charged ones.
- Taken down, it comes back whole with its packs.

**In hand:** ToolViewPrimitives draws the four tools in red and black, and ToolWork, HeldTools and ArtSwap's tool table list them. There are no Blender hand models yet. The item and build icons come from Art/item_* models (cordless.py).

**Know-how:** entry 40, "Cordless Tools and Battery Packs", unlocked by building a Charger or the first work with a cordless tool.

**Tests:** CordlessE3Tests (6), plus the count tests: 104 PileKinds ending with BatteryCharger, 40 know-how entries, 182 market rows, 111 stocked, 74 in the Stocked group, and 37 tools drawn in hand.

**Notes for Mike:** the charger stands beside its building rather than inside, because nothing is built inside a barn and the Cabin and Workshop have no indoor build spots yet. Workshop power tools wait for a later slice.
# Mike's answers (2026-11-28): slice E4, the electrician

1. **What hiring gets you:** both. A package (Small, Medium or Large) with every part included, or labour only for the parts you already have.
2. **Timing:** like the driller. Mark where the Power Shed goes; the crew comes in 3 days and works 2. Half is paid up front, and half when it is done.
3. **Wiring:** all wireable buildings in reach, with the cable billed by the foot.

# As built: slice E4 (2026-11-28, awaiting Mike's play-test)

**Power Shed Site (Build tab, Other; free to mark):** it shows stakes with orange flags, a sign, and a string line where the racks will stand. You can only mark one at a time, and none once a Power Shed stands, because one system works at a time. Leave about 12 m clear in front of it. R stores the power parts carried, for a labour-only job: an Inverter, up to 8 Batteries, up to 12 Panels, a Generator, and up to 5 Gasoline. R with the Hammer takes the site up and returns them.

**Booking (phone, Contractors, "Electrician"):**
- **Small:** 4 panels (1.6 kW), 2 batteries (10.2 kWh), $8,490.
- **Medium:** 8 panels, 4 batteries and a generator, $14,630.
- **Large:** 12 panels, 8 batteries and a generator, $22,470.

Each package price is the parts at Trading Post prices plus labour of $3,500, $5,000 or $7,000.

**Labour only:** $1,500 plus $300 a rack plus $50 a battery, for the parts left at the site. It needs an Inverter.

**The job:**
- Half is paid when you book, and the crew comes 3 days later and works for 2. The site shows a cable reel and boxes while they work.
- When they finish, the balance and the Buried Cable for every run ($1.50 a foot) are taken as soon as there is the cash.
- The site becomes the Power Shed with its batteries. The racks stand 4, 7 and 10 m in front of it with their panels, the generator stands 2.6 m to its right with any Gasoline left, and every wireable building within 150 m is wired, with trench lines.

**Know-how:** entry 41, "Hiring an Electrician", unlocked by marking a site or the job finishing.

**Tests:** ElectricianE4Tests (5), plus the count tests: 105 PileKinds ending with PowerShedSite, and 41 know-how entries.

**Note for Mike:** the crew stands the racks and generator at fixed spots in front of and beside the shed, without checking for trees or buildings there. The site's string line shows where they will go.