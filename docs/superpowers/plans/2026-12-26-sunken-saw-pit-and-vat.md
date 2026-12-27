# Sunken Saw Pit and Tanning Vat Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Saw Pit's trench and the Tanning Vat's pit open in the terrain as they are dug, the finished pieces stand in their holes, and the dug earth heaps up beside them.

**Architecture:** Two new shapes on the existing ground-cut system (`GroundCutRules` pure shapes, `GroundCuts` terrain holes, `GroundSkirt` rim), the Root Cellar's Dirt Heap generalised to any dug site, and the site/built drawings in `PlacedStructure` drawn down into the hole with invisible guard boxes along the rim.

**Tech Stack:** Unity 6 HDRP, C#; EditMode tests (NUnit); Blender only if the swapped art needs refitting.

**Spec:** `docs/superpowers/specs/2026-12-26-sunken-saw-pit-and-vat-design.md` (builds on `2026-12-24-terrain-digging-design.md`).

## Global Constraints

- Saw pit: guarded *(Mike)* - the player can never step or fall into the trench, dug or built. Trench 3 m long, depth **1.8 m**.
- Vat: trough down in its pit, **0.8 m** deep, rim **0.1 m** above the grass, small dirt apron round it.
- Dig yield: 1 Dirt per blow and a Stone every sixth: saw pit **20 Dirt, 3 Stone**; vat **10 Dirt, 2 Stone** (cellar unchanged: 60, 10).
- **No new save fields; PileKind unchanged.** Built pits and vats in old saves open at full depth on load, contents kept.
- Economy code stays engine-free; tests reach game code by reflection (`RockArtReflect`, or `Type.GetType(name + ", Assembly-CSharp")` where a name clashes) or source text.
- Sawing, stripping bark and tanning behave exactly as today.
- Commit by explicit paths; Captures, 07_Marketing and "Claude outputs" stay out.

## Review Focus

1. Falling into a half-dug trench or vat pit and being stuck - the guard boxes stand from the first blow (Task 3, 4 tests `GuardsRingTheHole`).
2. A pit placed on a slope or turned at an odd angle shows sky or grass at its edge - holes always under the rim at 0/30/45/90 degrees (Task 1 `TheHoleEdgeIsAlwaysUnderTheRim`).
3. An old save with a built pit holding Logs and Lumber, or a vat full of bark water - cut opens at full depth, contents untouched (Task 2 `BuiltPitsAndVatsOpenAtFullDepth`).
4. The Dirt Heap lands on the pit's own rim or on the vat's Tanbark heap - heap spot clear of the rim (Task 2 `HeapStandsClearOfTheRim`).
5. Taking down a half-dug site with Dirt left on its heap - the ground closes, the heap stays (Task 2 `TakingDownClosesTheGroundAndKeepsTheHeap`).

---

### Task 1: Shapes and numbers

**Files:**
- Modify: `Scripts/Economy/GroundCutRules.cs`, `Scripts/Economy/SawPitRules.cs`, `Scripts/Economy/TanningVatRules.cs`
- Test: `Tests/EditMode/GroundCutRulesTests.cs`

**Interfaces:**
- Produces:
  - `GroundCutRules.SawPitShape = "saw_pit"`, `GroundCutRules.TanningVatShape = "tanning_vat"`.
  - `DugRects(shape)`: saw pit `(-1.5, 1.5, -0.55, 0.55)`; vat `(-0.8, 0.8, -0.45, 0.45)`.
  - `HoleRects(shape)` (dug grown by `Margin`, no landing), `ApronRect(shape)`: the smallest rect that keeps every opened cell inside at any yaw (saw pit about `(-2.5, 2.5, -1.6, 1.6)`, vat about `(-1.8, 1.8, -1.5, 1.5)`).
  - `RingStrips(shape)`: the apron less the dug rect, as four strips (for `GroundSkirt.Ring`). Root cellar keeps `RootCellarRules.ApronStrips()`.
  - `FullDepth(shape)`: cellar `RootCellarRules.FloorDepth`, saw pit `SawPitRules.PitDepth = 1.8f`, vat `TanningVatRules.PitDepth = 0.8f`.
  - `GuardRects(shape)`: rim strips 0.2 m wide just outside each dug rect edge (four per shape).
  - `SawPitRules.ReachMetres` and `TanningVatRules.ReachMetres` grow to the apron's half-diagonal (so placement keeps trees and buildings off the rim).

- [ ] **Step 1: Write the failing tests** in `GroundCutRulesTests`: `TheSawPitAndVatShapes` (dug rects and depths as above), `TheHoleEdgeIsAlwaysUnderTheRim` (`CellsInsideApron` true for both shapes at yaw 0, 30, 45, 90 on 0.94 m cells, the existing cellar test's pattern), `RingStripsLeaveTheHoleOpen` (no strip overlaps the dug rect; strips plus dug rect cover the apron), `GuardsRingTheHole` (four guard rects, each touching one dug edge from outside).
- [ ] **Step 2: Run** `GroundCutRulesTests`. Expected: FAIL (CS0117 SawPitShape).
- [ ] **Step 3: Implement** the members above.
- [ ] **Step 4: Run** `GroundCutRulesTests`, `CellarDoorAndMoundTests`. Expected: PASS.
- [ ] **Step 5: Commit** "Sunken pits: saw pit and vat cut shapes".

### Task 2: Cutting the ground and heaping the earth

**Files:**
- Modify: `Scripts/World/GroundCuts.cs`, `Scripts/Managers/WellsAndOuthouses.cs`, `Scripts/Player/AxeTool.cs` (comment only, if needed)
- Test: `Tests/EditMode/GroundCutsTests.cs`, `Tests/EditMode/DirtRulesTests.cs`

**Interfaces:**
- Consumes: Task 1 shapes, `FullDepth`.
- Produces:
  - `GroundCuts.DugKinds` adds SawPitSite, SawPit, TanningVatSite, TanningVat; `ShapeOf` maps them; a cut is a site cut for any `...Site` kind; `GroundY` uses `GroundCutRules.FullDepth(c.shape)`.
  - `WellsAndOuthouses.DigYieldOf(PileKind site) -> (int dirt, int stone)`: cellar (60, 10), saw pit (20, 3), vat (10, 2), others (0, 0). `AddDigYield` serves all three sites.
  - `WellsAndOuthouses.HeapSpot(Vector3 origin, float yawDeg, string shape, Func<Vector3,bool> clear)`: right, left, then behind the shape's apron, 1.6 m out.

- [ ] **Step 1: Write the failing tests:** replace `OnlyTheCellarDigsThisRound` with `TheCellarSawPitAndVatDig` (ShapeOf for the six kinds, null for a Well); `BuiltPitsAndVatsOpenAtFullDepth` (a built SawPit with Logs and Lumber and a TanningVat with water reconcile to open cuts whose GroundY is 1.8 m and 0.8 m below origin; their contents unchanged); `AHalfDugSawPitOpensToItsDepth` (digProgress 0.5 gives 0.9 m); `TakingDownClosesTheGroundAndKeepsTheHeap` (remove a half-dug site: no cells open; a Dirt Heap whose jobCount is its id is still there); in `DirtRulesTests`: `DigYieldFollowsTheSite` (values above) and `HeapStandsClearOfTheRim` (the first spot for each shape lies outside its apron).
- [ ] **Step 2: Run** them. Expected: FAIL.
- [ ] **Step 3: Implement.** On load the existing `Reconcile` rebuilds every cut from saved kind, position, yaw and digProgress - no new fields.
- [ ] **Step 4: Run** `GroundCutsTests`, `DirtRulesTests`, `GroundCutRulesTests`, every Saw Pit and Tanning Vat test class. Expected: PASS.
- [ ] **Step 5: Commit** "Sunken pits: the ground opens and the earth heaps up".

### Task 3: The saw pit in its trench

**Files:**
- Modify: `Scripts/World/PlacedStructure.cs` (`BuildSawPitSite`, `BuildSawPit`), `Scripts/World/ArtSwap.cs` (only if the art's spec needs a new offset)
- Art (only if needed): refit `structure_sawpit` so nothing of it lies flat over the trench (its old dark trench patch cut away; its earth bank sits on the rim).
- Test: `Tests/EditMode/SunkenPitTests.cs` (new)

**Interfaces:**
- Consumes: Tasks 1-2.
- Produces: site and built drawings that, once dug, lay `GroundSkirt.Ring(RingStrips(SawPitShape))`, draw `EarthWall`s down to `-DepthAt(digProgress, 1.8)` (built: full depth) and a pit floor as the interaction box, and put a `Solid` invisible box 0.9 m tall on each `GuardRects` strip.

- [ ] **Step 1: Write the failing tests** (source text and reflection): `GuardsRingTheHole` for the saw pit - `BuildSawPitSite` and `BuildSawPit` use `GroundCutRules.GuardRects(GroundCutRules.SawPitShape)` and `Solid(`; `TheTrenchGoesDown` - both use `GroundCutRules.DepthAt(` / `FullDepth(` with `SawPitShape` and `GroundSkirt.Ring(`; the old flat trench patch (`new Vector3(2f * hl, 0.012f, 1.0f)`) is gone.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** Undug site: the outline on the grass as today. Sawing aim, log and Lumber positions unchanged (the log stays on its cross logs above the trench).
- [ ] **Step 4: Run** `SunkenPitTests` and the Saw Pit test classes. Expected: PASS.
- [ ] **Step 5: Play check (Claude, editor preview in World, nothing saved):** a site at 0, 0.5 and 1 dug and a built pit with logs: no sky or grass gaps at the edges, art not floating over the hole, raycasts show a 1.8 m capsule cannot pass the guards from any side.
- [ ] **Step 6: Commit** "Sunken pits: the saw pit stands over its trench".

### Task 4: The tanning vat in its pit

**Files:**
- Modify: `Scripts/World/PlacedStructure.cs` (`BuildTanningVatSite`, `BuildTanningVat`), `Scripts/World/ArtSwap.cs` (the vat art's vertical offset)
- Test: `Tests/EditMode/SunkenPitTests.cs`

**Interfaces:**
- Consumes: Tasks 1-2.
- Produces: the vat site dug like the saw pit's (rim, walls, floor, guards); the built vat's trough lowered so its rim is 0.1 m above the ground and its bottom on the pit floor (procedural pieces and the swapped `structure_tanningvat` alike), the liquor and hides moving with it; the ring and apron laid round it; no guards on the built vat (the trough fills the hole).

- [ ] **Step 1: Write the failing tests:** `GuardsRingTheHole` for the vat site; `TheTroughSitsInItsPit` - the built vat's pieces and liquor are offset by `-(TanningVatRules.PitDepth) + TroughHeight + 0.1` (a `TanningVatRules.SinkOffset` constant, tested by value) and ArtSwap's vat entry uses it; `VatLiquorTests` still pass (fill fraction unchanged).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `SunkenPitTests`, `VatLiquorTests`, the Tanning Vat test classes. Expected: PASS.
- [ ] **Step 5: Play check (Claude):** as Task 3, plus the bark water visible inside the trough below the rim, the lid and Leather still on top.
- [ ] **Step 6: Commit** "Sunken pits: the vat sits in its pit".

### Task 5: Teaching, docs and the full run

**Files:**
- Modify: `SawPitRules.cs` and `TanningVatRules.cs` (SiteHelp: "the earth heaps up beside it as Dirt"), `05_Documentation/Game_Systems/Art_Checklist.md` (dated Done line), `00_Project_Management/Development_Roadmap.md` (Next: the saw pit and vat done; the well's shaft next).
- Test: existing help-text tests.

- [ ] **Step 1: Write the failing test:** both SiteHelp strings contain "Dirt".
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Update** the text and docs.
- [ ] **Step 4: Run the full EditMode suite.** Expected: everything passes except the 18 known `AiModelInboxTests` OneDrive-lock failures.
- [ ] **Step 5: Commit** "Sunken pits: help text and docs".
