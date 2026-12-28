# Light Fixtures Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Powered buildings are dark until the player mounts light fixtures; only mounted fixtures light and draw power.

**Architecture:** Pure rules in `LightRules` (Homestead.Economy): parts, prices, watts, which lights are lit, where an overhead light goes. Fixtures live in
`PowerState.fixtures` with per-building switch state; `PowerManager` lights and charges per fixture instead of per building. `LightViews` draws them with
an interactable for E (switch) and R (take down); `LightFitting` mounts them from the Build tab like `PanelFitting`.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-28-light-fixtures-design.md`

## Global Constraints

- Ids: `light_ceiling` (Ceiling Light, $25, 15 W, 0.8 kg), `light_shop` (LED Shop Light, $40, 40 W, 2.5 kg), `light_outdoor` (Outdoor Light, $30, 15 W,
  1.2 kg), `light_switch` (Light Switch, $3, 0 W, 0.1 kg). Ledger: Building Materials.
- Indoor lights (ceiling, shop) lit when the building's switch is on and the building has power (any hour). Outdoor lit dusk to dawn
  (`PowerRules.LightsOn`) with power. Switches start on.
- Any wireable building takes any part. Hammer needed; the part from the pack, then the barns (`WoodManager.Have/Spend`).
- No automatic per-building light; `PowerManager.LightWatts` removed.

## Review Focus

- A fixture whose building is taken down: dropped from the state and its view, no errors.
- A building with power but no switch: its indoor lights are on (switch state defaults on) and E on any indoor fixture toggles them.
- Toggling while unpowered: state flips, nothing lights, no draw.
- Mounting an overhead light while not inside a building: red "stand inside a building".
- Two fixtures in one building: both lit, both counted in watts.

---

### Task 1: The parts and their rules

**Files:** Create `Scripts/Economy/LightRules.cs`, `Tests/EditMode/LightRulesTests.cs`, item assets `Resources/Items/Materials/light_*.asset`; modify
`MarketCatalog.cs`, `Ledger.cs` (also the buried-utilities parts), `KnowHowRules.cs` (item descriptions); reseed MarketData.

**Interfaces (produces):** `enum LightRules.Kind { Ceiling, Shop, Outdoor, Switch }`; `string ItemOf(Kind)`; `string NameOf(Kind)`; `int Watts(Kind)`;
`bool Overhead(Kind)` (Ceiling, Shop); `bool Indoor(Kind)` (Ceiling, Shop, Switch on an inside wall); `bool Lit(Kind, bool switchOn, bool powered, bool dark)`;
cents/kg constants.

- [ ] Tests: ids/names/prices/watts as above; `Lit`: ceiling on+powered → true at noon; off → false; unpowered → false; outdoor powered → dark only; switch
  never lit. Market stock contains the four; Ledger lists them and `pvc_conduit`, `conduit_sweep`, `load_center`, `load_center_outdoor`, `fused_disconnect`
  as Building Materials; each `Resources/Items/Materials/<id>.asset` loads.
- [ ] RED, implement, GREEN (`LightRulesTests`, `LedgerTests`, `SupplyTests`), commit.

### Task 2: Fixtures in the power state

**Files:** modify `Scripts/Economy/PowerRules.cs` (state classes), `Scripts/Managers/PowerManager.cs`; Test `Tests/EditMode/LightFixtureTests.cs`.

**Interfaces (produces):** `[Serializable] class LightFit { int buildingId; int kind; float x, y, z, yaw; }`; `PowerState.fixtures` (List<LightFit>),
`PowerState.lightsOff` (List<int> building ids, appended); static `PowerManager.SwitchOn(PowerState, int building)`, `ToggleLights(PowerState, int) -> bool`,
`FixtureLit(PowerState, LightFit, bool dark) -> bool` (uses `WiredIn` and `s.powered`), `LoadWattsIn(PowerState, bool dark) -> float`,
`AddFixture(PowerState, LightFit)`, `RemoveFixture(PowerState, LightFit) -> bool`, `DropFixturesOf(PowerState, int building)`. Instance `LoadWattsNow` uses
`LoadWattsIn`; `RefreshLights` makes one Light per lit fixture (keyed by index into fixtures); `LightWatts` removed.

- [ ] Tests: wired building with one ceiling light, powered → lit, 15 W; switch off → unlit, 0 W; outdoor lit only when dark; two fixtures sum; unwired
  building → unlit; `DropFixturesOf` removes a taken-down building's fixtures; default switch on.
- [ ] RED, implement, GREEN (+ `Power` group), commit.

### Task 3: Drawing them, E and R

**Files:** Create `Scripts/World/LightViews.cs` (redraw on `PowerManager.Changed`, like `PanelViews`; primitives: ceiling disc 0.3 x 0.05, shop box 1.2 x 0.06 x 0.15,
outdoor box 0.15 x 0.2 x 0.12, switch plate 0.07 x 0.12 x 0.02), `Scripts/World/LightFixtureSwitch.cs` (IInteractable + ISecondaryInteractable);
modify `PowerManager` (where `PanelViews` is created, create `LightViews` too; on a building's removal call `DropFixturesOf`).

**Interfaces:** `LightFixtureSwitch.PromptFor(bool on, string building)` → `"Lights in the {building}: on - turn off"` / `"...: off - turn on"`;
outdoor fixture prompt `"Outdoor light (on at dusk)"`; secondary `"Take it down"` with the Hammer equipped.

- [ ] Tests: prompts; source checks (`LightViews` subscribes to `Changed`, adds `LightFixtureSwitch`; `PowerManager` creates `LightViews`).
- [ ] RED, implement, GREEN, commit.

### Task 4: Mounting from the Build tab

**Files:** Create `Scripts/Player/LightFitting.cs`; modify `UI/CraftingScreen.cs` (four entries under Power, `LightFitting.Begin(kind)`),
`Player/PlacementMode.cs` (`LightFitting.Active`); add `LightRules.OverheadSpot(...)` and reasons.

**Interfaces:** `LightRules.OverheadSpot(float camX, camY, camZ, dirX, dirY, dirZ, float height) -> (bool ok, float x, float z)` (the aim ray meets the
plane y = height ahead of the camera); reasons: `StandInside = "stand inside a building"`, `AimAtWall = "aim at a wall"`, `AimOutside = "aim at an outside wall"`,
`AimInside = "aim at an inside wall"`, `NeedsHammer = "needs the Hammer"`, `Needs(name)`.

- [ ] Tests: `OverheadSpot` straight up/forward-up cases and a ray pointing down → not ok; source checks for the Build entries and `PlacementMode`.
- [ ] RED, implement, GREEN, commit.

### Task 5: Words, checklist, whole suite

- [ ] Know-how Power entry (rules + `Journal_KnowHow_Text.md`): fixtures, not automatic lights. `CraftingScreen.PanelHelp` names E on the panel. Power Shed
  "Using" line says "(lights)". Playtest checklist `06_AI_Collaboration/Light_Fixtures_Playtest_Checklist.md`.
- [ ] Whole EditMode suite; Play mode smoke (no console errors); commit.
