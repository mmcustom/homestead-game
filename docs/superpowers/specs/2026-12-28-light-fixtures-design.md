# Light Fixtures - Short Design

Date: 2026-12-28. Status: approved by Mike ("just go with your plan and run with it"). Decisions marked *(Mike)* are his; the rest are Claude's calls.

## Intent

"Just because a building has electric to it, doesn't mean there are lights in the building" *(Mike)*. Today a powered building gets an invisible point
light in its middle that comes on at dusk (`PowerManager.RefreshLights`, `LightWatts` per building kind). Like the trenches, power should be something you
build piece by piece: a building with power stays dark until you mount fixtures, and only what you mounted lights up and draws power.

## Approaches

- **A (chosen): fixtures as parts mounted like the panel.** Bought at the Trading Post, mounted with the Hammer from the Build tab (Power) with a green/red
  ghost, joined to the building's panel by themselves. Reuses the panel-fitting pattern and the power state.
- B: fixtures plus a wire run from the panel to each (branch circuits). More real, much more work; breakers and circuits are already "later".
- C: keep the automatic light, add a switch. Doesn't meet Mike's point.

## Design

- **Parts** (Trading Post, Building Materials in the Ledger; working prices): Ceiling Light (LED) ~$25, 15 W; LED Shop Light ~$40, 40 W; Outdoor Light
  (wall, dusk to dawn) ~$30, 15 W; Light Switch ~$3, 0 W.
- **Mounting:** Build tab, Power: one entry per part. Hammer in the pack, the part from the pack then the barns (`WoodManager.Have/Spend`). The ceiling
  and shop lights go overhead inside a building you stand in (the ghost under your aim at the building's light height); the outdoor light and the switch on
  a wall where your aim hits it (outside face / inside face, as `UtilityRules.WallSpot` decides). Any building that can be wired takes any of them
  (Claude's call). Green ghost, or red with the reason; click mounts; Esc / right click cancels.
- **Joined to the panel by themselves** (Claude's call, Mike's question left open: no branch wiring this round).
- **On and off:** a building's indoor lights (ceiling and shop) follow its light switch: E on a switch, or on any of its indoor fixtures, turns them all
  on or off. They light whenever on and the building has power, day or night. New buildings' lights start on. Outdoor lights come on at dusk and go off at
  dawn by themselves.
- **Power:** each lit fixture draws its watts; the Power Shed's "Using" line sums them. No fixtures, no light, no draw. The old per-building automatic
  light and `LightWatts` go.
- **Taking down:** R with the Hammer on a fixture or switch takes it down and gives the part back.
- **Saves:** fixtures and switch states saved with the power state. Old saves needn't be kept *(Mike)*; powered buildings without fixtures go dark.
- **Art:** primitive stand-ins (a disc, a long box, a small wall box, a switch plate) until Blender models.
- **Ledger fix in passing:** the buried-utilities parts (conduit, sweeps, panels, disconnect) get their purchase category, which a test already flags.

## Not this round

Branch wiring, circuits and breakers; lamps and plug-in loads; the electrician crew mounting fixtures (crew-wired buildings are dark until you mount
lights); dimmers, motion sensors.
