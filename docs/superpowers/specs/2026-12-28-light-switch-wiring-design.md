# Light switch wiring - design (short)

Date: 2026-12-28. Follows `2026-12-28-light-fixtures-design.md` and replaces its "joins the panel by itself" rule.

## Intent (Mike)
"lights should come from either a single pole or 3-way switch, which should get wired to the panel". Approved design: click-to-connect wiring, cable laid automatically along ceiling and walls, Mike said "yes, run with it".

## Rules
- A light is lit only when it is wired to a switch, that switch is fed from the building's panel (directly, or through its 3-way partner), the switch is closed, the building has a live run and the batteries are up. An outdoor light also needs it to be dark (dusk to dawn).
- Single Pole Switch (the old Light Switch, id `light_switch`): closed when on.
- 3-Way Switch (new, `light_switch3`): two are wired together with 14/3 cable; the pair is closed when both are in the same position, so either one flips the lights. A lone 3-way works like a single pole.
- One switch can feed any number of lights. Everything wired together must be in the same building.
- Wiring: Build tab, Power, "Wire lights and switches". Click one thing, then the other: light + switch (14/2), switch + the building's panel (14/2), 3-way + 3-way (14/3). The cable runs from each end straight up to the building's light height, across in two straight legs, and down; its length (rounded up to whole feet, at least 1) comes from the pack, then the barns. A building with no panel can't wire a switch to it ("mount a panel in this building first").
- E on a switch flips it; E on a light tells you whether it is wired and to which kind of switch.
- R with the Hammer takes a part down; it and every cable joined to it come back (lights wired to a removed switch become unwired; a 3-way partner becomes unpaired).
- New parts: 3-Way Switch $5, 14/2 Cable $0.45/ft, 14/3 Cable $0.70/ft (by the foot, like Building Wire).
- Old saves: lights already mounted are unwired and dark. No breaker limits this round. The crew does not wire lights.

## Approaches
1. Click-to-connect with auto-laid cable (chosen: Mike, after the trench ghost trouble).
2. Lay the cable path by hand (rejected: fiddly, the same ghost trouble as the trench).
3. Wire by menu, no cable drawn (rejected: Mike wants it to feel like wiring).

## Left to the builder
Cable drawn as thin boxes; prompt wording; ids for fixtures.
