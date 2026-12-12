# Modular Small Cabin Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** New Small Cabins are built piece by piece from a blueprint. Every unbuilt piece shows as a see-through ghost, takes its own materials (R in, E out) and is hammered in on its own. When the last required piece is in, the site becomes a working, bigger cabin made of Mike's new modular art.

**Architecture:**
- **Pure layer, tested in edit mode:** `BlueprintRules` holds the step gating, stocking caps, blows, completion and refunds. `SmallCabinBlueprint.Default()` holds the piece list. `CabinLayout` holds the footprint, eaves and roof for the old and new cabins.
- **Saving:** a blueprint site is a `WoodPileState` of a new kind, `CabinBlueprintSite`. Each piece's state is saved in an appended list. When it finishes it turns in place into a new kind, `ModularCabin`, which every "finished cabin" check treats like `Cabin`.
- **In the world:** each piece is its own GameObject carrying a `BlueprintPieceView` (an `IInteractable`), so aiming picks the piece. The Hammer gets one new branch in `AxeTool.UpdateHammering`.

**Tech Stack:** Unity 6 HDRP, C#, NUnit edit-mode tests (`Assets/Tests/EditMode`), run through MCP for Unity `run_tests`. Art is in `Art/Blender_Work/mod_log_wall/` (FBX with embedded textures, plus HDRP basecolor/normal/mask PNGs).

**Spec:** `docs/superpowers/specs/2026-12-11-modular-buildings-design.md` (approved by Mike 2026-12-11)

Paths below are relative to `01_Unity_Project/Homestead/` unless they start with `docs/`, `Art/` or `05_Documentation`.

## Global Constraints

**Saves**
- New `PileKind` values go on the end of the enum, after `FenceSupply`, in this order: `CabinBlueprintSite, ModularCabin`. New `WoodPileState` fields go on the end too, so older saves load them empty.
- A finished `Cabin` in an old save keeps its old size, look, hearth and behaviour. An unfinished `CabinSite` in an old save finishes the old way. Only **new** placements are blueprint sites. The Build screen stops offering the old `CabinSite`.

**Scope**
- Only the Small Cabin changes. No other site changes behaviour.

**Cabin size and frame**
- Inside, the cabin is 6.0 m along the front wall by 4.5 m deep. Wall centre lines are 6.3 m by 4.8 m.
- Walls are 2.7 m tall (side walls 2.85 m). The floor top is 0.30 m above the footing top. The roof deck underside is at 2.75 m on the eave walls' centre line, with a rise of 0.8 per metre of run.
- The eaves overhang 0.5 m and the gables 0.45 m.
- The door is on the front long wall. The ridge runs along the front wall.

**Build order**
- Steps 1 Foundation, 2 Floor, 3 Walls, 4 Gables, 5 Roof, 6 Front steps, 7 Door.
- Every **required** piece of a step must be built before any piece of the next step can be stocked. Within a step, any order.
- Optional pieces never block completion. This plan has none; the system only has to allow them.

**Building a piece**
- Each piece has its own materials.
- R stores what the player carries into the piece being aimed at, only up to what it still needs.
- E takes stocked materials back until the Hammer has started on that piece.
- Hold click with the Hammer to build a fully stocked piece. Its progress is kept if the player stops.
- Hammer time: the blows for one piece are `BlueprintRules.BlowsPerPiece = 3`, scaled by the piece's `blowWeight` (default 1). The whole cabin should take about as long as the old cabin, or a little longer: more steps, not more grind.

**Finished cabin**
- A ghost or partly built site gives no shelter, no sleep, no rain catchment and no eave snapping.
- The fireplace is optional and not in this plan. A finished modular cabin has no hearth. The existing Cabin Propane and Electric Heaters work in it.

**Taking a cabin down**
- A finished modular cabin dismantles like today: with the Hammer, half its materials back, rounded down.
- A partly built site taken down with the Hammer returns everything stocked but not yet hammered in full, plus half of each built piece's materials, rounded down.

**Screen text**
- On-screen text must not get smaller or more crowded. Mike has trouble reading small text, so each piece's prompt is at most 3 short lines.

**Working rules**
- Never commit. Mike commits himself when he says "commit". Each task ends by listing its changed files.
- Tests may use pure static classes directly. For engine types, assert on source text the way `PoleBarnB1Tests.SourceText` does.
- Every new visual has one swap point: `Resources/Art/Modular/<artId>.prefab`. Where it is missing, a primitive box of the piece's `fallbackSize` stands in.

## Review Focus

1. **Loading an old save with a finished `Cabin` or a half-stocked `CabinSite`.** It loads, looks and works exactly as before, including sleep, its hearth, rain barrels and dismantling. Pinned in Task 3 (source asserts) and in Task 8's Play Mode check.
2. **R on a piece whose step hasn't been reached yet** (for example a wall before the floor is done). Nothing is taken, and the prompt says "Build the Floor first". Pinned in Task 1.
3. **E on a piece the Hammer has started.** Nothing comes back, and the prompt has no take-back line. Pinned in Task 1 and Task 5.
4. **Placing a blueprint site next to another structure or a tree, or on a slope.** It is refused using the new, bigger footprint (the 7.2 m × 5.8 m roof), not the old 4 m × 5 m. Pinned in Task 2 and Task 7.
5. **Saving and loading in the middle of a build.** Every piece comes back built or ghost, with its stocked materials and hammer progress. Pinned in Task 3 (round trip through `JsonUtility`) and Task 8.

---

### Task 1: Blueprint data and rules (pure)

**Files:**
- Create: `Assets/Scripts/World/Blueprints/BuildingBlueprint.cs`
- Create: `Assets/Scripts/World/Blueprints/BlueprintRules.cs`
- Create: `Assets/Scripts/World/Blueprints/SmallCabinBlueprint.cs`
- Test: `Assets/Tests/EditMode/ModularCabinRulesTests.cs` (new)

**Interfaces:**
- Produces:
  - `[Serializable] public class BlueprintCost { public string itemId; public int count; }`
  - `[Serializable] public class BlueprintPiece`:
    - Identity: `public string id; public string name; public int step; public bool optional;`
    - Placement in ring coordinates (Blender convention: X along the front wall, Y front to back, Z up, in metres; ring (0,0,0) is the front-left corner's centre at the footing top): `public Vector3 ringPosition; public float ringRotZ;`
    - Art: `public string artId; public Vector3 fallbackSize;`
    - Build: `public List<BlueprintCost> cost; public float blowWeight = 1f;`
  - `public class BuildingBlueprint : ScriptableObject { public string displayName; public string[] stepNames; public List<BlueprintPiece> pieces; }`
  - `[Serializable] public class BlueprintPieceState { public string id; public bool built; public float progress; public List<WoodStack> stocked = new List<WoodStack>(); }`
  - `public static class BlueprintRules`:
    - `const int BlowsPerPiece = 3;`
    - `static int CurrentStep(BuildingBlueprint bp, IList<BlueprintPieceState> states)`: the lowest step that still has an unbuilt required piece; `stepNames.Length` once all are built.
    - `static bool StepOpen(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece)`: `piece.step <= CurrentStep(...)`.
    - `static int StillNeeds(BlueprintPiece piece, BlueprintPieceState state, string itemId)`
    - `static int Accepts(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece, BlueprintPieceState state, string itemId, int offered)`: 0 when the step isn't open, when the piece is built or when its progress is above 0. Otherwise `min(offered, StillNeeds)`.
    - `static bool CanTakeBack(BlueprintPieceState s)`: `!s.built && s.progress <= 0f`.
    - `static bool FullyStocked(BlueprintPiece p, BlueprintPieceState s)`
    - `static int Blows(BlueprintPiece p)`: `max(1, round(BlowsPerPiece * p.blowWeight))`.
    - `static bool Complete(BuildingBlueprint bp, IList<BlueprintPieceState> states)`: every required piece is built.
    - `static List<BlueprintPieceState> NewStates(BuildingBlueprint bp)`
    - `static BlueprintPieceState StateFor(IList<BlueprintPieceState> states, string id)`: returns null if missing.
    - `static List<BlueprintCost> Refund(BuildingBlueprint bp, IList<BlueprintPieceState> states)`: all stocked materials of unbuilt pieces in full, plus half (rounded down) of each built piece's cost. Merged by item.
    - `static List<BlueprintCost> TotalCost(BuildingBlueprint bp, bool includeOptional)`
    - `static string NotYet(BuildingBlueprint bp, BlueprintPiece piece, IList<BlueprintPieceState> states)`: `"Build the {stepNames[CurrentStep]} first"`.
  - `public static class SmallCabinBlueprint`:
    - `static BuildingBlueprint Default()`: built in code with `ScriptableObject.CreateInstance`.
    - `static BuildingBlueprint Load()`: `Resources.Load<BuildingBlueprint>("Blueprints/SmallCabin")`, falling back to `Default()`.

- [ ] **Step 1: Write the failing tests** in `ModularCabinRulesTests`:
  - `TheCabinHasSevenStepsInOrder`: the `stepNames` equal `{"Foundation","Floor","Walls","Gables","Roof","Front steps","Door"}`.
  - `EveryPieceOfTheSpecIsThere`: counts by `artId` in `Default()`:

    | artId | count |
    |---|---|
    | `mod_footing_corner` | 4 |
    | `mod_footing` | 8 |
    | `mod_footing_side` | 6 |
    | `mod_floor` | 12 |
    | `mod_log_wall_corner` | 2 |
    | `mod_log_wall_corner_mirror` | 2 |
    | `mod_door_wall` | 1 |
    | `mod_window_wall` | 3 |
    | `mod_log_wall` | 4 |
    | `mod_window_wall_side` | 2 |
    | `mod_log_wall_side` | 4 |
    | `mod_gable_window_wall` | 1 |
    | `mod_gable_wall` | 1 |
    | `mod_roof_frame` | 1 |
    | `mod_roof` | 8 |
    | `mod_gable_trim` | 2 |
    | `mod_front_steps` | 1 |
    | `mod_cabin_door` | 1 |

    All required; 63 pieces; ids are unique.
  - `TheDoorAndStepsSitOnTheFrontWall`: `mod_door_wall` at ring (2.4, 0, 0); `mod_front_steps` at (2.4, 0, 0); `mod_cabin_door` at (1.895, 0, 0.37).
  - `AWallCannotBeStockedBeforeTheFloorIsDone` (Review Focus 2):
    - With fresh states, `Accepts(..., wallPiece, ..., "logs", 5) == 0`.
    - `NotYet(...) == "Build the Foundation first"`.
    - With every step-1 and step-2 piece set `built = true`, `Accepts == min(5, need)`.
  - `StockingStopsAtWhatThePieceNeeds`: a piece needing 1 log, offered 3, accepts 1. Once it has 1, accepts 0.
  - `HammeringLocksThePiecesMaterials` (Review Focus 3): `CanTakeBack` is true at progress 0 and false at 0.01 or when built. `Accepts` is 0 once progress > 0.
  - `TheCabinIsCompleteWhenEveryRequiredPieceIsBuilt`: false with one required piece unbuilt. True when all are built. An extra optional unbuilt piece added to the list doesn't change true.
  - `TakingDownAHalfBuiltSiteRefundsFairly`: one built piece costing 2 logs + 1 clay, plus one unbuilt piece with 1 stone stocked, gives a refund of `{logs:1, stone:1}`. Clay 1/2 rounds to 0.
  - `TheWholeCabinCostsAboutWhatTheSpecSays`: `TotalCost(Default(), false)` equals exactly the starting values below.
- [ ] **Step 2: Run** `run_tests` EditMode, group `ModularCabinRulesTests`. Expected: compile failure or FAIL.
- [ ] **Step 3: Implement.**

  Ring positions and rotations for every piece. These are where the art preview had them; copy them exactly.

  | Pieces | Ring position (x, y, z) | Rotation Z |
  |---|---|---|
  | Footing corners | (0,0,0) / (6.3,0,0) / (6.3,4.8,0) / (0,4.8,0) | 0 / 90 / 180 / 270 |
  | Footing, front | x = 0.9 + 1.5k, y = 0, k 0–3 | 0 |
  | Footing, back | x = 0.9 + 1.5k, y = 4.8 | 180 |
  | Footing, left side | x = 0, y = 0.9 + 1.5k, k 0–2 | 90 |
  | Footing, right side | x = 6.3, y = 0.9 + 1.5k | −90 |
  | Floor | (0.9 + 1.5i, 0.9 + 1.5j), i 0–3, j 0–2 | 0 |
  | Wall corners | corner (0,0) 0; mirror (6.3,0) 0; corner (6.3,4.8) 180; mirror (0,4.8) 180 | as listed |
  | Front wall | window x 0.9, door x 2.4, log x 3.9, window x 5.4; y = 0 | 0 |
  | Back wall | log x 0.9, window x 2.4, log x 3.9, log x 5.4; y = 4.8 | 180 |
  | Left side wall | x = 0, y = 0.9 / 2.4 / 3.9: side, window_side, side | 90 |
  | Right side wall | x = 6.3, same y and pieces | −90 |
  | Gables | gable_window (0,2.4); gable (6.3,2.4) | 90 / −90 |
  | Roof frame | (3.15, 2.4) | 0 |
  | Roof panels, front | (0.45 + 1.8i, 0), i 0–3 | 0 |
  | Roof panels, back | (0.45 + 1.8i, 4.8) | 180 |
  | Gable trims | (0,2.4) / (6.3,2.4) | −90 / 90 |
  | Front steps | (2.4, 0) | 0 |
  | Door | (1.895, 0, 0.37) | 0 |

  Starting costs, all tunable in the Inspector. Item ids are the existing `WoodManager` ids: `logs`, `branches`, `stone`, `clay`.

  | Piece | Cost |
  |---|---|
  | each footing piece | 1 stone |
  | each floor tile | 1 branches |
  | each wall section (log, side, window, door) | 1 logs |
  | each wall corner | 1 logs + 1 clay |
  | each gable | 2 logs + 1 clay |
  | roof frame | 3 logs |
  | each roof panel | 1 logs + 1 branches |
  | each gable trim | 1 branches |
  | front steps | 2 logs |
  | door | 1 logs |

  Totals: **36 logs, 22 branches, 18 stone, 6 clay**.

  Steps are 0-based in data (`step` 0 = Foundation ... 6 = Door) and shown as `step + 1` on screen:
  - Footings: 0
  - Floor tiles: 1
  - Wall sections and wall corners: 2
  - Gables: 3
  - Roof frame, roof panels and gable trims: 4
  - Front steps: 5
  - Door: 6

  Blow weights: roof frame 3, gables 2, everything else 1. `fallbackSize` is each piece's size from the art builder's STATS lines; a 1.5 × 0.3 × 2.7 box is fine for any wall.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: List the changed files** for Mike.

### Task 2: Cabin layouts: footprint, eaves and roof for both cabins (pure)

**Files:**
- Create: `Assets/Scripts/World/Blueprints/CabinLayout.cs`
- Modify: `Assets/Scripts/World/RainCatchment.cs` (`LitresPerHour`, `IsAtEave` take a `CabinLayout`; the old signatures stay and pass `CabinLayout.Classic`)
- Test: `Assets/Tests/EditMode/ModularCabinRulesTests.cs`

**Interfaces:**
- Produces: `public readonly struct CabinLayout`, in cabin space (Unity: X along the ridge for Modular, Z along the ridge for Classic; Y up).
  - Fields: `bool RidgeAlongX; float EaveOffset; float RoofHalfLength; float SlopePlanArea; Vector2 FootprintHalf; Vector3 DoorLocal; bool HasHearth`.
    - `EaveOffset` is the roof edge's distance from the centre, measured across the ridge.
    - `FootprintHalf` is the half-size used for placement overlap.
  - `static CabinLayout Classic`: built from today's `Shelter` constants. `EaveOffset = Shelter.RoofEaveX`, `RoofHalfLength = Shelter.RoofPanelDepth/2`, `SlopePlanArea = Shelter.RoofSlopePlanArea`, `HasHearth = true`, ridge along Z.
  - `static CabinLayout Modular`: `RidgeAlongX = true`, `EaveOffset = 2.4f + 0.5f`, `RoofHalfLength = 3.6f`, `SlopePlanArea = 2.9f * 7.2f`, `FootprintHalf = (3.6f, 2.9f)`, `HasHearth = false`.
  - `static CabinLayout For(PileKind kind)`: Modular for `ModularCabin` and `CabinBlueprintSite`, Classic otherwise.
  - `static Vector3 RingToLocal(Vector3 ring)` = `new Vector3(ring.x - 3.15f, ring.z, ring.y - 2.4f)`. Cabin space is centred on the cabin, and the front wall is at local −Z.
  - `static float RingRotToYaw(float ringRotZ)` = `-ringRotZ`.
  - `RainCatchment.IsAtEave(CabinLayout layout, Vector3 cabinPosition, float yaw, Vector3 spot, float minOutside, float maxOutside, out int side)`: uses the axis across the ridge for "outside" and the ridge axis for the ends. For Classic it keeps today's rule that the door end has no eave. For Modular both long sides have eaves.

- [ ] **Step 1: Failing tests:**
  - `TheOldCabinIsUnchanged` (Review Focus 1):
    - `Classic.SlopePlanArea == Shelter.RoofSlopePlanArea`.
    - A spot that `IsAtEave` accepted before still returns the same side through both overloads. Use a spot 0.3 m outside `Shelter.RoofEaveX`.
  - `TheModularRoofCatchesTwentyOneSquareMetresASide`: `Modular.SlopePlanArea` is 20.88 ±0.01.
  - `ARainBarrelFitsUnderTheNewEaves`: with yaw 0, a spot at local (0, 0, −(2.9 + 0.3)) is at the eave on side −1, and at (0, 0, +3.2) on side +1. A spot at (3.9, 0, −3.2), past the roof's end, is not.
  - `RingCoordinatesMapIntoCabinSpace`: `RingToLocal((3.15, 2.4, 0)) == (0,0,0)`, and `RingToLocal((2.4,0,0)) == (-0.75, 0, -2.4)`.
  - `TheNewCabinNeedsMoreRoom` (Review Focus 4): `Modular.FootprintHalf` is (3.6, 2.9), and it is bigger on both axes than `Classic.FootprintHalf`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the whole EditMode suite. Expected: PASS. Rain tests elsewhere are unchanged.
- [ ] **Step 5: List the changed files.**

### Task 3: New kinds, saved piece state, "is it a finished cabin"

**Files:**
- Modify: `Assets/Scripts/Managers/WoodManager.cs`:
  - The `PileKind` enum, line 47.
  - `WoodPileState`: append `public List<BlueprintPieceState> blueprintPieces = new List<BlueprintPieceState>();`.
  - `PileName`: `CabinBlueprintSite` is "Small Cabin (being built)" and `ModularCabin` is "Small Cabin".
  - `CostOf`: both new kinds return empty; costs live in the blueprint.
  - Add `public static bool IsFinishedCabin(PileKind k) => k == PileKind.Cabin || k == PileKind.ModularCabin;`
- Modify: every file whose code treats `PileKind.Cabin` as "a finished cabin". Find them with a grep for `PileKind.Cabin\b` across `Assets/Scripts`. Change the ones that mean a finished cabin to `WoodManager.IsFinishedCabin(...)`. Places that mean the old cabin's own geometry or hearth stay as `PileKind.Cabin`. These include `HearthSpot`, `OldHearthSpot`, `CompleteCabin` and `Shelter.BuildCabin`. Expect hits in WoodManager (regrow blocker ~1151, overlap ~2835, eave search `EaveSpots` ~3184), Shelter, CabinHeat, SleepManager and the placement checks.
- Test: `Assets/Tests/EditMode/ModularCabinWiringTests.cs` (new; source-text asserts, plus a `JsonUtility` round trip)

**Interfaces:**
- Consumes: `BlueprintPieceState` (Task 1).
- Produces:
  - `PileKind.CabinBlueprintSite`, `PileKind.ModularCabin`.
  - `WoodPileState.blueprintPieces`.
  - `WoodManager.IsFinishedCabin(PileKind)`.

- [ ] **Step 1: Failing tests:**
  - The enum ends with `SplitRailFence, FenceSite, FenceSupply, CabinBlueprintSite, ModularCabin }`.
  - The WoodPileState source contains `public List<BlueprintPieceState> blueprintPieces`.
  - `SavedPiecesSurviveASaveAndLoad` (Review Focus 5):
    - Build a `WoodPileState` with kind `CabinBlueprintSite` and 3 piece states: one built; one with progress 0.4 and 1 logs stocked; one empty.
    - Round-trip it through `JsonUtility.ToJson` / `FromJson`.
    - Assert every field matches.
  - `AnOldSaveLoadsWithNoPieces` (Review Focus 1): `JsonUtility.FromJson<WoodPileState>` of a JSON with no `blueprintPieces` key gives an empty, non-null list.
  - `IsFinishedCabin(Cabin)` and `IsFinishedCabin(ModularCabin)` are true. `IsFinishedCabin(CabinBlueprintSite)` and `IsFinishedCabin(CabinSite)` are false.
  - The source of `Shelter.cs`, `CabinHeat.cs` and WoodManager's `EaveSpots` contains `IsFinishedCabin(`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the whole EditMode suite. Expected: PASS. Existing cabin tests (`CabinHeatH1Tests`, the rain tests) are unchanged.
- [ ] **Step 5: List the changed files.**

### Task 4: Bring the modular art into Unity

**Files:**
- Copy from `Art/Blender_Work/mod_log_wall/` into `Assets/Resources/Art/Modular/Source/`:
  - Every `mod_*_model.fbx`, `mod_cabin_door_model.fbx` included.
  - The texture PNGs.
- Create: `Assets/Scripts/Editor/ModularArtBuilder.cs`. Its menu item is `Homestead/Art/Build Modular Cabin Prefabs`.
- Create: `Assets/Scripts/Editor/BlueprintAssetWriter.cs`. Its menu item is `Homestead/Blueprints/Write Small Cabin Blueprint`. It writes `SmallCabinBlueprint.Default()` to `Assets/Resources/Blueprints/SmallCabin.asset`.
- Create: `Assets/Scripts/World/Blueprints/BlueprintArt.cs`
- Test: `Assets/Tests/EditMode/ModularCabinArtTests.cs` (new)

**Interfaces:**
- Produces:
  - `static GameObject BlueprintArt.Spawn(BlueprintPiece piece, Transform parent)`:
    - Instantiates `Resources/Art/Modular/<artId>.prefab` at `CabinLayout.RingToLocal(piece.ringPosition)` with yaw `RingRotToYaw(piece.ringRotZ)`.
    - If the prefab is missing, it uses a primitive box of `fallbackSize` instead, standing on its base.
    - Returns the root.
  - `static Material BlueprintArt.GhostMaterial`: one shared translucent HDRP Lit material, pale blue-white with alpha 0.25, no shadows.
  - `static void BlueprintArt.MakeGhost(GameObject root)`: swaps every renderer's materials to `GhostMaterial`.
  - Prefabs in `Assets/Resources/Art/Modular/<artId>.prefab`, one per artId in Task 1:
    - Each wraps its FBX with a child rotation fixed so the piece faces the way the Blender preview showed: outside toward the cabin's −Z for a front piece at yaw 0.
    - Each has HDRP Lit materials using basecolor/normal/mask.
    - Each has a `MeshCollider` (convex off). Footing and floor tiles get a `BoxCollider` instead.
    - `mod_window_wall` and `mod_window_wall_side` include `mod_window_sash` as a child. The side one's sash is 0.15 m higher.

- [ ] **Step 1: Failing tests:**
  - `EveryCabinPieceHasArt`: for every distinct artId in `SmallCabinBlueprint.Default()`, `Resources.Load<GameObject>("Art/Modular/" + artId)` is not null.
  - `TheArtIsTheRightSize`: the combined renderer bounds of an instantiated `mod_log_wall` are 1.5 ±0.05 along X and 2.75 ±0.1 tall. `mod_cabin_door` is 1.0 ±0.03 by 1.94 ±0.03.
  - `TheBlueprintAssetMatchesTheCode`: `Resources.Load<BuildingBlueprint>("Blueprints/SmallCabin")` has the same piece ids, in the same order, as `Default()`.
  - `ArtFolderGuard` still passes. New art lives under `Resources/Art`, as the guard expects.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
  - Run both menu items.
  - Check one prefab of each kind in the Scene view next to the Blender preview images, which are in this chat's history. Orientation is the one thing a wrong guess here breaks.
- [ ] **Step 4: Run** the EditMode suite. Expected: PASS.
- [ ] **Step 5: Add credits.** Add the art to `Asset_Credits.md` as Mike's own: the door is from his ComfyUI model, and the rest is Claude-built for Homestead.
- [ ] **Step 6: List the changed files.**

### Task 5: The blueprint site in the world: ghosts, prompts, R and E per piece

**Files:**
- Create: `Assets/Scripts/World/Blueprints/BlueprintSiteView.cs`
- Create: `Assets/Scripts/World/Blueprints/BlueprintPieceView.cs`
- Modify: `Assets/Scripts/Managers/WoodManager.cs`:
  - `SpawnPile`: a `CabinBlueprintSite` gets a `BlueprintSiteView` in place of a `WoodPile` or `PlacedStructure`.
  - Add the stocking methods listed below.
- Test: `Assets/Tests/EditMode/ModularCabinWiringTests.cs`

**Interfaces:**
- Consumes: `BlueprintRules`, `SmallCabinBlueprint.Load()`, `BlueprintArt` (Tasks 1, 4).
- Produces:
  - `BlueprintSiteView : MonoBehaviour`:
    - `void Bind(WoodPileState state)`
    - `void Refresh()`: rebuilds each piece as either real art (built) or a ghost (not built). The ghosts of the current step use `GhostMaterial` at alpha 0.35; later steps use 0.15.
    - `WoodPileState State { get; }`
  - `BlueprintPieceView : MonoBehaviour, IInteractable, ISecondaryInteractable, IPromptHeader`: one per piece, on the piece's root, holding `pieceId`.
    - `IPromptHeader` text: `"{piece.name} (Step {n} of 7: {stepName})"`, then one line of what it still needs, using `MaterialCheckRules.SiteProgress` for its first short material; if fully stocked, "hold click with the Hammer to build it"; if its step isn't open, `NotYet`.
    - The main prompt (E): `"Take materials back"` when `CanTakeBack` and something is stocked. Otherwise empty, and `CanInteract` stays true so the header shows.
    - The secondary prompt (R): `"Store what you carry"` when `Accepts` > 0 for any carried material. Otherwise empty.
  - `WoodManager`:
    - `int StockBlueprintPiece(WoodPileState site, string pieceId)`: moves from the pack through `BlueprintRules.Accepts`, returns how many moved, and saves.
    - `int TakeBackBlueprintPiece(WoodPileState site, string pieceId)`: only when `CanTakeBack`.
    - `BuildingBlueprint BlueprintOf(WoodPileState site)`: `SmallCabinBlueprint.Load()` for now.

- [ ] **Step 1: Failing tests** (source asserts):
  - `StockBlueprintPiece` calls `BlueprintRules.Accepts(` (Review Focus 2).
  - `TakeBackBlueprintPiece` calls `BlueprintRules.CanTakeBack(` (Review Focus 3).
  - `BlueprintPieceView` implements `IInteractable`, `ISecondaryInteractable` and `IPromptHeader`.
  - Its header never has more than 3 lines. Pure-test the header builder by extracting `static string BlueprintRules.PieceHeader(BuildingBlueprint, IList<BlueprintPieceState>, BlueprintPiece, int packCountOfFirstShortItem)` and asserting there are at most 2 newlines in its output for a short, a stocked and a not-yet piece.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the EditMode suite. Expected: PASS.
- [ ] **Step 5: List the changed files.**

### Task 6: Hammering a piece, and finishing the cabin

**Files:**
- Modify: `Assets/Scripts/Player/AxeTool.cs` (`UpdateHammering` ~324): before the staged-site checks, add a branch for `hit.collider.GetComponentInParent<BlueprintPieceView>()`.
- Modify: `Assets/Scripts/Managers/WoodManager.cs`
- Test: `Assets/Tests/EditMode/ModularCabinWiringTests.cs`, `ModularCabinRulesTests.cs`

**Interfaces:**
- Consumes: Tasks 1, 3, 5.
- Produces:
  - `bool WoodManager.BlueprintBlow(WoodPileState site, string pieceId, float efficiency)`:
    - It does nothing unless the piece's step is open and the piece is `FullyStocked`.
    - Progress uses `WellsAndOuthouses.AdvanceBuild(progress, efficiency, BlueprintRules.Blows(piece))`.
    - On the finishing blow it sets `built = true`, clears the piece's `stocked` list, refreshes the view and returns true.
  - `bool WoodManager.CompleteBlueprint(WoodPileState site)`:
    - Only when `BlueprintRules.Complete`.
    - Sets `kind = ModularCabin` and respawns the pile in place, the way `CompleteCabin` does.
    - Notes the same know-how event the old cabin did.
    - Does **not** build a hearth.
  - `AxeTool` messages:
    - Status while looking: `$"{piece.name} - hold click with the Hammer to build it"`.
    - Short of materials: `$"{piece.name} - still needs {needs}"`.
    - Step not open: `NotYet`.
    - Each piece finished: `$"{piece.name} built."`
    - Whole cabin finished: `"Small Cabin built - you can sleep in it. Add a fireplace or a heater to warm it."`

- [ ] **Step 1: Failing tests:**
  - The `UpdateHammering` source contains `BlueprintPieceView` and `wood.BlueprintBlow(`.
  - The `CompleteBlueprint` source sets `PileKind.ModularCabin` and does not contain `BuildFurnished`.
  - Pure test `APieceTakesThreeBlowsAndTheRoofFrameNine`: `Blows` of a weight-1 piece is 3, and of the roof frame is 9.
  - Pure test `HammeringAnUnstockedPieceDoesNothing`: simulate through a pure helper `BlueprintRules.TryBlow(bp, states, piece, state, efficiency, out bool finished)` that `BlueprintBlow` wraps. Assert that progress stays 0 when the piece isn't fully stocked, and also when its step isn't open.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the EditMode suite. Expected: PASS, with no console errors.
- [ ] **Step 5: List the changed files.**

### Task 7: The finished modular cabin, placing it, and taking it down

**Files:**
- Modify: `Assets/Scripts/World/Shelter.cs`:
  - `Bind`: a `ModularCabin` gets a `BlueprintSiteView` with every built piece, in place of `BuildCabin`.
  - It keeps Shelter's sleep and rest behaviour.
  - Its door is `SwingDoor` wrapping the built `mod_cabin_door` piece.
- Modify: `Assets/Scripts/World/SwingDoor.cs`: add `static SwingDoor Wrap(Transform leaf, float width, float height)`. It swings an existing leaf about its own origin, the hinge, using the same `TargetAngle` logic.
- Modify: `Assets/Scripts/Managers/WoodManager.cs`:
  - Overlap and footprint checks (`CanBuildAt` ~2578–2640, the "other is cabin" check ~2835) use `CabinLayout.For(kind).FootprintHalf`.
  - `EaveSpots` and `CollectRain` pass `CabinLayout.For(cabin.kind)` to `RainCatchment`.
  - Dismantle: a `ModularCabin` refunds half of `TotalCost(bp, false)`, rounded down per item. A `CabinBlueprintSite` refunds `BlueprintRules.Refund`. Either way, it takes the Hammer, needs two presses, and the refund drops as a pile at the site the way other dismantles do.
- Modify: `Assets/Scripts/Player/PlacementMode.cs`: the `CabinBlueprintSite` ghost is a faint outline of the footing and roof footprint (7.2 m × 5.8 m), turned with the mouse wheel like today's cabin site.
- Modify: `Assets/Scripts/UI/CraftingScreen.cs`:
  - The Small Cabin entry places `CabinBlueprintSite`, not `CabinSite`.
  - Its help says: "Lay out the cabin, then build it piece by piece: bring each piece its materials (R) and hammer it in. Whole cabin: 36 Logs, 22 Branches, 18 Stone, 6 Clay."
- Test: `Assets/Tests/EditMode/ModularCabinWiringTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 6.
- Produces:
  - `SwingDoor.Wrap(Transform leaf, float width, float height)`
  - `List<BlueprintCost> WoodManager.DismantleRefund(WoodPileState pile)` for both new kinds.

- [ ] **Step 1: Failing tests:**
  - The `CraftingScreen` source places `PileKind.CabinBlueprintSite` and no longer offers `PileKind.CabinSite`.
  - The `CanBuildAt` source contains `CabinLayout.For(` (Review Focus 4).
  - The `Shelter.Bind` source contains `PileKind.ModularCabin` and `SwingDoor.Wrap(`.
  - Pure test `AFinishedModularCabinGivesHalfBack`: half of `{logs:36, branches:22, stone:18, clay:6}` is `{18, 11, 9, 3}`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the EditMode suite. Expected: PASS, with no console errors.
- [ ] **Step 5: List the changed files.**

### Task 8: Play Mode check, journal and docs

**Files:**
- Modify: `05_Documentation/Game_Systems/Journal_KnowHow_Text.md` and `Assets/Scripts/Economy/KnowHowRules.cs`. The Small Cabin entry and tips should say the cabin is built piece by piece: the footing, floor, walls, gables, roof, front steps and door, each with its own materials, hammered in. Also say that a fireplace or heater warms it.
- Modify: `05_Documentation/Game_Systems/Building_Housing_System.md`, Small Cabin section: the new size and build. Point to the spec.
- Modify: `05_Documentation/Game_Systems/Art_Checklist.md`, using the layout Mike's assistant reads (`## ` headings, `- [ ]`/`- [x]`, the "Refreshed" date near the top, finished work under "Done" headings): note that the modular cabin pieces are in the game.
- Modify: `docs/superpowers/specs/2026-12-11-modular-buildings-design.md`: Status becomes "built, awaiting Mike's playtest".
- Test: `KnowHowTests` (the existing suite) stays green.

- [ ] **Step 1: Update the journal text and the three docs.**
- [ ] **Step 2: Run** the whole EditMode suite. Expected: PASS.
- [ ] **Step 3: Play Mode check.** Claude does this through MCP, taking screenshots with `manage_camera` at each numbered point:
  1. Place a Small Cabin. All 63 ghosts show, and the footing ghosts are brighter.
  2. Try R on a wall ghost. It says "Build the Foundation first", and nothing leaves the pack.
  3. Stock and hammer one footing corner. Then E on a stocked but unhammered footing piece gives its stone back. After one blow, E has no take-back line.
  4. Use the debug cash or materials tools to stock and build every piece. The cabin completes, the door swings, and sleeping works.
  5. A Rain Barrel snaps under the front eave and fills in rain.
  6. Save in the middle of a build (some pieces built, one half hammered) and load. Everything comes back.
  7. Load a save from before this change that has an old finished Cabin. It looks and works as before, with its hearth and rain barrel.
  8. Dismantle a half-built site and check the refund.
- [ ] **Step 4: Give Mike** the full list of changed code, test and art files for his "commit", and what to try in his playtest.
