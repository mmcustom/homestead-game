# The Well's Shaft Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The hand-dug Well's shaft opens in the terrain as it is dug, down to that well's own depth to water, and the built well shows a stone-lined shaft with the water at its real depth.

**Architecture:** A fourth ground-cut shape, `well`, on the sunken-pit path built for the saw pit and vat (`GroundCutRules` shapes, `GroundCuts` cuts, `PlacedStructure.DrawSunkenPit` after the art). Unlike the pits, the depth is per pile (`WoodPileState.depthToWater`, 4.5 m for an old well's 0), so the depth functions take it.

**Tech Stack:** Unity 6 HDRP, C#; Economy asmdef (no UnityEngine) for the rules; EditMode tests (source text and reflection for Assembly-CSharp).

**Spec:** `docs/superpowers/specs/2026-12-26-well-shaft-design.md`

## Global Constraints

- Paths below are under `01_Unity_Project/Homestead/Assets/`.
- Dug rect +-0.55 m square; apron by the pits' rule (dug + 0.7 + 0.67); built well's ring sodded.
- Depth: `depthToWater`, or 4.5 m when it is 0 (an old well). Site depth = that x digProgress.
- Dirt Heap yield: Shallow (10 Dirt, 2 Stone), Medium and old wells (20, 4), Deep (30, 6).
- Guards (0.9 m, layer 2) round the open shaft on the site only; the built well's solid box already covers its top.
- No new save fields. Don't change tiers, blows, Stone, litres or recovery. The Drilled Well is untouched.
- Don't save the World scene; check `Application.isPlaying` before compiling or running tests; commit by explicit paths.

## Review Focus

1. A Deep well (9 m) on a slope: the shaft's walls and lining reach the water with no gap, nothing pokes above the rim (Task 3 play check).
2. An old save with a built well and water in it: the shaft opens at 4.5 m, litres and contamination unchanged (Task 2 `ABuiltOldWellOpensAt4Point5`).
3. Placing a well beside a saw pit, vat or cellar: rims never overlap (Task 1 `WellsKeepOffOtherRims`).
4. Taking down a half-dug well site: the ground closes, the heap stays (Task 2 `TakingDownAWellSiteClosesTheGround`).
5. Drawing water still works from the rim with the water far down (Task 3 play check: aim at the well, E draws).

---

### Task 1: The well's cut shape

**Files:** Modify `Scripts/Economy/GroundCutRules.cs`. Test `Tests/EditMode/GroundCutRulesTests.cs`.

**Interfaces:**
- Produces: `GroundCutRules.WellShape = "well"`; `DugRects(WellShape)` = one rect (-0.55, 0.55, -0.55, 0.55); `ApronRect`, `RingStrips`, `GuardRects`, `ReachOf` work for it as for the pits; `public const float WellLegacyDepth = 4.5f`; `public static float FullDepth(string shape, float depthToWater)` (the well: depthToWater > 0 ? depthToWater : WellLegacyDepth; any other shape: `FullDepth(shape)`); `Spacing` counts the well as a pit.

- [ ] **Step 1: Write the failing tests:** `TheWellShape` (rect values; `FullDepth(WellShape, 6.2f) == 6.2f`; `FullDepth(WellShape, 0f) == 4.5f`; `FullDepth(SawPitShape, 6.2f) == 1.8f`); add `WellShape` to the shapes in `TheHoleEdgeIsAlwaysUnderTheRim`, `RingStripsLeaveTheHoleOpen`, `GuardsRingTheHole` (rename the shared list `Pits` to include it); `WellsKeepOffOtherRims` (`Spacing(WellShape, SawPitShape, 1.5f) == ReachOf(Well) + ReachOf(SawPit)`, `Spacing(WellShape, null, 1.5f) == ReachOf(Well) + 1.5f`).
- [ ] **Step 2: Run** `GroundCutRulesTests`. Expected: FAIL (CS0117 WellShape).
- [ ] **Step 3: Implement** the members above.
- [ ] **Step 4: Run** `GroundCutRulesTests`, `SunkenPitTests`. Expected: PASS.
- [ ] **Step 5: Commit** "Well shaft: the cut shape".

### Task 2: Opening the ground and heaping the earth

**Files:** Modify `Scripts/World/GroundCuts.cs`, `Scripts/Managers/WellsAndOuthouses.cs`. Test `Tests/EditMode/GroundCutsTests.cs`, `Tests/EditMode/DirtRulesTests.cs`.

**Interfaces:**
- Consumes: Task 1.
- Produces: `GroundCuts.DugKinds` adds WellSite and Well; `ShapeOf` maps both to `WellShape`; `IsDigSite` includes WellSite; each cut keeps its full depth (`GroundCutRules.FullDepth(shape, pile.depthToWater)`) and `GroundY` uses it. `WellsAndOuthouses.DigYieldOf(WoodPileState site) -> (int dirt, int stone)`: for a WellSite by its tier (`WellNumbers(site).tier`: Shallow (10, 2), Deep (30, 6), else (20, 4)); any other kind falls back to `DigYieldOf(site.kind)`. `AddDigYield` uses it. `HeapSpot` treats the well like the pits.

- [ ] **Step 1: Write the failing tests:** in `GroundCutsTests` - `AWellDigsToItsOwnDepth` (WellSite, depthToWater 6, digProgress 0.5: cell open, `GroundY` -3.0); `ABuiltOldWellOpensAt4Point5` (Well, depthToWater 0, litres 80, contaminatedHours 2: `GroundY` -4.5, litres 80 and contaminatedHours 2 after Reconcile); `TakingDownAWellSiteClosesTheGround` (as the saw pit's); extend `TheCellarSawPitAndVatDig` with `WellSite`/`Well` -> "well" and keep `WellSite`-at-0 solid. In `DirtRulesTests` - `WellDigYieldFollowsItsTier` (via reflection: WellSite piles at depthToWater 2, 4.5, 7, 0 -> (10,2), (20,4), (30,6), (20,4)); add `WellShape` to `HeapStandsClearOfTheRim`. Fix `OnlyTheCellarDigsThisRound`'s successor so a WellSite is no longer asserted solid.
- [ ] **Step 2: Run** them. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `GroundCutsTests`, `DirtRulesTests`, `DigYieldTests`, `GroundCutRulesTests`, every Well test class (grep `Well` in Tests/EditMode). Expected: PASS.
- [ ] **Step 5: Commit** "Well shaft: the ground opens and the earth heaps up".

### Task 3: The shaft and the built well

**Files:** Modify `Scripts/World/PlacedStructure.cs` (`BuildSite` for the WellSite, `BuildWell`, `DrawSunkenPit`, `SunkenFloorBox`, the Rebuild collider list), `Scripts/World/ArtSwap.cs` (only if the well's art needs it), Art: `Resources/Art/structure_well` model (trim only what lies across the shaft's top). Test `Tests/EditMode/SunkenPitTests.cs`.

**Interfaces:**
- Consumes: Tasks 1-2.
- Produces: `DrawSunkenPit` draws the well like the pits (ring, earth walls, floor, guards on the site), with the depth `GroundCutRules.FullDepth(shape, state.depthToWater)` (site x digProgress); on the built well, in place of earth walls, a stone lining of 8 slabs (named "WellLining") inside the dug rect from the rim to the water, and no guards. `SunkenFloorBox` takes the depth the same way. `BuildWell`'s water disc at y `-GroundCutRules.FullDepth(GroundCutRules.WellShape, state.depthToWater) + 0.3f * fill`. `BuildSite` for a WellSite: no flat disc or spoil spheres once dug; stones still ring the rim; box from `SunkenFloorBox`.

- [ ] **Step 1: Write the failing tests** (source text): `TheWellShaftGoesDown` - `DrawSunkenPit` contains `GroundCutRules.FullDepth(shape, state.depthToWater)` and `"WellLining"`; `BuildWell`'s water line contains `-GroundCutRules.FullDepth(GroundCutRules.WellShape, state.depthToWater) + 0.3f * fill`; `BuildSite` contains `SunkenFloorBox(state, out boxCenter, out boxSize)`; `OnlyTheWellSiteIsGuarded` - `DrawSunkenPit` skips guards for a built well.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** Check in the World preview (Task 3 of the sunken-pits plan's way: a temporary GroundCuts and PlacedStructures, nothing saved) whether the well model hides the shaft; if so, trim those faces in Blender as was done for structure_sawpit and re-export with the same FBX settings.
- [ ] **Step 4: Run** `SunkenPitTests`, `ArtSwapTests`, the Well test classes. Expected: PASS.
- [ ] **Step 5: Play check (Claude, World preview, nothing saved):** well sites at 0.5 and 1 dug on flat ground and on a slope, Shallow, Medium and Deep built wells, an old well (depth 0): no gaps, lining reaches the water, guards stop a capsule from every side, a ray from the rim reaches the site box and the built well's box.
- [ ] **Step 6: Commit** "Well shaft: the shaft and the built well".

### Task 4: Words, docs and the full run

**Files:** Modify `Scripts/Player/AxeTool.cs` (the "The shaft is dug" banner: add that its earth is on the Dirt Heap beside it), `00_Project_Management/Development_Roadmap.md` (Next: pits played and approved 2026-12-26; well shaft built), `05_Documentation/Game_Systems/Art_Checklist.md` (dated line if the well model was trimmed). Test `Tests/EditMode/SunkenPitTests.cs`.

- [ ] **Step 1: Write the failing test** `TheWellBannerTellsOfTheDirt` (AxeTool source contains "The shaft is dug, its earth on the Dirt Heap beside it").
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Update** the banner and docs.
- [ ] **Step 4: Run the full EditMode suite.** Expected: all pass except the 18 known `AiModelInboxTests` OneDrive-lock failures.
- [ ] **Step 5: Commit** "Well shaft: words and docs".