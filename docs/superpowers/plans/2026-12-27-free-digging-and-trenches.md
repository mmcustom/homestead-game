# Free Shovel Digging and Trenches Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Shovel reshapes open ground (dig down, build up with Dirt), changed ground shows dug soil that grasses back, and marked-out cable and pipe trenches are dug as crisp cuts with a spoil bank, filled back in, and saved as lines for the later utilities rounds.

**Architecture:** Pure rules classes (`EarthworksRules`, `TrenchRules`, engine-free, in `Scripts/Economy`) hold every number and decision; an `Earthworks` manager (`Scripts/World`) owns the height changes and trenches, applies them to the play-time terrain copy, saves them, and raises `GroundChanged`. Trench stretches open through `GroundCuts` as external cuts; the spoil bank is a new storage pile kind reusing the Dirt Heap's E/R behaviour. `AxeTool` drives digging, building up and filling.

**Tech Stack:** Unity 6.3 HDRP, C#, Unity Test Framework (EditMode). Tests reach game code by reflection (the test assembly does not reference Assembly-CSharp; see `DirtWellPolishTests` for the `Game/Call/Value` helper pattern) or read source text.

**Spec:** `docs/superpowers/specs/2026-12-27-free-digging-and-trenches-design.md`

## Global Constraints

- Free dig: 4 blows a Dirt (`DirtRules.GroundBlowsPerDirt`, iron factor unchanged); each Dirt lowers the nearest height point 0.1 m and its 8 neighbours 0.05 m; Stone with about one Dirt in eight (`DirtRules.StoneWith`).
- Build up: R with Dirt, Shovel equipped, open ground: 1 Dirt raises 0.1 m / 0.05 m.
- Limits: no point more than 2.0 m below or above its original height; neighbouring points differ by at most 0.75 m (diagonal neighbours 0.75 × √2).
- Restored: a point within 0.05 m of its original height drops its height change.
- No free dig or build within 2 m of a tree trunk, within 1 m of water, on any structure, site, pile, fence, bed or cart, or on a ground cut's or trench's apron.
- Soil: changed ground painted with the dug-soil layer; grasses back after 30 game days of non-Winter time, fading over a further 10.
- Trench: Cable 0.6 m deep, Pipe 1.0 m deep; 0.45 m wide; up to 8 bends; legs ≥ 1 m; total ≤ 80 m; no crossing trenches, structures, water, trees (1 m of a trunk), ground cuts or ground steeper than 25°.
- Trench dig: 1 m stretch nearest the aim; Cable 6 blows, Pipe 10 (`ToolRules.BlowsNeeded`, iron factor); Cable 3 Dirt a metre, Pipe 5; Stone about one Dirt in eight; earth ramps at both ends (about 40°); no guard rail.
- Fill: R with Shovel on a dug stretch takes its Dirt from the spoil bank, then the pack; leaves a 0.1 m ridge that settles over 20 game days.
- Save key `"earthworks"` in the world file; old saves load with untouched ground; the TerrainData asset is never changed (edit `RuntimeTerrain.Data` only).
- New `PileKind` values are appended at the end of the enum.
- Every new visual uses one swap point for a prefab (Mike's standing rule): `Resources/Art/trench_stake`.

## Review Focus

1. **Digging right beside a building, fence or tree on a slope** — the brush's neighbours (up to 1.33 m away) must not lift or sink anything built; the block test covers the whole brush, not just the aim point. Test in Task 3.
2. **Loading a save made while standing in a dug hole or open trench** — the player must not end up under the ground or in the air. Test in Task 2 (heights applied before the player and dropped items settle).
3. **Filling a trench stretch while standing in it** — the player is lifted out, not buried. Test in Task 8.
4. **A trench laid across free-dug ground or a slope near 25°** — its stretches still cut cleanly and the apron covers the stair-stepped hole cells at every bend. Test in Task 5 (`CellsInsideApron` for bend stretches).
5. **Snow season on dug ground, then a seasonal repaint** — the soil comes back under the melt, not lost. Test in Task 4.

---

### Task 1: EarthworksRules — dig, build, limits, slump, soil fade

**Files:**
- Create: `01_Unity_Project/Homestead/Assets/Scripts/Economy/EarthworksRules.cs`
- Test: `01_Unity_Project/Homestead/Assets/Tests/EditMode/EarthworksRulesTests.cs`

**Interfaces:**
- Produces (all `public static` on `EarthworksRules`):
  - consts `float DigCentre = 0.1f, DigNeighbour = 0.05f, MaxDown = 2f, MaxUp = 2f, MaxStep = 0.75f, RestoredWithin = 0.05f, TreeClear = 2f, WaterClear = 1f, FreshDays = 30f, FadeDays = 10f;`
  - `bool Dig(float[,] heights, float[,] original, int x, int z)` — heights in metres, `[z, x]`; lowers centre/neighbours, clamps to `original - MaxDown`, then `Slump`; returns false (nothing changed) when the centre is already at the limit.
  - `bool Build(float[,] heights, float[,] original, int x, int z)` — the same upward, clamped to `original + MaxUp`.
  - `void Slump(float[,] heights, float[,] original, int x, int z, bool digging)` — spreads outward breadth-first from (x, z) until no 8-neighbour pair touched differs by more than `MaxStep` (`MaxStep * 1.41421f` diagonally): digging lowers the higher side, building raises the lower side; each point held within its own limits.
  - `bool IsRestored(float height, float original)`.
  - `float SoilWeight(float freshDays)` — 1 up to `FreshDays`, falling linearly to 0 at `FreshDays + FadeDays`.

- [ ] **Step 1: Write the failing tests** (reflection helper as in `DirtWellPolishTests`):
  - `DigLowersCentreTenCmAndNeighboursFive`: on a flat 5×5 grid of 10 m, `Dig(…,2,2)` → `[2,2]==9.9`, `[1,1]==9.95`, `[0,0]==10`.
  - `DigStopsTwoMetresDown`: 21 digs at one point → centre `== 8.0` (±0.001), the 21st returns false.
  - `BuildRaisesAndStopsTwoMetresUp`: mirror of the two above.
  - `DeepHoleBecomesABowlNotAShaft`: 9×9 grid, dig the centre 20 times → every adjacent pair differs ≤ 0.75 (+1e-4), diagonals ≤ 1.0607.
  - `SlumpRespectsEachPointsOwnLimit`: a neighbour whose original is 3 m lower is never pushed below its original − 2.
  - `RestoredWithinFiveCm`: `IsRestored(10.04f,10f)` true, `IsRestored(10.06f,10f)` false.
  - `SoilFadesAfterThirtyDaysOverTen`: `SoilWeight(0)==1`, `SoilWeight(30)==1`, `SoilWeight(35)==0.5`, `SoilWeight(40)==0`.
- [ ] **Step 2: Run** `run_tests` EditMode, group `EarthworksRulesTests`. Expected: FAIL (type not found).
- [ ] **Step 3: Implement `EarthworksRules`** in the file above (engine-free: `System.Math`, no `UnityEngine`).
- [ ] **Step 4: Run the group.** Expected: PASS (7).
- [ ] **Step 5: Commit** `git add` the two files and metas; `git commit -m "Earthworks: dig, build, limits and slump rules"`.

---

### Task 2: Earthworks manager — terrain copy, save, GroundChanged

**Files:**
- Create: `Assets/Scripts/World/Earthworks.cs`
- Modify: the World scene bootstrap that adds `GroundCuts` (find where `GroundCuts` is added — the same object/builder gets `Earthworks`).
- Test: `Assets/Tests/EditMode/EarthworksSaveTests.cs`

**Interfaces:**
- Consumes: `EarthworksRules` (Task 1); `RuntimeTerrain.Data(Terrain)`; `RuntimeTerrain.Source` (the pristine asset, the original heights); `SaveManager.Instance.Register`.
- Produces:
  - `public class Earthworks : MonoBehaviour, ISaveable` with `public static Earthworks Instance`, `SaveFile => "world"`, `SaveKey => "earthworks"`.
  - `[Serializable] public class EarthworksSaveData { public List<int> points; public List<float> change; public List<float> fresh; public List<TrenchSave> trenches; }` (point = `z * res + x`; `TrenchSave` filled in Task 7, an empty list until then).
  - `public bool TryDig(Vector3 world)` / `public bool TryBuild(Vector3 world)` — nearest height point to `world`; returns false at the limit; on success writes the touched window with `TerrainData.SetHeightsDelayLOD`, records changed points, resets their `fresh` to 0, raises `GroundChanged`.
  - `public event Action<Bounds> GroundChanged;` (world-space bounds of the touched window).
  - `public float ChangeAt(int x, int z)`; `public IEnumerable<(int x, int z, float fresh)> ChangedPoints`.
  - `public void SyncLod()` — calls `terrain.terrainData.SyncHeightmap()`; `AxeTool` calls it when the Shovel stops (Task 3).
  - Daily: once per game day (`TimeManager` day change), adds 1 to every point's `fresh` unless the season is Winter; points restored and with `SoilWeight(fresh) == 0` are dropped.
  - Restore order: `RestoreState` stores the data; the heights are applied in the same frame before `WoodManager.Restored` listeners run (subscribe with priority by applying inside `RestoreState` itself), then `GroundChanged` is raised for the whole changed area.

- [ ] **Step 1: Write the failing tests:**
  - `CaptureRestoreRoundTrip`: on a 33×33 test `TerrainData` attached to a test `Terrain`, `TryDig` at two points and `TryBuild` at one, `CaptureState` → JSON → fresh `Earthworks` on a fresh copy, `RestoreState` → identical `GetHeights` (±1e-5).
  - `OldSaveWithoutBlockLeavesGround`: no `RestoreState` call → heights equal the source asset's.
  - `RestoredPointLeavesTheSaveAfterItsSoilFades`: dig then build at the same point, advance 41 non-Winter days → `points` empty.
  - `SourceAssetNeverChanges`: after digging, `RuntimeTerrain.Source.GetHeights` is unchanged.
  - `LoadAppliesHeightsBeforeGroundSettles`: a listener on `GroundChanged` registered before `RestoreState` sees the new heights when called (pins Review Focus 2).
- [ ] **Step 2: Run** group `EarthworksSaveTests`. Expected: FAIL.
- [ ] **Step 3: Implement `Earthworks`** and add it beside `GroundCuts` in the World setup. Heights are kept in metres internally and written normalised (`/ terrainData.size.y`).
- [ ] **Step 4: Run.** Expected: PASS (5). Run `EarthworksRulesTests` too: PASS.
- [ ] **Step 5: Commit** `"Earthworks: height changes on the runtime terrain, saved"`.

---

### Task 3: Free digging and building up with the Shovel

**Files:**
- Modify: `Assets/Scripts/Player/AxeTool.cs` (`DigGround`, the R path for the Shovel, the stop-digging point)
- Modify: `Assets/Scripts/Economy/DirtRules.cs`
- Create: `Assets/Scripts/World/EarthworksBlockers.cs`
- Test: `Assets/Tests/EditMode/FreeDiggingTests.cs`

**Interfaces:**
- Consumes: `Earthworks.TryDig/TryBuild/SyncLod` (Task 2), `EarthworksRules` consts.
- Produces:
  - `DirtRules`: `public const string TooCloseToTree = "too close to the tree", NearWater = "too near the water", UnderBuilding = "can't dig under something built", AtTheLimitDown = "as deep as you can dig here", AtTheLimitUp = "as high as you can heap it here", NeedsDirt = "needs Dirt: dig some up with the Shovel";`
  - `public static class EarthworksBlockers { public static string Why(Vector3 world); }` — null when the whole brush (radius 1.4 m around the nearest height point) is clear; else one of the `DirtRules` texts. Checks: terrain trees within `EarthworksRules.TreeClear` of the brush (a grid of tree positions built once, rebuilt when `treeInstanceCount` changes); Water layer colliders within `WaterClear`; any collider of a `PlacedStructure`, `WoodPile`, fence, garden bed or the cart overlapping a 1.4 m sphere at the brush; `GroundCuts.Covers` or a trench apron (Task 6) at any brush point.
  - `DigGround`: on the 4th blow, `Earthworks.TryDig(point)`; false → `ToolStatus.Report(DirtRules.AtTheLimitDown)` and no Dirt; true → Dirt and Stone as today.
  - R with the Shovel on open ground and Dirt in the pack: hold R digs at the Shovel's blow rate; on each completed "blow" `TryBuild`, true → remove 1 Dirt; no Dirt → `NeedsDirt`; existing R meanings (sites, raised beds, heaps, trenches from Task 8) win first.
  - When the Shovel stops (no hit for 0.5 s or tool changed) → `Earthworks.SyncLod()`.

- [ ] **Step 1: Write the failing tests:**
  - `BlockerTextsAreThese` (source/const values above).
  - `BrushNextToABuildingIsBlocked`: a test cube with a `PlacedStructure` 1.2 m from the aim point (but 1.6 m from its origin) → `Why` returns `UnderBuilding` (pins Review Focus 1).
  - `BrushNearATreeIsBlocked`: a tree instance 1.9 m away → `TooCloseToTree`; 2.5 m → null.
  - `DigGroundCallsTryDig` and `ShovelRBuildsUpAndSpendsDirt`: source text checks that `DigGround` calls `Earthworks.Instance.TryDig(point)` before keeping the Dirt, and that the R path removes `DirtRules.DirtId` only when `TryBuild` returns true.
- [ ] **Step 2: Run** group `FreeDiggingTests`. Expected: FAIL.
- [ ] **Step 3: Implement** the blockers, `DigGround` change, R build-up and the LOD sync.
- [ ] **Step 4: Run** `FreeDiggingTests`, `DigYieldTests`, `DirtRulesTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"Free digging and building up with the Shovel"`.

---

### Task 4: The look — dug soil layer, grassing back, things on the ground follow

**Files:**
- Create: `Assets/Art/Terrain/dug_soil.terrainlayer` (diffuse `T_ground_beech_forest_soil_01_BC_SM`, normal `_N`, mask `_MT_AO_H_SM`, tile size 2.2 m, `diffuseRemapMax` = `DugEarthLook.Warm`)
- Create: `Assets/Scripts/World/EarthworksPaint.cs`
- Create: `Assets/Scripts/World/GroundFollowers.cs`
- Modify: `Assets/Scripts/World/SeasonalGround.cs` (base painting override), `Assets/Scripts/World/RuntimeTerrain.cs` (adds the layer)
- Modify: the dropped-item and carcass owners (find with `Select-String -Pattern "class DroppedItem|class Carcass"`): settle on `GroundChanged`
- Test: `Assets/Tests/EditMode/EarthworksLookTests.cs`

**Interfaces:**
- Consumes: `Earthworks.GroundChanged`, `Earthworks.ChangedPoints`, `EarthworksRules.SoilWeight`.
- Produces:
  - `RuntimeTerrain` adds the dug-soil layer once, after the creek banks, when `GroundCoverRules.MaxTerrainLayers` allows; `public static int SoilLayer(TerrainData)` (−1 when absent). **First** count the copy's layers with snow and leaves added; if adding one more would pass `MaxTerrainLayers`, use the terrain's existing dirt layer (the Terrain Demo `Dirt.terrainlayer`, if it is one of the base layers) as the soil layer instead, and record which in a code comment.
  - `SeasonalGround`: `public void OverrideBase(int x0, int z0, float[,,] patch)` writes into `baseAlphas` and repaints only those rows; `Earthworks` paint goes through it whenever `SeasonalGround.Instance` exists (directly to the terrain otherwise).
  - `EarthworksPaint`: on `GroundChanged` and on the daily tick, for each alpha texel over a changed point, `soil = SoilWeight(fresh)` (feathered one texel), other layers scaled by `1 − soil` from the pristine painting (`RuntimeTerrain.Source`).
  - `GroundFollowers`: a lookup (cells of 2 m) of `LooseStone`, ground wood, forest floor pieces and `WildMushroom` objects built once; on `GroundChanged` each one in the bounds is moved to the new `SampleHeight` keeping its offset above the old ground; `TallGrass` and `ForageNode` on a point with soil weight > 0.5 are put away (`SetActive(false)`) and brought back when it falls below.
  - Dropped items and carcasses in the bounds are set to the new ground height (+ their resting offset).

- [ ] **Step 1: Write the failing tests:**
  - `SoilLayerIsTheForestSoil`: `dug_soil.terrainlayer` diffuse name `T_ground_beech_forest_soil_01_BC_SM`.
  - `RuntimeCopyGetsTheSoilLayerWithinTheLimit`: after `RuntimeTerrain.Data`, layer count ≤ `MaxTerrainLayers` and `SoilLayer >= 0`.
  - `OverrideBaseSurvivesARepaint`: override a patch to full soil, run a snow-season repaint, then a thaw repaint → the patch's soil weight is back to 1 (pins Review Focus 5).
  - `StoneFollowsTheGround`: a `LooseStone` on a point, `TryDig` there → its y drops by the height change (±0.01).
  - `TallGrassPutAwayOnBareSoilAndBackWhenGrassed`.
- [ ] **Step 2: Run** group `EarthworksLookTests`. Expected: FAIL.
- [ ] **Step 3: Create the layer asset** with `execute_code` (as `mat_dug_earth` was made) and **implement** the four code pieces.
- [ ] **Step 4: Run** `EarthworksLookTests` plus `CreekBank*`, `SeasonalGround*`, `GroundCover*` groups. Expected: PASS.
- [ ] **Step 5: Commit** `"Dug ground shows soil, grasses back, and what lies on it follows"`.

**Play check A (Mike) before Task 5:** dig a hole and a pond-sized bowl, build a mound, walk and cart over them, goats roam over them, nothing floats, save/quit/load.

---

### Task 5: TrenchRules — layout, stretches, cuts, yields

**Files:**
- Create: `Assets/Scripts/Economy/TrenchRules.cs`
- Test: `Assets/Tests/EditMode/TrenchRulesTests.cs`

**Interfaces:**
- Consumes: `CutRect`, `GroundCutRules.Margin`, `GroundCutRules.Cells`, `GroundCutRules.CellsInsideApron`, `DirtRules.StoneWith`.
- Produces (`public static class TrenchRules`):
  - `public enum Kind { Cable, Pipe }`; `float Depth(Kind)` 0.6 / 1.0; `int Blows(Kind)` 6 / 10; `int DirtPerMetre(Kind)` 3 / 5; consts `Width = 0.45f, MaxBends = 8, MinLeg = 1f, MaxLength = 80f, MaxSlopeDegrees = 25f, RampDegrees = 40f, RidgeHeight = 0.1f, RidgeSettleDays = 20f, TreeClear = 1f`.
  - `string LayoutProblem(IReadOnlyList<(float x, float z)> points)` — null when fine; else `"too many bends"`, `"each stretch must be at least 1 m"`, `"a trench can be at most 80 m"`, `"the trench can't cross itself"`.
  - `struct Stretch { public int leg; public float cx, cz, yaw, length; public bool startEnd, finishEnd; }` and `List<Stretch> Stretches(IReadOnlyList<(float x, float z)> points)` — each leg cut into whole-metre stretches (the last of a leg takes the remainder, ≥ 0.5 m, else merged into the one before); `startEnd`/`finishEnd` mark the trench's first and last.
  - `CutRect Dug(Stretch s)` (±Width/2 × ±length/2), `CutRect[] HoleRects(Stretch s)` (dug grown by `GroundCutRules.Margin`), `CutRect Apron(Stretch s)` (hole grown by 0.67 m), `CutRect[] RingStrips(Stretch s, bool openBefore, bool openAfter)` (the two side strips always; an end strip only where the neighbouring stretch is not dug).
  - `float FloorY(Stretch s, Kind k, float localZ)` — `−Depth` except along the ramp at a `startEnd`/`finishEnd` stretch, rising at `RampDegrees` to 0 at the trench's end.
  - `int StoneFor(int dirtSoFar, int seed)` → `DirtRules.StoneWith`.

- [ ] **Step 1: Write the failing tests:**
  - `DepthsBlowsAndDirtByKind` (values above).
  - `LayoutRules`: 10 points → too many bends; a 0.8 m leg → min-leg text; legs totalling 81 m → max length; a figure-eight → crossing; an L of 5 m + 4 m → null.
  - `StretchesAreWholeMetresWithTheRemainderKept`: a 5.3 m leg → 5 stretches, last 1.3 m; a 5.6 m leg → 6, last 0.6 m.
  - `EveryHoleCellSitsUnderTheApronAtAnyTurnAndAtBends`: for yaws 0, 17, 45, 73 and an L-shaped trench's corner stretches, `CellsInsideApron(Cells(HoleRects…), Apron…)` is true with the property's 0.9375 m cells (pins Review Focus 4).
  - `RampsRiseToTheGroundAtBothEnds`: Pipe, `FloorY` at the far end's edge = 0, one metre in = −1.0 (clamped), slope ≈ tan 40°.
- [ ] **Step 2: Run** group `TrenchRulesTests`. Expected: FAIL.
- [ ] **Step 3: Implement `TrenchRules`** (engine-free).
- [ ] **Step 4: Run.** Expected: PASS (5).
- [ ] **Step 5: Commit** `"Trench rules: layout, stretches, cuts, ramps, yields"`.

---

### Task 6: GroundCuts takes trench stretches

**Files:**
- Modify: `Assets/Scripts/World/GroundCuts.cs`
- Test: `Assets/Tests/EditMode/GroundCutsTrenchTests.cs`

**Interfaces:**
- Consumes: `TrenchRules` (Task 5).
- Produces:
  - `public struct ExternalCut { public Vector3 origin; public float yaw; public CutRect[] rects; public CutRect[] dug; public CutRect apron; public System.Func<float, float> floorY; }` (`floorY(localZ)` → height below `origin.y`, ≤ 0).
  - `public void SetExternal(string owner, IReadOnlyList<ExternalCut> cuts)` — replaces that owner's cuts and marks dirty; `Reconcile` adds them to the hole cells, `IsInsideCut`, `IsCovered`, `Blocks`, `Covers` and `GroundY` (inside one, `origin.y + floorY(localZ)`).
  - `Cut` gets `Func<float,float> floorY` (null for pile cuts: behaviour unchanged).
- [ ] **Step 1: Write the failing tests:** `ExternalCutOpensItsCells`, `ExternalCutBlocksAndCovers`, `GroundYFollowsTheRamp` (an external cut with a ramp `floorY`), `ReplacingAnOwnersCutsClosesTheOld`, and the existing `GroundCutsTests` unchanged.
- [ ] **Step 2: Run** groups `GroundCutsTrenchTests`, `GroundCutsTests`, `SunkenPitTests`. Expected: new FAIL, old PASS.
- [ ] **Step 3: Implement** the external cuts in `GroundCuts`.
- [ ] **Step 4: Run** the three groups. Expected: PASS.
- [ ] **Step 5: Commit** `"GroundCuts: external cuts with a sloped floor, for trenches"`.

---

### Task 7: Trenches in Earthworks, laid out from the Build tab

**Files:**
- Modify: `Assets/Scripts/World/Earthworks.cs` (trench list, save, cuts)
- Create: `Assets/Scripts/World/TrenchLayout.cs` (the multi-click placement mode and ghost)
- Create: `Assets/Scripts/World/TrenchVisuals.cs` (stakes and string, open stretches' walls/floor/apron, filled ridges)
- Modify: `Assets/Scripts/UI/CraftingScreen.cs` (two Build entries)
- Modify: `Assets/Scripts/Managers/WoodManager.cs` (append `PileKind.TrenchSpoil`)
- Test: `Assets/Tests/EditMode/TrenchLayoutTests.cs`

**Interfaces:**
- Consumes: Tasks 2, 5, 6; `DugEarthLook.Apply`, `GroundSkirt.Ring`, `PlacementGhost` colours.
- Produces:
  - `[Serializable] public class TrenchSave { public int id; public int kind; public List<float> xs; public List<float> zs; public List<bool> dug; public List<bool> filled; public List<float> ridgeDays; public int spoilPileId; public string laid; }` (`laid` reserved, always empty this round).
  - `Earthworks`: `public IReadOnlyList<TrenchSave> Trenches`; `public TrenchSave AddTrench(TrenchRules.Kind kind, List<(float x, float z)> points)`; `public void RemoveTrench(int id)`; `public string TrenchLayoutProblem(TrenchRules.Kind, IReadOnlyList<(float x,float z)>)` = `TrenchRules.LayoutProblem` + world checks (structures, water, trees within 1 m, ground cuts, slope > 25° sampled every 0.5 m along the legs, other trenches); after any trench change it calls `GroundCuts.Instance.SetExternal("trenches", …)` for every dug, unfilled stretch.
  - Build tab entries **"Trench (cable, 0.6 m)"** and **"Trench (pipe, 1.0 m)"**, free, note "Free to lay out. Dig it with the Shovel; earth goes on its spoil bank."; act: close the screen, `TrenchLayout.Begin(kind)`.
  - `TrenchLayout`: left click adds a point at the aim (6 m reach), the ghost line (and its apron) follows the aim, green/red by `TrenchLayoutProblem`; E or a click on the last point finishes (≥ 2 points); Esc/right click cancels; on finish `AddTrench`. HUD shows `"Trench: 12.4 m, 2 bends - click to add a point, E to finish"`.
  - `TrenchVisuals`: one per trench; stakes (`Resources/Art/trench_stake` swap point, a primitive post until then) at every point and a string between; per dug stretch the earth walls and floor (`DugEarthLook`), apron via `GroundSkirt.Ring` with `TrenchRules.RingStrips`, lift offset `0.03 + 0.002 × leg` so legs' aprons never z-fight.
  - The Hammer on an undug trench's stake removes it (`RemoveTrench`).
  - `EarthworksBlockers.Why` also returns `"can't dig on the trench line"` within 1.6 m of any trench leg, dug or not (the spec keeps free digging off a trench and its apron).
- [ ] **Step 1: Write the failing tests:** `TwoBuildEntries` (source text), `AddTrenchSavesAndRestores` (round trip of a 3-point trench), `LayoutRejectsAStructureAndAWaterCrossing`, `RemoveUndugTrench`, `PileKindAppended` (`TrenchSpoil` is the last enum value).
- [ ] **Step 2: Run** group `TrenchLayoutTests`. Expected: FAIL.
- [ ] **Step 3: Implement** the pieces above.
- [ ] **Step 4: Run** `TrenchLayoutTests` and `EarthworksSaveTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"Trenches: laid out from the Build tab, staked, saved"`.

---

### Task 8: Digging, spoil bank and filling trenches

**Files:**
- Modify: `Assets/Scripts/Player/AxeTool.cs` (trench dig target, before plain ground)
- Modify: the Shovel R handler (Task 3's path) for filling
- Modify: `Assets/Scripts/World/WoodPile.cs` (`TrenchSpoil` storage and ridge drawing), `Assets/Scripts/Managers/WoodManager.cs` (storage rules shared with `DirtHeap`)
- Modify: `Assets/Scripts/World/Earthworks.cs`
- Test: `Assets/Tests/EditMode/TrenchDigTests.cs`

**Interfaces:**
- Consumes: Tasks 5–7.
- Produces:
  - `Earthworks`: `public bool TrenchAt(Vector3 world, out int trenchId, out int stretch)` (on the staked line within 0.6 m, or inside an open stretch); `public bool DigStretch(int trenchId, int stretch)` (marks dug, creates the `TrenchSpoil` pile on the first dug stretch beside the trench's start on its left, adds `DirtPerMetre × length` Dirt (rounded) and the Stone share to it, refreshes cuts); `public bool FillStretch(int trenchId, int stretch, out string why)` (needs that Dirt from the spoil pile then the pack; marks filled, closes its cut, starts its ridge; lifts the player out via `GroundCuts`' existing lift-out when standing in it; `why` = `"needs N Dirt"`).
  - `AxeTool`: Shovel on a trench stretch → `ToolStatus.Report($"Digging trench - {dugMetres:0} of {totalMetres:0} m", progress)`; `TrenchRules.Blows(kind)` via `ToolRules.BlowsNeeded` → `DigStretch`.
  - `PileKind.TrenchSpoil` behaves as `DirtHeap` for E (Stone then Dirt) and R (puts Dirt) and is drawn as `EarthHeap` ridges along the trench's left side (one per dug stretch, sized by its share of the pile's Dirt), with child box colliders so the look ray finds it along its length; when empty and the trench is gone, it is removed.
  - Daily tick: `ridgeDays` count up; a filled stretch's ridge (a 0.1 m `EarthHeap`-profile strip) shrinks to nothing at 20 days; a trench whose every stretch is filled and settled (or never dug) is removed with its stakes.
- [ ] **Step 1: Write the failing tests:**
  - `CableStretchGivesThreeDirtPipeFive` (`DigStretch` on each kind → spoil pile Dirt 3 and 5 for 1 m stretches).
  - `SpoilBankTakesStoneFirstAndAcceptsDirt`.
  - `FillUsesBankThenPack` (bank 2, pack 1, cable stretch → fills; bank 0, pack 0 → `"needs 3 Dirt"`).
  - `FillingWhileStandingInItLiftsThePlayerOut` (pins Review Focus 3).
  - `RidgeSettlesAndTrenchDisappears` (fill all, 20 days → trench and spoil pile gone).
- [ ] **Step 2: Run** group `TrenchDigTests`. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `TrenchDigTests`, `TrenchLayoutTests`, `CartTests`, `DirtRulesTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"Trenches: dig by the metre, spoil bank, fill back in"`.

---

### Task 9: Know-how, docs, full suite, play check

**Files:**
- Modify: `Assets/Scripts/Economy/KnowHowRules.cs` (Dirt/digging entry), `00_Project_Management/Development_Roadmap.md` (status), `05_Documentation/Game_Systems/Art_Checklist.md` (`trench_stake` row, needed)
- Test: `Assets/Tests/EditMode/EarthworksKnowHowTests.cs`

- [ ] **Step 1: Write the failing test** `KnowHowTellsDiggingAndTrenches`: the entry text contains "hold click", "R with Dirt", "Trench (cable", "Trench (pipe", "spoil bank", "fills it back in".
- [ ] **Step 2: Run** it. Expected: FAIL.
- [ ] **Step 3: Write the Know-how text** (plain words, the spec's numbers), the roadmap status line, the art checklist row.
- [ ] **Step 4: Run the full EditMode suite.** Expected: all pass except the 18 known `AiModelInboxTests` OneDrive-lock failures; no compile errors in the console.
- [ ] **Step 5: Commit** `"Earthworks: Know-how, roadmap, art checklist"`.

**Play check B (Mike):** lay out a bent cable trench and a pipe trench; dig, step in and out at the ramps, take Dirt from the spoil bank, fill back in; snow on dug ground; grass coming back (debug day skip); save, quit, load with the player standing in a trench.
