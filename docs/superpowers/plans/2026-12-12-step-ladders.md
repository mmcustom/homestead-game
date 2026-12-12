# Step Ladders Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Wooden step ladders (6, 8, 10 ft) the player crafts or buys, sets up, climbs with E, and works from, reaching the cabin's gables, roof and trim.

**Architecture:** The numbers live in a pure `LadderRules` (Homestead.Economy, edit-mode testable). A set-up ladder is a placed pile (three new `PileKind`s) drawn and used through a new `LadderView`. Climbing is a state on `PlayerController`: on the standing step, movement off, look and hands on, aim ignoring the ladder, Space gets you down.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (source-text asserts for engine types, as the other wiring tests do), Blender 5.3 Python for the art.

**Spec:** `docs/superpowers/specs/2026-12-12-step-ladders-design.md`

## Global Constraints

- **Never commit.** Mike commits himself when he says "commit". Each task ends by listing its changed files.
- New `PileKind` values are **appended at the end** of the enum, after `ModularCabin`: `StepLadder6, StepLadder8, StepLadder10`.
- **No new saved fields** (a ladder's size is its kind; position and yaw are already saved).
- Wooden only. No fiberglass (Mike: hold off).
- No falling, no injury, never stuck.
- Item ids: `step_ladder_6ft`, `step_ladder_8ft`, `step_ladder_10ft`; names "Step Ladder (6 ft)", "Step Ladder (8 ft)", "Step Ladder (10 ft)".
- Art_Checklist edits keep its layout: `## ` headings, `- [ ]` / `- [x]`, the "Refreshed YYYY-MM-DD" line near the top, finished work under "Done…" headings.
- E is a hold key in this project (`InteractionPromptHud` shows "[Hold E]"); prompts never say "press E".

## Review Focus

1. A ladder set up **inside the cabin, on the built floor** (a mesh collider, not terrain) is allowed, and climbing it works. Task 4 test `ALadderCanStandOnABuiltFloor`.
2. A ladder **right against the cabin wall or inside the site's clearance** is allowed (exempt from spacing). Task 4 test `LaddersSkipTheSpacingRules`.
3. **Aiming from the ladder** passes through the ladder's own rails to the piece behind. Task 5 test `TheAimSkipsTheLadderYouStandOn`.
4. **Saving while up a ladder** saves the player standing beside it, and loading never leaves them in the air. Task 5 test `SavingOnALadderSavesTheGroundSpot`.
5. **Any teleport** (load, sleep, debug teleport) while on a ladder takes the player off it with movement back. Task 5 test `ATeleportTakesYouOffTheLadder`.

---

### Task 1: LadderRules (the numbers)

**Files:**
- Create: `Assets/Scripts/Economy/LadderRules.cs` (assembly Homestead.Economy, no engine references)
- Test: `Assets/Tests/EditMode/LadderRulesTests.cs`

**Interfaces:**
- Produces:
  - `public static class LadderRules`
  - `public const string Ladder6Id = "step_ladder_6ft", Ladder8Id = "step_ladder_8ft", Ladder10Id = "step_ladder_10ft";`
  - `public static readonly int[] SizesFt = { 6, 8, 10 };`
  - `public static string IdFor(int feet)`, `public static int FeetOf(string itemId)` (0 if not a ladder)
  - `public static string NameFor(int feet)` → "Step Ladder (8 ft)"
  - `public static float HeightMetres(int feet)` → feet × 0.3048
  - `public static float StandHeight(int feet)` → HeightMetres − 0.6096 (2 ft below the top)
  - `public const float FrontZAtFoot = -0.45f, FrontZAtTop = -0.05f;` and `public static float TreadZ(int feet, float y)` → linear from FrontZAtFoot at y 0 to FrontZAtTop at HeightMetres (the front rails' slope; the art uses the same numbers)
  - `public static float WeightKg(int feet)` → 6 / 8 / 11
  - `public static int Lumber(int feet)` → 3 / 4 / 5; `public static int Nails(int feet)` → 1 / 1 / 2; `public static int BenchHours(int feet)` → 3 / 4 / 5
  - `public static long StoreCents(int feet)` → 6000 / 8000 / 11000; `public static long SellCents(int feet)` → 2400 / 3200 / 4400
  - `public const float MaxFootFall = 0.3f;` `public static bool FeetLevelEnough(float highest, float lowest)` → highest − lowest ≤ MaxFootFall
  - `public const float FootprintX = 0.7f, FootprintZ = 0.9f;`

- [ ] **Step 1: Write the failing tests** in `LadderRulesTests`:
  - `ThreeSizes`: `SizesFt` is {6, 8, 10}; `IdFor(8) == "step_ladder_8ft"`; `FeetOf("step_ladder_10ft") == 10`; `FeetOf("lumber") == 0`; `NameFor(6) == "Step Ladder (6 ft)"`.
  - `YouStandTwoFeetBelowTheTop`: `StandHeight(6)` ≈ 1.219, `StandHeight(8)` ≈ 1.829, `StandHeight(10)` ≈ 2.438 (within 0.001).
  - `TheFrontRailsSlope`: `TreadZ(8, 0) == -0.45`, `TreadZ(8, HeightMetres(8)) == -0.05`, midway ≈ -0.25.
  - `CostsAndPrices`: weights 6/8/11; lumber 3/4/5; nails 1/1/2; store 6000/8000/11000; sell 2400/3200/4400; every store price above its materials (lumber 800 + nails 4000 each).
  - `FeetMustBeFairlyLevel`: `FeetLevelEnough(10.3f, 10.0f)` true; `FeetLevelEnough(10.31f, 10.0f)` false.
- [ ] **Step 2: Run** `LadderRulesTests`. Expected: compile failure, `LadderRules` missing.
- [ ] **Step 3: Implement `LadderRules`** with the values above.
- [ ] **Step 4: Run** `LadderRulesTests`. Expected: 5/5 PASS.
- [ ] **Step 5: List changed files.**

### Task 2: The items, the bench recipe and the store

**Files:**
- Create: `Assets/Resources/Items/Tools/step_ladder_6ft.asset`, `_8ft`, `_10ft` (ItemDefinition, modelled on `Resources/Items/Materials/tripod.asset`; weights from `LadderRules.WeightKg`; icon set in Task 3)
- Modify: `Assets/Scripts/Economy/WorkshopRules.cs` (the `Recipe` struct gains `public int lumber, nails;`, three ladder recipes; the bench checks and spends them like logs/branches/cordage)
- Modify: `Assets/Scripts/Economy/MarketCatalog.cs` (three stocked rows), `Assets/Scripts/Economy/Ledger.cs` (BuyBuildingMaterials), `Assets/Scripts/Economy/KnowHowRules.cs` (item help line)
- Test: `Assets/Tests/EditMode/LadderItemsTests.cs`

**Interfaces:**
- Consumes: Task 1's `LadderRules`.
- Produces: `WorkshopRules.Recipe.lumber`, `.nails`; three recipes `itemId = LadderRules.IdFor(f)`, `name = LadderRules.NameFor(f)`, `hours = BenchHours(f)`, `baseCents = SellCents(f)`, `weightKg = WeightKg(f)`.

- [ ] **Step 1: Write the failing tests:**
  - `TheBenchMakesAllThree`: for f in 6, 8, 10, `WorkshopRules.Recipes` has a recipe with `itemId == LadderRules.IdFor(f)`, `lumber == LadderRules.Lumber(f)`, `nails == LadderRules.Nails(f)`, `logs == 0`.
  - `TheStoreStocksAllThree`: `MarketCatalog` has a Stocked row for each id at `StoreCents(f)`, bought back at `SellCents(f)`.
  - `TheItemsExist`: `ItemDatabase.Get(id)` is not null for each, with weight `WeightKg(f)` and name `NameFor(f)`.
  - `TheHelpSaysHowToUseIt`: `KnowHowRules.ItemHelp(id)` (the method the tripod's line lives in) contains "Set it up from Build".
  - `OldRecipesUnchanged`: the Rough Stool recipe still has `lumber == 0 && nails == 0`.
- [ ] **Step 2: Run** `LadderItemsTests`. Expected: FAIL (compile: no `lumber` field).
- [ ] **Step 3: Implement.** Help line exactly: "A wooden step ladder. Set it up from Build, then E to climb it; Space climbs down. With the Hammer, E picks it up." The bench screen shows Lumber and Nails lines only when a recipe needs them.
- [ ] **Step 4: Run** `LadderItemsTests`, `WorkshopTests`, `KnowHowTests`, `Market*`. Expected: PASS apart from the three WorkshopTests count guards already failing before this plan.
- [ ] **Step 5: List changed files.**

### Task 3: The ladder art

**Files:**
- Create: `Art/Blender_Work/step_ladder/build_step_ladder.py` (one A-frame wooden step ladder per size: two front rails, flat treads every 0.3 m, two rear legs, a top cap, spreader bars; weathered wood textures like the cabin's; origin at the footprint centre on the ground; front treads toward -Y in Blender so -Z in Unity after the import turn; front rails follow `FrontZAtFoot`/`FrontZAtTop`; the tread at `StandHeight` is a full-width tread)
- Create: `Assets/Resources/Art/Source/structure_step_ladder_{6,8,10}ft_model.fbx` + textures; prefabs `Assets/Resources/Art/structure_step_ladder_{6,8,10}ft.prefab` with box colliders (made by a menu item in `Assets/Scripts/Editor/LadderArtBuilder.cs`, the `ModularArtBuilder` pattern); item icons through `ItemIconRenderer`
- Modify: `05_Documentation/Game_Systems/Art_Checklist.md` (a "Step ladders" line, ticked when in)
- Test: `Assets/Tests/EditMode/LadderArtTests.cs`

- [ ] **Step 1: Write the failing tests:**
  - `EachSizeHasItsPrefab`: `Resources.Load<GameObject>("Art/structure_step_ladder_8ft")` not null for 6, 8, 10, each with a collider.
  - `TheLaddersAreTheirHeight`: renderer bounds height within 0.05 m of `HeightMetres(f)`; footprint within `FootprintX` × `FootprintZ`.
  - `TheItemsHaveIcons`: each ladder ItemDefinition has an icon.
- [ ] **Step 2: Run** `LadderArtTests`. Expected: FAIL (no prefabs).
- [ ] **Step 3: Model in Blender** (render a preview and check it by eye), export FBX without packed textures, build the prefabs and icons, update Art_Checklist.
- [ ] **Step 4: Run** `LadderArtTests`. Expected: 3/3 PASS.
- [ ] **Step 5: List changed files.**

### Task 4: Setting a ladder up and picking it up

**Files:**
- Modify: `Assets/Scripts/Managers/WoodManager.cs` (enum; `IsLadderKind`; `CostOf` = 1 of its item; `PileName`; `Buildable`; placement rules; `SpawnPile` adds `LadderView`; `PickUpLadder`)
- Create: `Assets/Scripts/World/LadderView.cs`
- Modify: `Assets/Scripts/UI/CraftingScreen.cs` (Build tab, Other: a "Set Up" entry per size, the Tripod's pattern), `Assets/Scripts/World/PlacementGhost.cs` (ladder kinds aim as their prefab), `Assets/Scripts/World/BlueprintPieceView.cs` (`public bool IsGhost => ghostRenderers != null;`)
- Test: `Assets/Tests/EditMode/LadderWiringTests.cs`

**Interfaces:**
- Consumes: Task 1 `LadderRules`; Task 3 prefabs.
- Produces:
  - `PileKind.StepLadder6, StepLadder8, StepLadder10` (appended)
  - `public static bool WoodManager.IsLadderKind(PileKind k)`, `public static int WoodManager.LadderFeet(PileKind k)`
  - `public string WoodManager.PickUpLadder(WoodPileState ladder, Transform view)`: the item back whole (pack, else the ground via `StructureRefund`), pile removed
  - `public class LadderView : MonoBehaviour, IInteractable`, `Bind(WoodPileState)`, `public WoodPileState State`, `public int Feet`, `public Vector3 StandPoint` (world: local `(0, StandHeight, TreadZ(feet, StandHeight))`), `public float FacingYaw` (the pile's yaw + 180, facing the ladder's rear), `public Vector3 FrontSpot` (world: local `(0, 0, FrontZAtFoot - 0.6)`), `public bool Occupied`

- [ ] **Step 1: Write the failing tests** (source-text, as `ModularCabinWiringTests` does):
  - `TheThreeKindsGoOnTheEnd`: enum contains `CabinBlueprintSite, ModularCabin, StepLadder6, StepLadder8, StepLadder10 }`.
  - `LaddersSkipTheSpacingRules`: `CanBuildPileAt` has a ladder branch returning before the spacing checks (`if (IsLadderKind(kind))` appears before `float spacing =`).
  - `ALadderCanStandOnABuiltFloor`: the ladder branch does not require `spot.onTerrain`, refuses a hit on a `BlueprintPieceView` whose `IsGhost` is true, and uses `LadderRules.FeetLevelEnough`.
  - `PickingUpGivesItBackWhole`: `PickUpLadder` returns `LadderRules.IdFor(` 1 through `StructureRefund`.
  - `LadderViewPrompts`: `LadderView` has "Climb the ladder" and, with the Hammer, "Pick up the ladder"; no "Press E".
- [ ] **Step 2: Run** `LadderWiringTests`. Expected: FAIL.
- [ ] **Step 3: Implement.** Placement rule order for ladder kinds: an upward surface (normal.y ≥ 0.85); not a ghost piece; the four foot corners (±`FootprintX`/2, ±`FootprintZ`/2) read by raycast down onto any non-trigger collider and `FeetLevelEnough`; the box above the surface (0.1 m to `HeightMetres`) clear of other colliders apart from terrain and the surface; then return true. `LadderView.CanInteract` is false while `Occupied`. E without the Hammer calls `player.ClimbOnto(this)` (Task 5); with the Hammer it calls `PickUpLadder`.
- [ ] **Step 4: Run** `LadderWiringTests`, `ModularCabin`, `Placement`, `Crafting`, `Workshop`. Expected: PASS apart from the three known WorkshopTests guards.
- [ ] **Step 5: List changed files.**

### Task 5: Climbing

**Files:**
- Modify: `Assets/Scripts/Player/PlayerController.cs`
- Test: `Assets/Tests/EditMode/LadderClimbTests.cs`

**Interfaces:**
- Consumes: Task 4 `LadderView`.
- Produces: `public bool PlayerController.OnLadder`, `public LadderView CurrentLadder`, `public void ClimbOnto(LadderView ladder)`, `public void ClimbDown()`.

- [ ] **Step 1: Write the failing tests** (source-text):
  - `ClimbingStandsYouOnTheStep`: `ClimbOnto` records the ground spot, calls `Teleport(ladder.StandPoint, ladder.FacingYaw)` and sets `ladder.Occupied`.
  - `NoWalkingOnALadder`: `Update` skips `Move(dt)` while `OnLadder`, and `jumpAction` pressed while `OnLadder` calls `ClimbDown()`.
  - `ATeleportTakesYouOffTheLadder`: `Teleport(Vector3 position, float newYaw, float newPitch)` clears the ladder (`Occupied = false`, `CurrentLadder = null`) before moving, and `ClimbOnto` sets it after its own teleport.
  - `TheAimSkipsTheLadderYouStandOn`: both `UpdateFocus` and `AimRaycast` skip hits whose collider `IsChildOf(CurrentLadder.transform)`.
  - `SavingOnALadderSavesTheGroundSpot`: the player's save captures the ground spot while `OnLadder`.
  - `EOnNothingClimbsDown`: while `OnLadder` and nothing in focus, E calls `ClimbDown()` (aiming skips your own ladder, so "E on the ladder" from the spec becomes E on nothing).
  - `SleepingAndWaitingClimbDownFirst`: `SleepManager.Sleep` and the wait panel's start call `ClimbDown()` when the player is `OnLadder`.
- [ ] **Step 2: Run** `LadderClimbTests`. Expected: FAIL.
- [ ] **Step 3: Implement.** `ClimbDown` goes to the recorded ground spot if a capsule of the player's size fits there (`Physics.CheckCapsule`, ignoring the player and the ladder), else `FrontSpot`. On climbing: `ToolStatus.Flash("On the ladder. Space climbs down.", 4f)`.
- [ ] **Step 4: Run** `LadderClimbTests` and every Task 1–4 group. Expected: PASS apart from the three known WorkshopTests guards.
- [ ] **Step 5: List changed files.**

### Task 6: Play Mode check, docs and handoff

**Files:**
- Modify: `05_Documentation/Game_Systems/Building_Housing_System.md` (a short "Step ladders" section pointing at the spec), the spec's status ("built, awaiting Mike's playtest"), `Art_Checklist.md` (re-stage it first)

- [ ] **Step 1: Play Mode check** with saves redirected to a scratch copy and `Application.runInBackground = true`; remove any debug ghost made during the check before stopping Play Mode. Screenshots go to `Temp/Captures`. Points:
  1. Buy an 8 ft ladder; it is in the pack at 8 kg.
  2. Set it up beside the cabin's gable wall: the ghost is the ladder, green against the wall.
  3. Climb it: you stand 1.83 m up, facing the wall; you cannot walk.
  4. Aim at a gable trim piece through the ladder: its prompt shows; stock and hammer it.
  5. Space climbs down to where you climbed from.
  6. Set one up inside the cabin on the built floor and climb it.
  7. Save while on it, load: you stand beside it.
  8. With the Hammer, E picks it up whole.
- [ ] **Step 2: Update the docs** as listed.
- [ ] **Step 3: Give Mike** the changed files, the rulings, and what to try in his playtest.
