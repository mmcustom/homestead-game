# Light Switch Wiring Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Lights light only through a switch (single pole or a 3-way pair) wired back to the building's panel, wired by click-to-connect with auto-laid cable.

**Architecture:** Pure rules in `Scripts/Economy/LightWiring.cs` (Homestead.Economy) over `PowerState.fixtures`; PowerManager asks `LightWiring.Live` instead of a per-building switch; a new placement mode `WireLinking` makes the links; LightViews draws the cable.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-12-28-light-switch-wiring-design.md`

## Global Constraints
- Ids: `light_switch3`, `cable_14_2`, `cable_14_3`. Names: "Single Pole Switch", "3-Way Switch", "14/2 Cable", "14/3 Cable".
- Prices: 3-Way Switch 500 cents, 14/2 45 cents/ft, 14/3 70 cents/ft. Weights 0.1 kg, 0.03 kg/ft, 0.045 kg/ft.
- Cable feet = `PowerRules.CableFeet(path metres)`, at least 1.
- Every item needs an asset, a 128x128 icon, a Ledger category, a Know-how line; MarketData equals the catalog defaults; KnowHow md matches.

## Review Focus
1. Removing one of a 3-way pair must not return the 14/3 twice (removing the second one later).
2. Lights wired to a removed switch go dark and their cable comes back.
3. Old saves (fixtures with id 0) get ids and stay dark, no exceptions.
4. Wiring across buildings is refused.
5. Wiring a switch in a building with no panel is refused with a reason.

---

### Task 1: LightRules kinds and LightWiring rules
**Files:** Modify `Scripts/Economy/LightRules.cs`, `Scripts/Economy/PowerRules.cs` (LightFit: `id, link, linkFeet, panelFeet, off`; PowerState: `nextFixtureId`, drop `lightsOff`). Create `Scripts/Economy/LightWiring.cs`. Test `Tests/EditMode/LightWiringTests.cs`, update `LightRulesTests.cs`.
**Produces:** `LightRules.Kind.ThreeWay`, `LightRules.IsSwitch`, `LightRules.Lit` (outdoor needs switch on and dark); `LightWiring.Path(Vector-free floats) -> List<(x,y,z)>`, `Feet(path)`, `Find`, `EnsureIds`, `Live`, `Closed`, `Fed`, `Problem(a,b)`, `CableFor(a,b)`, `Connect(a,b,feet)`, `ConnectPanel(sw,feet)`, `PanelProblem(sw, hasPanel)`, `Flip`, `Remove -> (feet2, feet3)`.
Tests first: path legs and feet; single pole on/off; lone 3-way; pair flips from either end; unfed switch dark; light on wrong-building switch refused; remove pair member returns 14/3 once; remove switch unwires lights and returns their cable.

### Task 2: Parts sold and booked
3 catalog rows after `SwitchId`, item assets, icons, Ledger, KnowHow descriptions, MarketData reseed, market test counts (rows 242, stock 154, stocked group 117, sum +615 cents), exclusion list.

### Task 3: PowerManager on the wiring
`Wants` uses `LightWiring.Live`; `Normalize` calls `EnsureIds`; `Mount` assigns ids; instance `Wire(a,b,feet)`, `WirePanel(sw,feet)`, `Flip(sw)`, `TakeDown` returns cable; `CeilingY(buildingId)`, `PanelSpot(buildingId)`. Rewrite `LightFixtureTests`.

### Task 4: Wiring in the world
`Scripts/Player/WireLinking.cs` (click A then B, reach 6 m, cable from pack/barns), Build tab entry "Wire lights and switches", `PlacementMode.Active`, LightFixtureSwitch prompts and refunds, LightViews draws cable legs, LightFitting switch kinds, Crafting help text. Tests for prompts and the Build entry (source checks as in LightViewTests).

### Task 5: Know-how, checklist, full suite, review
Power entry text (cs + md), playtest checklist, full EditMode suite, Play-mode smoke, whole-branch review.
