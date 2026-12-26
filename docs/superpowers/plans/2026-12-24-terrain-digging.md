# Terrain Digging (sunken Root Cellar, Dirt and Stone) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dig real holes in the property's terrain for the Root Cellar (steps down to a room 1.8 m below the grass), with the dug Dirt and Stone heaped beside the hole as resources, Dirt from plain ground too, and Dirt used by raised beds and worn beds.

**Architecture:** A pure `GroundCutRules` (Homestead.Economy) describes each dug kind's cut; a runtime `GroundCuts` component opens and closes terrain holes on the play-time terrain copy (`RuntimeTerrain`), rebuilt from `WoodManager.Piles` whenever `WoodManager.PileChanged` fires or a save is restored, so nothing new is saved. Dirt is an ordinary Material item; the Dirt Heap is a new storage `PileKind` linked to its site through `jobCount`.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (Unity Test Runner through the Unity MCP: `run_tests` with `group_names` only, then `get_test_job`), Blender for art.

**Spec:** `docs/superpowers/specs/2026-12-24-terrain-digging-design.md`

## Global Constraints

- Branch `terrain-digging`. **No commits, merges or pushes unless Mike asks** (standing rule). Never stage `Resources/Art`, `Resources/Audio`, `Art/`, `07_Marketing`, `Claude outputs`, or the files Unity changes by itself (BasicPickaxe showcase, `Wild Boar/Demo/Settings/Showcase_HDRP.asset`, `Settings/SkyandFogSettingsProfile.asset`, the hearth prefab and surround art).
- The TerrainData asset is never modified: all holes go on the `RuntimeTerrain.Data(terrain)` copy.
- **No new save fields** and no SaveVersion change. New `PileKind` values are appended at the end of the enum.
- On-screen text: at most 3 lines, nothing smaller than today.
- Pure rules live in `Assets/Scripts/Economy` (assembly Homestead.Economy, visible to tests). Tests reach Assembly-CSharp types (`WoodManager`, `PlacedStructure`, `AxeTool`…) by reflection or source-text checks, as `SunsetTwilightTests` and `HandsTests` do.
- Numbers from the spec: floor **−1.8 m**; passage **1.3 m** wide, about **2.6 m** long, **9 steps of 0.2 m**; room **2 m × 2.6 m**, ceiling **2.3 m** above its floor; doorway **1.1 × 2.05 m** at ground level; mound crown about **1.5 m** above grass; apron about **0.8 m**; dig **60 blows**; build cost **10 Stone, 8 Logs, 4 Lumber, 30 Dirt**, **40 Hammer blows**; a full dig yields **60 Dirt and 10 Stone**; Dirt **10 kg**, about **$1**, not bought back; plain ground **4 blows a Dirt**, **one in eight** with a Stone; raised bed **4 Dirt** (one per quarter); worn bed top-up **2 Dirt** = one crop's worth.
- The full suite's 18 AiModelInboxTests failures ("Access denied" on OneDrive) are noise; any other failure is real.

## Review Focus

1. **An old save's cellar with something standing in front of its door.** The sunken cellar is longer than the old one. Expected: the doorway stays exactly where the old stone front was (local z 1.4) and the extra length goes backward, so nothing in front is cut and no saved position has to move. Test in Task 1 (`OldCellarKeepsItsDoorway`).
2. **An iron Shovel, or work efficiency, changes the number of blows.** Expected: a full dig still gives 60 Dirt and 10 Stone, because the yield follows dig progress, not swings. Test in Task 4 (`YieldFollowsProgressNotSwings`).
3. **Saving half-dug and loading again.** Expected: no Dirt or Stone given twice, the pit at the same depth, the heap as it was. Test in Task 5 (`ReloadedSiteYieldsOnlyNewProgress`).
4. **No room for the heap on the right of the site** (a tree, water or a building there). Expected: it goes on the left, then behind, and never inside a cut. Test in Task 5 (`HeapSpotAvoidsBlockedSides`).
5. **The player standing in the pit when the site is taken down** (the ground closes over them). Expected: lifted to the grass, not stuck under the terrain. Test in Task 2 (`BuriedPointIsLiftedToTheGround`).

---

### Task 1: Terrain holes on, the cellar's shape, and the cut rules

**Files:**
- Modify: `Assets/Settings/HDRP Balanced.asset`, `HDRP High Fidelity.asset`, `HDRP Performant.asset` (`supportTerrainHole: 1`, set through the editor with execute_code on each `HDRenderPipelineAsset`, not by hand)
- Modify: `Assets/Scripts/Economy/RootCellarRules.cs` (the sunken geometry)
- Create: `Assets/Scripts/Economy/GroundCutRules.cs`
- Test: `Assets/Tests/EditMode/GroundCutRulesTests.cs`

**Interfaces:**
- Produces, in `RootCellarRules` (local space, +Z the front, 0 the ground at the door):
  - `const float FloorDepth = 1.8f, StepRise = 0.2f; const int Steps = 9;`
  - `const float DoorFaceZ = 1.4f` (where the old stone front was, so old cellars keep their doorway), `PassageHalfWidth = 0.65f, PassageBackZ = -1.2f, RoomBackZ = -3.8f` (room 2.6 m deep; `InnerHalfWidth` stays 1.0)
  - `const float ReachMetres` — new: the apron's farthest corner from the origin
  - `static float FloorYAt(float localZ)` — 0 at the door face, falling 0.2 m per step along the passage, −1.8 m in the room
  - `static bool IsInside(float x, float z)` — inside the passage or the room
  - The old `InnerBack`, `InnerFront`, `FrontZ`, `OuterBack` and `OuterHalfWidth` are replaced. Every use of them is updated in Task 6.
- Produces:
  - `public struct CutRect { public float minX, maxX, minZ, maxZ; }` (local space, metres; +Z is the front)
  - `public static class GroundCutRules`
    - `const float CellMetres = 480f / 512f` (the property terrain's hole cell; callers pass the real value)
    - `static bool IsDugKind(int kind)` — takes `(int)PileKind` so Economy needs no PileKind; true for RootCellarSite and RootCellar only this round (callers pass the enum's int values through `DugKinds`, see Task 2)
    - `static CutRect[] HoleRects(string shape)` — `"root_cellar"`: the passage and the room, plus a 0.15 m margin
    - `static CutRect ApronRect(string shape)` — the outer edge the apron covers
    - `static float DepthAt(float digProgress, float fullDepth)` — `fullDepth * Clamp01(progress)`, 0 when progress is 0
    - `static List<(int x, int z)> Cells(CutRect[] rects, float originX, float originZ, float yawDeg, float terrainX, float terrainZ, float cellMetres, int cellsPerSide)` — every hole cell whose centre lies inside any rect after turning by yaw and moving to origin
    - `static bool CellsInsideApron(...)` — every cell's four corners inside the apron rect (the jagged edge always covered)

- [ ] **Step 1: Write the failing tests** — `GroundCutRulesTests`:
  - `DepthGrowsWithProgress`: `DepthAt(0, 1.8f) == 0`, `DepthAt(0.5f, 1.8f) == 0.9f`, `DepthAt(1.2f, 1.8f) == 1.8f`.
  - `TheCellarCutCoversPassageAndRoom`: the union of `HoleRects("root_cellar")` contains the points (0, 0.9) (in the passage) and (0, −2.0) (in the room), and not (2.5, 0).
  - `CellsTurnWithTheBuilding`: the same rects at yaw 0 and yaw 90 give the same number of cells, and at yaw 90 a cell at local (0, −2) lands at world (−2, 0) ± one cell.
  - `TheHoleEdgeIsAlwaysUnderTheApron`: for yaws 0, 17, 45, 90, 133 and origins offset by fractions of a cell, `CellsInsideApron` is true.
  - `OnlyTheCellarDigsThisRound`: `IsDugKind` is true for the two cellar kind numbers only (values read from the PileKind enum by reflection in the test).
  - `NineStepsDownToTheFloor`: `FloorYAt(DoorFaceZ) == 0`, `FloorYAt(-2f) == -1.8f`, and `Steps * StepRise == FloorDepth`.
  - `OldCellarKeepsItsDoorway` (Review Focus 1): `DoorFaceZ == 1.4f`, the value of the old `FrontZ`.
  - `TheShelvesAnswerFromInside`: `IsInside(0, -3)` true, `IsInside(0, 0)` true (on the steps), `IsInside(0, 2.5f)` false, `IsInside(1.5f, -3)` false.
- [ ] **Step 2: Run** `run_tests group_names ["GroundCutRulesTests"]`. Expected: compile error / FAIL (no GroundCutRules).
- [ ] **Step 3: Implement the RootCellarRules geometry and `GroundCutRules`.** The cut rects are built from the RootCellarRules constants plus a 0.15 m margin, never as separate literals. That gives the room x ±1.15, z from −3.95 to −1.2, and the passage x ±0.8, z from −1.2 to +1.55. The apron is x ±2.4, z from −4.6 to +2.2. Turn by yaw the way Unity does: x' = x cos + z sin, z' = −x sin + z cos, with yaw in degrees.
- [ ] **Step 4: Switch on terrain holes** in the three HDRP assets (`supportTerrainHole`), and check that the property terrain's material still renders (the terrain shader's holes keyword).
- [ ] **Step 5: Run** the group again. Expected: PASS.

### Task 2: GroundCuts — opening and closing holes

**Files:**
- Create: `Assets/Scripts/World/GroundCuts.cs` (a MonoBehaviour, added to the same object as `WoodManager` in World.unity by `WoodManager.Awake` if missing)
- Modify: `Assets/Scripts/Managers/WoodManager.cs` (`public event Action Restored`, invoked at the end of `RestoreState`)
- Test: `Assets/Tests/EditMode/GroundCutsTests.cs`

**Interfaces:**
- Consumes: Task 1's `GroundCutRules`, `RuntimeTerrain.Data(Terrain)`, `WoodManager.Piles`, `WoodManager.PileChanged`.
- Produces (instance, `GroundCuts.Instance`):
  - `void Reconcile()` — works out the wanted cells from every dug pile with `digProgress > 0` (sites) or built (RootCellar), compares them with the open cells, and calls `TerrainData.SetHoles` only on the changed block(s). Called on `PileChanged` (deferred to the next LateUpdate with a dirty flag), on `Restored`, and on Start.
  - `bool IsInsideCut(Vector3 world)` — inside any open cut's hole rects.
  - `float GroundY(Vector3 world)` — the terrain height outside cuts; inside one, the cut's floor at that spot (site: the pit floor at its depth; cellar: the passage steps or room floor, from Task 1's `RootCellarRules.FloorYAt(localZ)`).
  - `static Vector3 LiftOut(Vector3 world, float groundY, bool insideOpenCut)` — pure-ish helper: a point below `groundY` and not in an open cut comes back at `groundY + 0.05`.
  - `static readonly int[] DugKinds` — `(int)PileKind.RootCellarSite, (int)PileKind.RootCellar`.
  - `event Action CutsChanged` (used by Task 7 to hide and show ground props).

- [ ] **Step 1: Write the failing tests** — `GroundCutsTests` (test terrain made in the test: `new TerrainData { heightmapResolution = 33, size = (30, 10, 30) }`, a Terrain GameObject, GroundCuts reached by reflection; never the World scene):
  - `OpeningACutMakesHoles`: after a fake dug pile at progress 0.3 is reconciled, `GetHoles` is false (hole) at the cut's centre cell and true one cell outside the apron.
  - `RemovingThePileClosesTheGround`: after the pile is gone and Reconcile runs, every cell is true again.
  - `TwoCutsCloseIndependently`: two cuts; removing one keeps the other's cells open.
  - `TheAssetIsNeverTouched`: the source TerrainData's holes are all solid after the above.
  - `BuriedPointIsLiftedToTheGround` (Review Focus 5): `LiftOut((0, 2, 0), 5f, false).y == 5.05f`; `LiftOut((0, 2, 0), 5f, true).y == 2f`.
- [ ] **Step 2: Run** `group_names ["GroundCutsTests"]`. Expected: FAIL.
- [ ] **Step 3: Implement GroundCuts.** Reconcile works on a dictionary of open cells, keyed by cell and counting how many cuts use each one. It writes only the bounding block of the changed cells, through `SetHoles(x, z, bool[,])`. Wire it to `PileChanged` and `Restored`. When a cut closes, run `LiftOut` on the player (`PlayerController` position, its y against `Terrain.SampleHeight`).
- [ ] **Step 4: Run** the group. Expected: PASS. Then run the full suite. Expected: only the 18 noise failures.

### Task 3: The cellar's cost and digging

**Files:**
- Modify: `Assets/Scripts/Economy/RootCellarRules.cs`, `Assets/Scripts/Managers/WellsAndOuthouses.cs` (`RootCellarCost`, the RootCellarSite stage list at the `site == PileKind.RootCellarSite` branches), `Assets/Scripts/Managers/WoodManager.cs` (the cellar's display/accept rules only if they list cost items)
- Test: `Assets/Tests/EditMode/SunkenCellarRulesTests.cs`; update any existing cellar test that pins 30 blows, the old cost or `ReachMetres` 2.6 (find with `Select-String RootCellarRules` in Tests)

**Interfaces:**
- Produces, in `RootCellarRules`:
  - `const int DigBlows = 60; const int SiteDirt = 30; const string DirtId = "dirt";`
  - `static bool DirtRequired(float buildProgress)` — false once hammering has started (old fully stocked sites aren't asked for Dirt)
- [ ] **Step 1: Write the failing tests** — `SunkenCellarRulesTests`:
  - `TheCostIncludesThirtyDirt`: the RootCellarSite cost (WellsAndOuthouses.RootCellarCost by reflection) holds stone 10, logs 8, lumber 4, dirt 30; the site's stage list accepts dirt.
  - `SixtyBlowsToDig`: `DigBlows == 60`.
  - `OldSitesHammeringAreNotAskedForDirt`: `DirtRequired(0) == true`, `DirtRequired(0.2f) == false`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** Copy update: `DugBanner` and `CostText` name the Dirt, and so does `RootCellarRules.BuiltMessage` ("Walk down the steps…"). Keep each prompt to 3 lines at most. The cellar's dismantle refund halves the new cost as it does today, so you get 15 Dirt back.
- [ ] **Step 4: Run** the group and the full suite. Expected: PASS, only the 18 noise failures.

### Task 4: Dirt, and the Dirt Heap

**Files:**
- Create: `Assets/Resources/Items/Materials/dirt.asset` (ItemDefinition, made with execute_code like the others: id `dirt`, "Dirt", Material category, 10 kg), `Assets/Scripts/Economy/DirtRules.cs`
- Modify: `Managers/WoodManager.cs` (append `DirtHeap` to `PileKind`; its name "Dirt Heap"; `Accepts`: dirt for R; `IsStore`; capacity), `World/WoodPile.cs` (`BuildPrimitives`: a heap mound scaled by `DirtRules.HeapScale`), `Economy/MarketCatalog.cs` (a Stocked row, $1, no buy-back), `Ledger.cs` (category), `Economy/KnowHowRules.cs` and `05_Documentation/.../Journal_KnowHow_Text.md` ("Dirt and Topsoil"; the existing test compares the two), item help for Dirt, the hand cart's carried kinds
- Test: `Assets/Tests/EditMode/DirtRulesTests.cs`

**Interfaces:**
- Produces, in `DirtRules`:
  - `const string DirtId = "dirt"; const int DirtCents = 100; const float DirtKg = 10f;`
  - `static int DirtUpTo(float progress, int fullDirt)` — `floor(Clamp01(progress) * fullDirt + 1e-4)`
  - `static int StoneUpTo(float progress, int fullStone)` — the same for Stone
  - `static (int dirt, int stone) YieldBetween(float before, float after, int fullDirt, int fullStone)` — the differences
  - `static float HeapScale(int dirt, int stone)` — 0.3 for one item, growing with the cube root of the load to 1.0 at 60 items
  - `static string TakeOrder(int stone, int dirt)` — the E prompt: "Take the Stone" first, then "Take the Dirt (n)"
- Produces in WoodManager: `PileKind.DirtHeap`; E on a heap takes all its Stone that fits, then as much Dirt as fits; R adds carried Dirt only; an empty heap is removed (the usual `NotifyChanged` → `RemovePile` when `IsEmpty && !IsBuilt`, so the heap is never "built").
- [ ] **Step 1: Write the failing tests** — `DirtRulesTests`:
  - `AFullDigGivesSixtyDirtAndTenStone`: `DirtUpTo(1, 60) == 60`, `StoneUpTo(1, 10) == 10`.
  - `YieldFollowsProgressNotSwings` (Review Focus 2): summing `YieldBetween` over 60 equal steps and over 45 equal steps (the iron Shovel) gives (60, 10) both times, and over 61 uneven steps too.
  - `TheHeapGrows`: `HeapScale(1,0) < HeapScale(30,5) < HeapScale(60,10) == 1`.
  - `StoneComesOffFirst`: `TakeOrder(2, 10)` starts with "Take the Stone"; `TakeOrder(0, 10)` is "Take the Dirt (10)".
  - `DirtIsAStoreThatTakesOnlyDirt` (reflection on WoodPileState.Accepts with kind DirtHeap): dirt true, stone false, logs false.
  - `DirtIsSoldNotBoughtBack`: the market row for `dirt` exists with 100 cents and no buy-back (by reflection on MarketCatalog).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** The heap primitive is a flattened sphere, earth-tinted like the cellar's EarthColor, with Stone shown as a few small grey boxes on it. Its spot is set by Task 5.
- [ ] **Step 4: Run** the group, the Know-how text test (`KnowHow` group) and the full suite. Expected: PASS, only the 18 noise failures.

### Task 5: Digging the site fills the heap

**Files:**
- Modify: `Player/AxeTool.cs` (`DigWell`: read `digProgress` before and after the blow and pass both on), `Managers/WellsAndOuthouses.cs` (`public void AddDigYield(WoodPileState site, float before, float after)` and `public static Vector3 HeapSpot(...)`)
- Test: `Assets/Tests/EditMode/DigYieldTests.cs`

**Interfaces:**
- Consumes: `DirtRules.YieldBetween`, `WoodManager.PlaceByCrew`, `GroundCuts.IsInsideCut`, `WoodManager.CanPlace`-style checks (`WellsAndOuthouses.CanPlace(PileKind.DirtHeap, point, site, out _)`).
- Produces:
  - `WellsAndOuthouses.AddDigYield(site, before, after)`: for a RootCellarSite only, it finds the heap whose `jobCount == site.id` (and makes it at `HeapSpot` if missing), then `Add`s the yield's Dirt and Stone to it and calls `NotifyChanged`. Fullness uses `RootCellarRules`: 60 Dirt, 10 Stone.
  - `static Vector3 HeapSpot(Vector3 origin, float yawDeg, Func<Vector3, bool> clear)`: the site's right side (local +X 3.4 m), then the left, then behind (local −Z 5.8 m); the first one `clear` accepts, else the right side anyway.
- [ ] **Step 1: Write the failing tests** — `DigYieldTests`:
  - `HeapSpotAvoidsBlockedSides` (Review Focus 4): with `clear` refusing the right side it returns the left; refusing both, it returns behind; the spot is never inside the cellar's apron rect.
  - `ReloadedSiteYieldsOnlyNewProgress` (Review Focus 3): `YieldBetween(0.5, 0.6, 60, 10)` plus `YieldBetween(0, 0.5, 60, 10)` equals `YieldBetween(0, 0.6, 60, 10)`; and source text: AxeTool's DigWell passes the progress from before the blow, not 0.
  - `OnlyTheCellarSiteMakesAHeap`: source text check that AddDigYield returns early for other kinds (the Well, Saw Pit, Vat and beds keep today's behaviour).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** Linking the heap through `jobCount = site.id` needs no new save field. A half-dug site from an old save gets its heap on the next blow, with no back-pay.
- [ ] **Step 4: Run** the group and the full suite. Expected: PASS.

### Task 6: The pit as you dig, and the finished sunken cellar

**Files:**
- Modify: `World/PlacedStructure.cs` (`BuildRootCellarSite`: an earth pit drawn at `GroundCutRules.DepthAt`, with four earth walls, a floor and a front ramp, plus colliders for the floor, walls and ramp), `World/WoodPile.cs` (`BuildRootCellar` rebuilt on the new geometry: the mound primitive over passage and room, the timber front at the door face, passage walls and plank roof, room walls and roof, two shelves, a ramp collider under nine visible steps, the SwingDoor at the door face; `CellarFramePieces` updated; the food boxes on the shelves at the new floor height; the interaction box at the shelves), `Economy/RootCellarRules.cs` (`IsInside` already new, from Task 1)
- Old saves need no position change: the doorway is where the old front was (Task 1). Modify `World/GroundCuts.cs` instead. On `Restored`, a homesteader standing inside a finished cellar's footprint above its floor is put 1 m outside its door (`RootCellarRules.DoorFaceZ + 1` along its facing, at the ground). That's the spec's "placed just outside its door".
- Test: `Assets/Tests/EditMode/SunkenCellarViewTests.cs` (source-text checks, the way `TanningFixesTests` does)

**Interfaces:**
- Consumes: `RootCellarRules` (Tasks 1 and 3), `GroundCuts.GroundY`/`IsInsideCut` (Task 2), `GroundCutRules.DepthAt` (Task 1).
- [ ] **Step 1: Write the failing tests:**
  - `ThePitDeepensWithTheDig`: the site builder uses `GroundCutRules.DepthAt(state.digProgress, RootCellarRules.FloorDepth)`.
  - `TheCellarHasStepsAndARoomBelow`: `BuildRootCellar` places the room floor at `-RootCellarRules.FloorDepth`, has a ramp collider spanning the passage, and creates the SwingDoor at `DoorFaceZ` at ground level.
  - `TheStorageIsUnchanged`: storage still uses `CapacityKg` 300 and the Cellar clock (unchanged lines present).
  - `ASavedHomesteaderInsideIsPutOutside`: GroundCuts' Restored handler moves the player to `DoorFaceZ + 1` along the cellar's facing (source text).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the group and the full suite. Expected: PASS.
- [ ] **Step 5: Play check** (Claude, World scene opened directly, editor run-in-background on for the test only, set back after). Place a site with the debug keys or `DebugPlace`. Dig it in steps through `digProgress` and look at screenshots at 0.1, 0.5 and 1. Build it, walk the steps (the controller climbs them both ways) and stand at the shelves. Then take it down and check the ground closes. Look at it from outside, from the steps, and from the edge of the apron (no sky or gaps showing).

### Task 7: What lives on the ground, and what walks on it

**Files:**
- Modify: `World/GroundCuts.cs` (hide/show), `Wildlife/Animal.cs` (`MoveToward`: a step whose `next` is inside a cut turns away, as on water), `World/FreeRangeRoam.cs` (`OpenGround`: false inside a cut and around unbuilt dug sites), `World/GoatHerd.cs`, `World/RabbitHerd.cs` (target spots not inside a cut), `Player/CartHandler.cs` (a wheel point inside a cut blocks the step, like deep water), `Wildlife/Carcass.cs` (settles on `GroundCuts.GroundY`)
- Test: `Assets/Tests/EditMode/GroundLifeTests.cs` (source-text checks plus one reflection check on `FreeRangeRoam.OpenGround` with a fake cut)

**Interfaces:**
- Consumes: `GroundCuts.Instance.IsInsideCut`, `GroundY`, `CutsChanged`.
- Produces: `GroundCuts` hides (SetActive false) every TallGrass, forage patch, forest-floor prop and loose stone pickup whose position is inside an open cut. It remembers what it hid and shows only those again when the cut closes. It never touches harvested-and-hidden grass (the TallGrass save state wins).
- [ ] **Step 1: Write the failing tests:**
  - `GrassInACutIsHiddenAndComesBack`: a TallGrass placed in a test cut is inactive after Reconcile and active after the cut closes, while one already hidden by harvest stays hidden.
  - `AnimalsTurnAwayFromCuts`, `CartsStopAtCuts`, `CarcassesSettleOnTheFloor`: each file calls `GroundCuts` at the step named above (source text).
  - `FreeRangeBirdsAvoidCuts`: `OpenGround` is false at a point inside a fake cut.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** Keep every check cheap: `IsInsideCut` first tests a bounding box per cut, and is false when no cut is open.
- [ ] **Step 4: Run** the group and the full suite. Expected: PASS.

### Task 8: Dirt from plain ground

**Files:**
- Modify: `Player/AxeTool.cs` (`UpdateDigging`: after the stump and bank checks, when the Shovel's hit is the terrain collider and `DirtRules.IsOpenGround(...)` holds, a new branch `DigGround(point)`; status "Digging up Dirt" with progress; idle text mentions it), `Economy/DirtRules.cs`
- Test: `Assets/Tests/EditMode/GroundDirtTests.cs`

**Interfaces:**
- Produces in `DirtRules`:
  - `const int GroundBlowsPerDirt = 4; const int StoneOneIn = 8;`
  - `static bool IsOpenGround(bool hitTerrain, bool bankOrWater, float nearestPileMetres, bool insideCut)` — terrain hit, no bank or water, no pile within 1.5 m, not in a cut
  - `static bool StoneWith(int dirtCount, int seed)` — deterministic: true for one in eight, from a hash of the count and the player's id/seed, so tests are fixed
- Behaviour: every `GroundBlowsPerDirt` blows add 1 Dirt to the pack, or drop it beside the player when the pack is full (`WoodManager.DropPile`). A Stone comes with it when `StoneWith` says so. The iron Shovel's factor applies, as on every dig (`ToolRules.BlowsNeeded`).
- [ ] **Step 1: Write the failing tests:**
  - `OpenGroundOnlyWhereNothingElseIs`: true for (true, false, 5, false); false if any of the other conditions changes.
  - `OneDirtInEightBringsAStone`: over counts 1 to 800, `StoneWith` is true 100 ± 15 times.
  - `ExistingShovelTargetsComeFirst`: source text, so the open-ground branch sits after the site, Outhouse, stump and bank checks in `UpdateDigging`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the group and the full suite (the Shovel, Pottery and AxeTool groups especially). Expected: PASS.

### Task 9: Dirt for raised beds and worn beds

**Files:**
- Modify: `Economy/GardenRules.cs`, `Player/AxeTool.cs` (`DigWell`'s raised-bed fill branch), `World/GardenBeds.cs` (E at a worn bed, beside `CanFertilize`/`Fertilize`)
- Test: `Assets/Tests/EditMode/BedDirtTests.cs`

**Interfaces:**
- Produces in `GardenRules`:
  - `const int RaisedBedDirt = 4; const int TopUpDirt = 2;`
  - `static int RaisedDirtDue(float before, float after)` — `ceil(after * 4) - ceil(before * 4)` (the first blow takes the first Dirt; a filled bed, progress 1, is never asked)
  - `static float AfterTopUp(float soilSpent)` — less spent by one average crop's wear (GardenRules' own per-crop wear constant), not below 0
  - `RaisedNeedsDirt` prompt: "Raised Bed - needs Dirt to fill (dig some up with the Shovel)"
- Behaviour: a blow on a raised bed whose `RaisedDirtDue > 0` takes that Dirt from the pack first, and with no Dirt it refuses and shows the prompt. E at a worn bed carrying 2+ Dirt, when Fertilizer isn't the action, spreads the top-up (`TopUpDirt`). Fertilizer and Rabbit Manure are still chosen first when carried.
- [ ] **Step 1: Write the failing tests:**
  - `FourDirtFillABed`: summing `RaisedDirtDue` over 10 equal steps from 0 to 1 is 4; `RaisedDirtDue(1, 1) == 0`; `RaisedDirtDue(0.5f, 1) == 2`.
  - `TopUpGivesBackOneCrop`: `AfterTopUp(1) == 1 - perCrop`; `AfterTopUp(0.1f) >= 0`.
  - `FertilizerStillComesFirst`: source text, so CanFertilize is checked before the top-up in GardenBeds' E handling.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement** (Build-tab help text for the Raised Bed updated to name the Dirt).
- [ ] **Step 4: Run** the Garden groups and the full suite. Expected: PASS.

### Task 10: The cellar's art

**Files:** Blender sources in `Art/Blender_Work/structure_rootcellar_hd/`, exports to `Resources/Art/` (not committed). Modify `World/ArtSwap.cs` only if the cellar moves to the ArtSwap path; otherwise the existing `WoodPile.UseArt` path with `CellarFramePieces`.

**Depends on:** Mike's ComfyUI model of his reference picture, in the ComfyUI `Assets/Structures` or `Props` folder. Until it arrives, the primitives from Task 6 stand in.

- [ ] **Step 1: Exterior.** Use the homestead-blender-art skill's import and bake helpers, as for the tanning vat. Decimate it to about 20k tris and scale it so the doorway is 1.1 m wide. Cut off the baked-in door and the five stakes, keep the vent pipe, and level it so the door sill sits at 0.
- [ ] **Step 2: Interior and dig stages.** Passage walls, a plank roof, nine steps, the log room and shelves to RootCellarRules' numbers; the pit's earth walls and ramp; the Dirt Heap mound. Texture them to match the exterior.
- [ ] **Step 3: Import** to `Resources/Art/structure_rootcellar.prefab` (backing up the November art to `Art/AI_Models/_backups/structure_rootcellar_nov_handbuilt/` first), then `structure_rootcellarsite` and `structure_dirtheap` if those are used. Re-skin the SwingDoor with the model's planks.
- [ ] **Step 4: Check** with Blender composite renders, then in Play: day, night and rain, from outside and from inside.
- [ ] **Step 5: Record** it in `Art_Needed_List.md` (written through Blender Python, then read back) and ask Mike to look in game.

### Task 11: Wrap-up

- [ ] **Step 1:** Run the full suite. Expected: only the 18 noise failures.
- [ ] **Step 2:** Update `05_Documentation/Game_Systems/Food_Spoilage_and_Preservation.md` (Root Cellar section 6) and the Gardening doc (raised beds, the top-up), and add a short section to `Mining_Metalworking_System.md` saying terrain digging has started here.
- [ ] **Step 3:** Mike plays it: place, dig, heap, build, walk down, store food, save/load half dug and finished, take it down.
- [ ] **Step 4:** On Mike's word only: commit on `terrain-digging`, merge `--no-ff` to master, push, and delete the branch.
