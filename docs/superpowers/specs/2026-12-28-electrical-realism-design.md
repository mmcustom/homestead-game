# Electrical realism pass - design

Date: 2026-12-28. Mike: "how are 120v lights running off dc voltage? ... i do want to be true as possible to the actual systems equipment and hardware", then "just do it all at once" (all six gaps in one pass).

## The system as built (real equipment it stands for)
- Panels: 400 W each. Array losses (heat, dust, wiring, angle) 85%.
- Inverter: one all-in-one hybrid inverter/charger in the Power Shed, like an EG4 6000XP. It has a built-in MPPT charge controller (8,000 W PV input, 98% efficient), a 6,000 W split-phase 120/240 V output (94% efficient, 50 W idle draw while on), and a 3,000 W battery charger for the generator (92% efficient). The generator's power passes straight through to the loads. A separate charge-controller part would be wrong for this class of inverter, so none is added (ruling).
- Batteries: 51.2 V nominal 100 Ah LiFePO4 rack modules (5,120 Wh). Bank Ah = 100 x modules. Bus voltage follows the charge (48.0 V at empty to 54.4 V full), and DC amps = DC watts / bus volts.
- Feeders: each buried run is 6 AWG copper (two hots, a neutral and a ground) on a 60 A double-pole breaker in the shed's main panel, landing on the building's 60 A main breaker, 120/240 V.
- Branch circuits: each switch wired to a panel is a 15 A, 120 V lighting circuit on 14/2. It trips above 1,800 W (15 A x 120 V) and goes dark until E on that building's panel resets it. The panel warns above 1,440 W (80% continuous).
- 240 V: the well pump is a 240 V load on a double-pole breaker; the other loads are 120 V. The 120 V loads are taken as balanced across the two legs, as an electrician lays out the breakers (ruling: no per-leg check).
- Voltage drop on each feeder: VD = 2 x L(ft) x 0.491 ohm/kft x I / 1000, with I = the building's watts / 240 V. It is shown as a percentage, with a warning above 3% (the NEC's recommendation for a feeder).

## Monitoring (E at the Power Shed and the phone's Power app)
- Batteries: % of kWh, modules x 51.2 V 100 Ah (bank Ah), bus volts now.
- DC bus: charging or discharging, in amps.
- Solar: panels, watts against the 8,000 W PV input, making now.
- Inverter: AC out in watts, battery draw including the 50 W idle, 94%.
- Using: as before.
- Wired: each building with its feeder amps and voltage drop.

A building's panel prompt adds a second line: its 60 A 240 V main, its lighting circuits (15 A each), its load and voltage drop, and any tripped breaker.

## Approaches
1. Real numbers and monitoring on the existing watt-hour model (chosen): the behaviour is true to the hardware, with no new parts.
2. A full circuit simulation (rejected: far more than the game needs).
3. Words only (rejected: Mike wants it true to the hardware).

## Left to the builder
Exact wording; the battery voltage curve points.
