# Creek Rising Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The creek's water rises and falls with StreamManager's stage, spreading over low banks in a flood, counting for crossing danger where it reaches, refusing placement while it covers ground, and the wake summary says how high it got.

**Architecture:** Pure `CreekRules` (rise from stage, sheet width, end tapers, crossing margin, summary words). `CreekSurface` (MonoBehaviour, created at startup like BassHoleSurface) splits the property water's "Creek Water" child (left by BassHoleSurface) into the spring pool and the creek strip, records the strip's surface height per CreekFlow sample, hides the strip, and draws a sheet of flat cross-sections along CreekFlow's path at height + rise, as a child of the property water (Water layer, collider), rebuilt when the rise moves 0.02 m.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode (`Assets/Tests/EditMode`; Economy types directly, game types by reflection). Unity MCP `run_tests`.

**Spec:** `docs/superpowers/specs/2026-12-29-creek-rising-design.md`. Paths below under `01_Unity_Project/Homestead/Assets/`.

## Global Constraints

- `Rise`: 0 below 15 mm; 15 -> 25 mm linear to 0.3 m; 25 -> 45 mm linear to 1.0 m; capped at 1.0 m. Thresholds read from StreamManager's `highWaterAtMm` / `flashFloodAtMm` (15 / 25 today).
- Sheet half width = `half + 0.6 + (6 - 0.6) * rise / 1.0` (0.6 m past the channel calm, 6 m at a 1 m rise).
- Taper: rise x0 at the spring end, growing to full over the first 10 m of the path; over the last 15 m it eases from the creek's rise to the Bass Hole's `BassHoleRules.Offset(level, overflowing)`.
- Rebuild when the rise moves >= 0.02 m. Calm creek (rise 0) must look as today.
- Crossing margin = `creekEffectChannelMarginMetres + (width - (half + 0.6))`.
- Summary: "While you slept the creek flooded. It rose about 0.8 m." (rounded to 0.1 m; only when the peak rise >= 0.05 m).
- No change to how the stage rises/drains, nor to fishing, traps, water quality.
- Comments dated 2026-12-29, whose decision.

## Review Focus

- **Calm creek unchanged:** at stage 0 the new sheet must sit exactly at today's strip height and width (Task 2 test `CalmSheetIsTodaysStrip`).
- **Ends:** no step at the spring pool or the Bass Hole at any rise (Task 1 tests `SpringEndDoesNotRise`, `PondEndMeetsTheBassHole`).
- **Load mid-flood:** the sheet must show the loaded stage straight away (Task 2: rebuild on first Update after the split, from the stage, not only on the hour).
- **Player knocked into floodwater on a bank:** crossing applies only where the water is ankle deep, as today (Task 3 keeps the depth test, only widens the margin).
- **Dug pond beside the creek:** a dug pond's own water stays its own (WaterSource.Property is the parent; the sheet is its child so it answers as creek, zone null).

---

### Task 1: CreekRules (pure)

**Files:** Create `Scripts/Economy/CreekRules.cs`; Test `Tests/EditMode/CreekRulesTests.cs`.

**Interfaces (Produces):**
- `public static class CreekRules`
- `public const float HighWaterRise = 0.3f, FloodRise = 1.0f, FullFloodAtMm = 45f, CalmPast = 0.6f, FloodPast = 6f, SpringTaper = 10f, PondTaper = 15f, RebuildStep = 0.02f;`
- `public static float Rise(float stageMm, float highWaterAtMm, float flashFloodAtMm)`
- `public static float HalfWidth(float channelHalf, float rise)`
- `public static float RiseAt(float fromSpring, float toPond, float creekRise, float pondOffset)`: x0..1 over SpringTaper from the spring; within PondTaper of the pond end, lerp from creekRise (at PondTaper) to pondOffset (at 0).
- `public static float CrossingMargin(float baseMargin, float rise)` = baseMargin + (HalfWidth(0, rise) - CalmPast)
- `public static string RiseText(float peakRise)` -> "" below 0.05, else " It rose about {0.0} m."

- [ ] **Step 1: Tests** `RiseFollowsTheStage` (0->0, 15->0, 20->0.15, 25->0.3, 35->0.65, 45->1.0, 60->1.0); `SheetWidensWithTheRise` (HalfWidth(1,0)=1.6, HalfWidth(1,1)=7, HalfWidth(1,0.5)=4.3); `SpringEndDoesNotRise` (RiseAt(0,100,1,0)=0, RiseAt(5,100,1,0)=0.5, RiseAt(20,100,1,0)=1); `PondEndMeetsTheBassHole` (RiseAt(100,0,1,0.25)=0.25, RiseAt(100,15,1,0.25)=1, RiseAt(100,7.5,1,0.25)=0.625); `MarginGrowsWithTheFlood` (CrossingMargin(1,0)=1, CrossingMargin(1,1)=6.4); `SummarySaysHowHigh` (RiseText(0.82f)=" It rose about 0.8 m.", RiseText(0.02f)="").
- [ ] **Step 2:** Run `CreekRulesTests`. Expected: FAIL (missing).
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit `"Creek rising: the rules"`.

### Task 2: CreekSurface (the sheet)

**Files:** Create `Scripts/World/CreekSurface.cs`; Test `Tests/EditMode/CreekSurfaceTests.cs`.

**Interfaces:**
- Consumes: CreekRules (Task 1), `CreekFlow.SampleCount/PathPoint/HalfWidthOfSegment`, `StreamManager.Instance.StageMm/highWaterAtMm/flashFloodAtMm`, `PondManager.LevelOf/IsOverflowing("Bass Hole pond")`, `BassHoleRules.Offset`, `WaterSource.Property`, the "Creek Water" child BassHoleSurface makes.
- Produces: `public class CreekSurface : MonoBehaviour` with `public static CreekSurface Instance`, `public float CurrentRise { get; }` (the shown main rise, for Task 3), and a pure static `public static (Vector3[] vertices, int[] triangles) Sheet(IList<Vector2> path, IList<float> halfs, IList<float> heights, IList<float> rises, int across)` building one cross-section per sample (`across` vertices, flat at heights[i] + rises[i], half width `CreekRules.HalfWidth(halfs[i], rises[i])`), quads between neighbours, facing up.
- Behaviour: after BassHoleSurface has split (find child "Creek Water"; wait until it exists), split its mesh by triangle centroid: within the spring zone ("Spring Hollow" in WaterSource.Zones) -> spring part (kept on "Creek Water"), else creek strip (dropped). Record each CreekFlow sample's surface height = height of the nearest strip vertex (samples > 4 m from the spring and before the strip's end at the pond only; the same skip/stop rules as PropertyTerrainBuilder.WaterMesh: skip within 4 m of the spring, stop within 0.7 x 24 m of the pond centre (-185, -150)). Build child "Creek Flood Water" (same material, Water layer, MeshCollider) under the property water. Every 1 s: rise = CreekRules.Rise(stage...), per-sample RiseAt(distance along path from the first kept sample, distance to the last kept sample, rise, BassHoleRules.Offset(...)); rebuild when the main rise or the pond offset moves >= RebuildStep, and on the first Update after the split.
- [ ] **Step 1: Tests** `CalmSheetIsTodaysStrip` (two samples (0,0),(0,1), halfs 1, heights 5, rises 0, across 2 -> 4 vertices at x = +-1.6, y = 5); `FloodSheetIsWiderAndHigher` (rises 1 -> x = +-7, y = 6); `SheetHasQuadsBetweenSections` (3 samples, across 3 -> 2 x 2 x 2 triangles = 24 indices); `SheetFacesUp` (first triangle normal y > 0).
- [ ] **Step 2:** Run `CreekSurfaceTests`. Expected: FAIL.
- [ ] **Step 3:** Implement CreekSurface (across = 9).
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Play check (Claude): new game; StreamManager.DebugSetStage(0, 20, 30, 45, 0); at each, screenshot the creek near the cabin bridge/crossing and both ends; calm view matches before; the sheet spreads over low banks at 45; no step at spring or Bass Hole.
- [ ] **Step 6:** Commit `"Creek rising: the creek's water rises and spreads with the stage"`.

### Task 3: Crossing, placement, summary, docs

**Files:** Modify `Scripts/Managers/CreekCrossing.cs` (margin from `CreekRules.CrossingMargin(creekEffectChannelMarginMetres, CreekSurface.Instance?.CurrentRise ?? 0)` in both calls at lines 198/204), `Scripts/Managers/StreamManager.cs` (keep `awayPeakRise` beside `awayPeak`, the peak CreekRules.Rise of the stage while away; append `CreekRules.RiseText(awayPeakRise)` to the wake summary; reset with awayPeak), `05_Documentation/Game_Systems/Water_System.md` (BUILT note), `00_Project_Management/Development_Roadmap.md` (Built entry), create `06_AI_Collaboration/Creek_Rising_Playtest_Checklist.md`. Placement needs no code: the sheet is on the Water layer under the property water (verify in play).
- Test: `Tests/EditMode/CreekRulesTests.cs` (margin and summary already there); add `CreekCrossingTests.FloodWidensTheCrossing` only if CreekCrossing exposes the margin as a method: expose `public static float MarginFor(float baseMargin, float rise) => CreekRules.CrossingMargin(baseMargin, rise)`? No - CreekRules covers it; the wiring is checked in play.
- [ ] **Step 1:** Wire CreekCrossing and StreamManager as above.
- [ ] **Step 2:** Run CreekCrossingTests, StreamManager/flood tests, CreekRulesTests. Expected: PASS.
- [ ] **Step 3:** Play check (Claude): stage 45; stand on a flooded bank ankle deep -> pushed downstream (flash flood); try placing a structure on flooded ground -> refused; drop an item there -> refused; drain to 0 -> all normal.
- [ ] **Step 4:** Docs and checklist; commit `"Creek rising: floods reach the banks for crossing, wake summary, docs"`.
