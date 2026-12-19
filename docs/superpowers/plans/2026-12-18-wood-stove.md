# Wood Stove (modular Small Cabin) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Wood Stove set up in a fixed spot on a finished modular cabin's back wall, working as the cabin's fire, with Mike's stove art and a stovepipe through the roof.

**Architecture:**
- **The stove is a house fitting.** It is a new appended `PileKind.CabinWoodStove`, placed from the Build tab into a new stove spot group, like the cabin heaters.
- **The fire is the existing one.** Setting it up builds a furnished campfire at the firebox with the Stove piece fitted (`HearthRules.Piece.Stove`).
- **`CabinStove` does the work.** A new static class (the `CabinHeat` pattern) gives the stove's `PlacedStructure` its prompts, forwards E/R to that fire, and takes the stove out with the Hammer.

**Tech Stack:** Unity 6 HDRP (6000.3.24f1), C#. NUnit EditMode tests (Economy is pure; engine code is checked by its source text). Blender via the `bpy` module.

**Spec:** `docs/superpowers/specs/2026-12-18-wood-stove-design.md`

## Global Constraints

- Never commit: Mike commits himself when he says "commit". Ask before changes beyond this plan.
- Update `05_Documentation/Game_Systems/Art_Checklist.md` as we go (`## ` headings, `- [ ]`/`- [x]`, the "Refreshed YYYY-MM-DD" line, finished work under "Done" headings).
- Store rows: never use the Seed menu. The stove item and its store row already exist; there are no new store rows.
- New `PileKind`s go on the end of the enum. Every PileKind count check goes from 131 to 132, with a note, and `names.Last()` becomes "CabinWoodStove".
- Item id `cabin_stove` (`HearthRules.StoveId`), price `HearthRules.StoveCents` (78000): unchanged.
- One stove per modular cabin, on its back wall, right of centre, facing into the room. The old cabin's hearth fitting with R is unchanged.

## Review Focus

1. **A lit stove can't be taken out.** Taking it out while lit gives "Let the fire burn out first." and changes nothing (Task 3 test `ALitStoveStaysPut`).
2. **The stove isn't refunded twice.** `FireManager.RemoveFire` already returns the fire's pieces, including the stove, so taking the stove out must not also refund `cabin_stove` from the pile (Task 3 test `TheStoveComesBackOnce`).
3. **Taking it out keeps the fuel.** Unburnt fuel comes back as Firewood (`floor(fuelHours / HoursPerFirewood)`) along with the Ash, as `DismantleCabin` does for the old hearth (Task 3 test `TheStoveComesBackOnce`).
4. **Dismantling the cabin takes the stove out first,** so nothing is left floating (Task 3 test `DismantlingTheCabinTakesTheStoveOut`).
5. **After a load, the fire is found again.** It is found by its spot, so the stove and its fire pair up whatever order they load in (Task 2 test `TheFireIsFoundBySpot`).

---

### Task 1: The kind, the spot and the words

**Files:**
- Create: `Assets/Scripts/Economy/StoveRules.cs`
- Modify:
  - `Assets/Scripts/Managers/WoodManager.cs`: append `CabinWoodStove` to `PileKind`.
  - `Assets/Scripts/Economy/KnowHowRules.cs`: the `cabin_stove` tip.
  - The PileKind count and end-of-enum checks (`BloomeryTests`, `SmithyTests`, `CartTests`, `CharcoalPitTests`, `KilnTests`, `PotteryTests`, `RegrowTests`, `SmithyToolTests`, `WorkshopTests`, `LadderWiringTests`, `ModularCabinWiringTests`, `SetUpWiringTests`).
- Test: `Assets/Tests/EditMode/StoveRulesTests.cs`

**Interfaces:**
- Produces (in `StoveRules`, pure):
  - Constants: `const string Name = "Wood Stove"`; `SpotX`, `SpotZ`, `SpotYaw` (the spot in the modular cabin's frame: back wall, +Z, right of centre, facing -Z into the room); `FireboxX`, `FireboxZ`, `FireboxY` (the fire's spot, relative to the stove).
  - `float PipeTopAbove(float roofHeightAtPipe)`: the pipe reaches 0.6 m above the roof surface.
  - Messages: `const string NotInCabin = "Set it up inside a finished cabin, at its stove spot."`; `const string Taken = "The cabin already has a stove."`; `const string StillLit = "Let the fire burn out first."`

- [ ] Failing test `StoveRulesTests.TheSpotIsOnTheBackWallFacingIn`: `SpotZ` is between 1.6 and 2.1 (inside the back wall at 2.25); `SpotX` is between 0.5 and 1.5; `SpotYaw` is 180; the spot isn't within 1 m of the heater spot (`CabinHeat.ModularSpotLocal` is engine code, so compare with the literal (-2.6, 0.4)).
- [ ] Failing test `TheTipSaysWhereItGoes`: `KnowHowRules.ItemTip("cabin_stove")` is exactly "Set it up in a modular cabin's stove spot from Build, or fit it to an old cabin's hearth with R. Half the wood; a pot sits on top."
- [ ] Failing source-text test `TheKindGoesOnTheEnd`: `WoodManager.cs` contains "RoughStool, Chair, Table, EndTable, BedRough, BedMattress, BedStore, CabinWoodStove }".
- [ ] Implement them, then update the count checks (131 to 132, `names.Last()` to "CabinWoodStove", and each end-of-enum string).
- [ ] Run `StoveRulesTests`, `SetUpWiringTests`, `LadderWiringTests`, `ModularCabinWiringTests`, and the nine count-check classes: all PASS.

### Task 2: Setting it up

**Files:**
- Modify:
  - `WoodManager.cs`:
    - `IsHouseFitting` includes `CabinWoodStove`, with its own `SpotGroup` 6.
    - `IsFittingHost(CabinWoodStove, host)` is true only for `PileKind.ModularCabin`.
    - Its spot is `StoveSpotOf(cabin)`.
    - `CostOf` is 1 `cabin_stove`; `PileName` is `StoveRules.Name`; it goes in `Buildable`.
    - After it is placed, `FireManager.BuildFurnished(FireboxOf(stove), stove.yaw)` with `upgrades |= (int)HearthRules.Piece.Stove`.
  - `CraftingScreen.cs`: Home and Shelter; action label "Set Up"; info "Goes in a finished cabin's stove spot, on the back wall. No Hammer needed."
- Test: `Assets/Tests/EditMode/CabinStoveWiringTests.cs`

**Interfaces:**
- Produces (in `WoodManager`):
  - `public static Vector3 StoveSpotOf(WoodPileState cabin)`
  - `public static Vector3 FireboxOf(WoodPileState stove)`
  - `public CampfireState StoveFire(WoodPileState stove)`: `FireManager.Instance.FireNear(FireboxOf(stove), 0.5f)`.

- [ ] Failing source-text tests:
  - `OnlyAModularCabinTakesIt`: the `IsFittingHost` line for the stove.
  - `SettingUpCostsTheStove`: the CostOf case.
  - `TheFireComesWithTheStove`: in the method that finishes placing a house fitting, `BuildFurnished(FireboxOf(` and `HearthRules.Piece.Stove`.
  - `TheFireIsFoundBySpot`: `StoveFire` uses `FireNear(FireboxOf(stove)`.
  - `OneStovePerCabin`: the spot-group occupancy check covers group 6, with the reason `StoveRules.Taken`.
- [ ] Implement them. Run `CabinStoveWiringTests` and `CabinHeatH1Tests`: PASS.

### Task 3: Using it and taking it out

**Files:**
- Create: `Assets/Scripts/World/CabinStove.cs` (static, the `CabinHeat` pattern: `IsKind`, `Prompt`, `Interact`, `Secondary`).
- Modify:
  - `PlacedStructure.cs`: hand a stove's prompts and E/R to `CabinStove`.
  - `PlayerController.cs`: F and G at a stove reach its fire, through `Campfire FireInFocus()`, which returns the focused `Campfire` or a focused stove's fire view.
  - `WoodManager.cs`:
    - `public string TakeOutStove(WoodPileState stove, Transform view)`
    - `DismantleCabin` calls it for a stove in the cabin first.
- Test: `Assets/Tests/EditMode/CabinStoveTests.cs`

**Interfaces:**
- Consumes: `StoveFire`, `FireboxOf` (Task 2); `StoveRules.StillLit` (Task 1).
- Produces: `CabinStove.Prompt(WoodPileState) : string`, `CabinStove.Interact(WoodPileState, PlayerController)`, `CabinStove.Secondary(WoodPileState, PlayerController)`.

- [ ] Failing source-text tests:
  - `ItIsTheFire`: without the Hammer, `CabinStove.Interact` calls the fire's `Campfire.Interact` and `Secondary` calls its `SecondaryInteract`; the prompt is the fire's prompt. With the Hammer the prompt is "Take out the Wood Stove" and E calls `TakeOutStove`.
  - `ALitStoveStaysPut`: `TakeOutStove` returns `StoveRules.StillLit` when `fire.lit`, before any `RemoveFire` or `RemovePile`.
  - `TheStoveComesBackOnce`: `TakeOutStove` contains `refund.Return(FireManager.FirewoodId, Mathf.FloorToInt(` and `AshRules.ItemId`, then `FireManager.Instance.RemoveFire(fire)` and `RemovePile(stove)`, and contains no `refund.Return(HearthRules.StoveId` (the fire's pieces bring the stove back).
  - `DismantlingTheCabinTakesTheStoveOut`: `DismantleCabin` calls `TakeOutStove(` before it removes the cabin.
  - `FAndGReachTheStovesFire`: the F/G block uses `FireInFocus()`.
- [ ] Implement them. Run `CabinStoveTests`, `CabinStoveWiringTests`, `LadderClimbTests` and `SeatTests` (PlayerController): PASS.

### Task 4: The art

**Files:**
- Create:
  - `Art/Blender_Work/cabin_stove/build_stove.py`: extracts the stove from `mod_interior_furniture1` (the bed's `extract.py`, `level.py` and `slim.py` approach) and builds the pipe.
  - `Assets/Resources/Art/Source/structure_cabinwoodstove_model.fbx`
  - The prefab `Resources/Art/structure_cabinwoodstove.prefab`, through `FurnitureArtBuilder`. Add `"structure_cabinwoodstove"` to its prefab list and a `stove_iron` material (dark, smoothness 0.3, Mike's texture).
- Modify: `Art_Checklist.md`: mark the stove used; the side table stays listed.
- Test: `Assets/Tests/EditMode/CabinStoveArtTests.cs`

The pipe:
- It runs from the stove's collar straight up through the back roof slope, to `StoveRules.PipeTopAbove(roof height at the pipe)`.
- The roof height comes from the modular roof: `ROOF_Z0 = 2.75` at the eave wall's centre line, rising `ROOF_PITCH = 0.8` per metre inward (`Art/Blender_Work/mod_log_wall/build_roof.py`), plus the cabin floor height.
- It has a roof collar at the slope, a black 0.15 m pipe, and a cap.

- [ ] Failing tests:
  - `TheStoveHasItsPrefab`: it has a collider.
  - `TheStoveIsItsSize`: the body is 0.5 to 0.65 m wide and 0.65 to 0.85 m deep, and the top plate is 0.7 to 0.8 m high, ignoring the pipe's renderer named "Pipe".
  - `ThePipeClearsTheRoof`: the pipe's top is above the roof height at its spot.
  - `ItHasIcons`: `Icons/build_cabinwoodstove` exists.
- [ ] Model it and render it to check by eye, export without embedded textures, build the prefab, then run `ItemIconRenderer.RenderBuild`. The item icon for `cabin_stove` stays as it is. Tests PASS.

### Task 5: Checks, docs and handoff

- [ ] Run the full EditMode suite: all PASS, and fix any stale count checks with a note.
- [ ] Play Mode check (Mike runs it):
  - Set up the stove in a finished modular cabin, then feed it, light it and sleep by it.
  - Put a pot on top.
  - Try to take it out while lit, then take it out after it has burnt out.
  - Dismantle the cabin with a stove in it.
- [ ] Docs:
  - Add a `Building_Housing_System.md` section.
  - Mark the spec built, and update the Project copy.
  - Add a memory note.
