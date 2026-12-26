# Cabin Add-ons (Shutters, Flower Boxes, Porch) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Three optional add-ons for the modular Small Cabin (shutters, flower boxes, a covered porch) laid out from the Build tab, stocked and hammered piece by piece like the Fireplace & Chimney.

**Architecture:** The blueprint already carries optional pieces grouped by `addOn`, with `replaces`, refunds and resets in `BlueprintRules`. What is fireplace-only today (the Build-tab kind, its spot, laying out, cancelling, the ghost, names, dismantling) is made general through one registry, `CabinAddOns`, keyed by add-on id and Build kind. The three add-ons are then data in `SmallCabinBlueprint` plus three small behaviours: shutters that swing (and warm the cabin when all are closed), flower boxes that follow the season, and a porch whose steps replace the front steps.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (asmdef `Homestead.Tests.EditMode`, which references runtime `Assembly-CSharp`; Editor types by reflection as in `RockArtReflect`), Blender (via the Blender MCP) for art, `ModularArtBuilder` for prefabs.

**Spec:** `docs/superpowers/specs/2026-12-26-cabin-addons-design.md`

## Global Constraints

- All three are **optional**, never needed to finish the cabin.
- **Old saves:** a cabin saved before this loads unchanged (looks and works the same) and can then have the add-ons built. New save fields default so old data means "nothing laid out, shutters open".
- **The fireplace keeps working exactly as now** (every existing Fireplace/Blueprint test stays green unchanged).
- **One swap point per visual:** `Resources/Art/Modular/<artId>.prefab` via `BlueprintArt`; the primitive fallback box (piece `fallbackSize`) stands in until the art exists.
- **Taking down** gives back what the fireplace gives back: `BlueprintRules.AddOnRefund` (stocked whole, half of built).
- **Readability:** prompts stay one short line; no smaller or more crowded text (Mike has trouble reading small text).
- **Art budget:** each source model decimated (the door was cut to 9,000 triangles; deck and roof sections may go to about 20k); frame rate near the cabin must not drop.
- Costs are starting values Mike tunes in the blueprint asset: Shutters 2 Lumber a pair; Flower Box 1 Logs + 2 Dirt; Porch Deck section 2 Logs + 2 Lumber; Porch Post 1 Logs; Porch Roof section 1 Logs + 2 Branches; Porch Railing 1 Lumber; Porch Steps 2 Logs + 1 Lumber. Item ids: `lumber`, `logs`, `dirt`, `branches`.
- Shutter warmth: **+1 °C** to the cabin's inside air while outside is below 15 °C, only when at least one shutter pair is built and every built pair is closed.
- Porch: **2.0 m deep**, the full front width between the corner blocks, deck top level with the cabin floor, three deck sections.
- Know-how text and Build-tab help are updated for every new thing (standing rule). `Art_Checklist.md` layout is fixed (`## ` sections, `- [ ]`/`- [x]`, the "Refreshed" line, "Done" headings).

## Review Focus

1. **Fireplace and window add-ons on the same right window:** a cabin with the fireplace must never show shutters or a flower box floating on the hearth wall, and a fireplace must not be laid out over built or stocked right-window shutters/flower box. Pinned in Task 1 (`HangsOnReplacedWallIsSkipped`) and Task 3 (`FireplaceRefusedOverRightWindowPieces`).
2. **Old blueprint asset:** Mike's saved `Resources/Blueprints/SmallCabin.asset` predates the new pieces; they must still appear (and his tuned values stay). Pinned in Task 1 (`LoadAddsMissingAddOnPieces`).
3. **Porch steps vs front steps on take-down and dismantle:** taking the porch down (built or half built) brings the front steps back; dismantling a cabin with all four add-ons refunds each once. Pinned in Task 2 (`DismantleTakesEveryAddOnDownOnce`) and Task 5 (`TakingThePorchDownBringsTheFrontStepsBack`).
4. **Shutter state across save/load and take-down:** a closed pair stays closed after load; taking the shutters down and laying them out again starts them open. Pinned in Task 3 (`ClosedSurvivesRoundTrip`, `RelaidShuttersStartOpen`).
5. **The E key on a built shutter with the Hammer in hand:** E must offer take-down (with confirm), not toggle; without the Hammer E toggles. Pinned in Task 3 (`HammerTakesDownOthersToggle`).

---

## File Structure

- Create `Assets/Scripts/Economy/CabinAddOns.cs` — the registry: one `CabinAddOn` per add-on (id, display name, Build kind, spot in ring coordinates, messages). Pure.
- Create `Assets/Scripts/Economy/ShutterRules.cs`, `FlowerBoxRules.cs`, `PorchRules.cs` — ids, costs, numbers and text per add-on. Pure.
- Modify `Assets/Scripts/Economy/Blueprints/BuildingBlueprint.cs` — `BlueprintPiece.hangsOn`, `BlueprintPieceState.closed`.
- Modify `Assets/Scripts/Economy/Blueprints/BlueprintRules.cs` — skip pieces hanging on a replaced wall.
- Modify `Assets/Scripts/Economy/Blueprints/SmallCabinBlueprint.cs` — the new pieces; `Load()` appends missing add-on pieces.
- Modify `Assets/Scripts/Managers/WoodManager.cs` — general laying out, cancelling, taking down, dismantling; the three Build kinds as house fittings with spots.
- Modify `Assets/Scripts/World/BlueprintPieceView.cs`, `BlueprintSiteView.cs`, `PlacementGhost.cs`, `UI/CraftingScreen.cs`, `Editor/ItemIconRenderer.cs` — fireplace-only checks become registry lookups.
- Create `Assets/Scripts/World/ShutterView.cs` (E toggles, swings leaves), `FlowerBoxView.cs` (season look).
- Modify `Assets/Scripts/World/CabinHeat.cs` — the shutter warmth in `AirC`.
- Modify `Assets/Scripts/Editor/ModularArtBuilder.cs` — the new art ids and texture sets.
- Art sources: `Art/Blender_Work/cabin_addons/` (local, git-ignored), exports to `Assets/Resources/Art/Modular/Source/`.
- Tests: `Assets/Tests/EditMode/CabinAddOnsTests.cs`, `CabinAddOnWiringTests.cs`, `ShutterTests.cs`, `FlowerBoxTests.cs`, `PorchTests.cs`.
- Docs: Know-how text (`Journal_KnowHow_Text.md` and `KnowHowRules`), `Art_Checklist.md`, `Asset_Credits.md` not needed (Mike's own art).

---

### Task 1: The add-on registry and the new blueprint pieces (pure)

**Files:**
- Create: `Assets/Scripts/Economy/CabinAddOns.cs`, `ShutterRules.cs`, `FlowerBoxRules.cs`, `PorchRules.cs`
- Modify: `BuildingBlueprint.cs`, `BlueprintRules.cs`, `SmallCabinBlueprint.cs`, `WoodManager.cs` (only the `PileKind` enum)
- Test: `Assets/Tests/EditMode/CabinAddOnsTests.cs`

**Interfaces:**
- Produces:
  - `PileKind.CabinShutters`, `PileKind.CabinFlowerBoxes`, `PileKind.CabinPorch` appended **at the end** of the enum (saves keep their numbers).
  - `public sealed class CabinAddOn { public string Id, Name; public PileKind Kind; public Vector3 SpotRing; public string LaidOut, Taken, NotFinished, Cancelled, TakenDown, Info; }`
  - `public static class CabinAddOns { public static IReadOnlyList<CabinAddOn> All; public static CabinAddOn ById(string id); public static CabinAddOn ByKind(PileKind k); public static bool IsAddOnKind(PileKind k); public static string NameOf(string addOnId); }` — the fireplace entry is built from `FireplaceRules` constants (Id "fireplace", Kind `CabinFireplace`, its existing messages; SpotRing equal to today's `WoodManager.FireplaceSpotLocal` converted with `CabinLayout.RingToLocal`'s inverse).
  - Add-on ids: `ShutterRules.AddOn = "shutters"`, `FlowerBoxRules.AddOn = "flowerboxes"`, `PorchRules.AddOn = "porch"`. Names: "Shutters", "Flower Boxes", "Porch".
  - Spots (ring coordinates, ring y negative = in front of the front wall): Shutters `(0.9, -0.6, 0)` (front-left window), Flower Boxes `(5.4, -0.6, 0)` (front-right window), Porch `(2.4, -2.4, 0)` (in front of the door, past the deck).
  - `BlueprintPiece.hangsOn` (string, the wall piece id a window add-on hangs on, null otherwise). `BlueprintPieceState.closed` (bool, default false = open).
  - `BlueprintRules.HangsOnReplaced(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece) => piece.hangsOn != null && IsReplaced(bp, states, piece.hangsOn)`; `ShownOnFinished`, `AddOnComplete`, `AddOnOpen` and `AddOnProgress` treat such a piece as absent.
  - `SmallCabinBlueprint.AddOnPieces()` returns fireplace + shutters + flower boxes + porch pieces; `Load()` appends any `AddOnPieces()` piece whose id the loaded asset lacks (in memory, asset untouched).
  - Piece ids: `shutters_front_0`, `shutters_front_3`, `shutters_back_1`, `shutters_left_1`, `shutters_right_1` (hangsOn = `wall_front_0`, `wall_front_3`, `wall_back_1`, `wall_left_1`, `wall_right_1`; same ring position and rotation as that wall; art `mod_window_shutters` on front/back walls, `mod_window_shutters_side` on side walls); `flowerbox_*` the same five (art `mod_window_flowerbox`, `mod_window_flowerbox_side`). All step 0 of their add-on.
  - Porch pieces, add-on steps 0..3: step 0 `porch_deck_0..2` (art `mod_porch_deck`, ring x 0.9+2.1·i ... centred on thirds of the front, ring y −1.0), step 1 `porch_post_0..3` (art `mod_porch_post`, ring y −1.9, at the two ends and either side of the steps' gap), step 2 `porch_roof_0..2` (art `mod_porch_roof`), step 3 `porch_rail_left`, `porch_rail_right`, `porch_rail_front_0`, `porch_rail_front_1` (art `mod_porch_rail`, `mod_porch_rail_end`) and `porch_steps` (art `mod_porch_steps`, ring (2.4, −2.0), `replaces = "front_steps"`). Exact x positions are the builder's within the 6.3 m front and a steps gap centred on the door (ring x 2.4).

- [ ] **Step 1: Write the failing tests** in `CabinAddOnsTests.cs`:
  - `RegistryHasFourAddOns`: `CabinAddOns.All.Count == 4`; `ById("fireplace").Kind == PileKind.CabinFireplace`; `ByKind(PileKind.CabinPorch).Id == "porch"`; `IsAddOnKind(PileKind.Tent) == false`.
  - `FireplaceEntryKeepsItsText`: `ById("fireplace").LaidOut == FireplaceRules.LaidOut` and `.Name == FireplaceRules.Name`.
  - `ShuttersAndFlowerBoxesHangOnTheFiveWindows`: in `SmallCabinBlueprint.Default()`, the shutters add-on has exactly 5 pieces whose `hangsOn` are `wall_front_0, wall_front_3, wall_back_1, wall_left_1, wall_right_1`, each with ring position and rotation equal to its wall's; same for flower boxes; every piece `optional`.
  - `PorchStepsReplaceTheFrontSteps`: the `porch_steps` piece has `replaces == "front_steps"` and `step == 3`; the porch has 3 deck, 4 post, 3 roof, 4 rail pieces.
  - `CostsAreTheStartingValues`: shutters `lumber 2`; flower box `logs 1, dirt 2`; deck `logs 2, lumber 2`; post `logs 1`; roof `logs 1, branches 2`; rail `lumber 1`; steps `logs 2, lumber 1`.
  - `HangsOnReplacedWallIsSkipped`: with `fireplace_hearth` built and `shutters` laid out, `ShownOnFinished` is false for `shutters_right_1`, and `AddOnComplete(bp, states, "shutters")` is true once the other four are built.
  - `LoadAddsMissingAddOnPieces`: a blueprint holding only the required pieces and the two fireplace pieces, passed through the new `SmallCabinBlueprint.WithAddOns(BuildingBlueprint)` (the helper `Load()` uses), gains every shutter, flower box and porch piece and keeps an altered required piece's cost.
  - `OldPieceStateIsOpen`: `JsonUtility.FromJson<BlueprintPieceState>("{\"id\":\"x\",\"built\":true}").closed == false`.
- [ ] **Step 2: Run** `CabinAddOnsTests`. Expected: FAIL (types and members missing, compile error).
- [ ] **Step 3: Implement** the Interfaces above. `WithAddOns(BuildingBlueprint bp)` adds missing pieces by id and returns `bp`; `Load()` returns `WithAddOns(asset)` or `Default()`.
- [ ] **Step 4: Run** `CabinAddOnsTests`, `BlueprintAddOnTests`, `FireplaceRulesTests`, `CabinFireplaceTests`. Expected: all PASS.
- [ ] **Step 5: Commit** "Cabin add-ons: registry, shutter/flower box/porch pieces, hangsOn".

### Task 2: General laying out, cancelling, taking down and dismantling

**Files:**
- Modify: `WoodManager.cs`, `BlueprintPieceView.cs`, `PlacementGhost.cs`, `UI/CraftingScreen.cs`, `Editor/ItemIconRenderer.cs`
- Test: `Assets/Tests/EditMode/CabinAddOnWiringTests.cs`

**Interfaces:**
- Consumes: Task 1's registry and pieces.
- Produces (WoodManager):
  - `public string StartAddOn(WoodPileState cabin, string addOn)` — `StartFireplace` becomes `StartAddOn(cabin, FireplaceRules.AddOn)` (keep `StartFireplace` as a one-line wrapper so existing tests and callers stay).
  - `public string CancelAddOn(WoodPileState cabin, string addOn)` (fireplace's `CancelFireplace` wraps it).
  - `public string TakeDownAddOn(WoodPileState cabin, string addOn, Transform view)` for a **built** non-fireplace add-on: `AddOnRefund` into a `StructureRefund`, `ResetAddOn` (which also clears `closed`), remove from `addOns`, `NotifyChanged`; returns `refund.Describe(name)`. The fireplace keeps `TakeDownFireplace` (its fire).
  - `public static Vector3 AddOnSpotOf(WoodPileState cabin, CabinAddOn a)`; `HeatSlotOf`, `IsHouseFitting`, `IsFittingHost` (host `ModularCabin` only), `SpotGroup` (8, 9, 10), `HeatSlots`' "taken" and `CanBuildHeatAt` handle every add-on kind through the registry; the fireplace's extra "chimney blocked" check stays fireplace-only.
  - The Build placement branch at "makes no pile" (`kind == PileKind.CabinFireplace`) becomes `CabinAddOns.IsAddOnKind(kind)`, finding the cabin by spot and calling `StartAddOn`.
  - Dismantling a modular cabin takes down or cancels **every** laid-out add-on first (fireplace through its existing path).
  - `PileName`, `CostOf` (empty, laying out is free), Build list (where `CabinFireplace` is listed near line 3021) and Build category include the three kinds.
- BlueprintPieceView: `AddOnName` from `CabinAddOns.NameOf`; cancel prompt and flash say "the <add-on name>" instead of "the fireplace"; a **built** add-on piece of a non-fireplace add-on, with the Hammer in hand, offers "Take down the <name>" with the same 5-second confirm and calls `TakeDownAddOn`. Without the Hammer a built piece has no prompt here (shutters get theirs from ShutterView, Task 3).
- BlueprintSiteView: built optional pieces also get a `BlueprintPieceView` (so they can be aimed for take-down).
- PlacementGhost and ItemIconRenderer: any add-on kind draws its own pieces in the cabin frame (generalise the fireplace branches with `CabinAddOns.ByKind(kind).Id`).
- CraftingScreen: action "Lay Out" for every add-on kind; `info` from the registry (`Info`: Shutters "On a finished cabin's windows. A pair per window, built from Lumber with the Hammer.", Flower Boxes "Under a finished cabin's windows. Built from Logs and Dirt with the Hammer.", Porch "Along a finished cabin's front. Built from Logs, Lumber and Branches with the Hammer; its steps take over from the front steps.").

- [ ] **Step 1: Write the failing tests** in `CabinAddOnWiringTests.cs` (follow `CabinFireplaceTests`' setup for a finished modular cabin in a test WoodManager):
  - `EachAddOnLaysOutOnce`: `StartAddOn(cabin,"shutters")` returns `CabinAddOns.ById("shutters").LaidOut`; a second call returns its `Taken`.
  - `CancelGivesBackStockedWhole`: stock 2 Lumber into `shutters_front_0`, `CancelAddOn` → inventory +2 Lumber, `addOns` no longer has "shutters".
  - `TakeDownBuiltPorchRefundsHalf`: build every porch piece (states built), `TakeDownAddOn(cabin,"porch",null)` → refund equals `AddOnRefund` computed before the call; `HasAddOn` false.
  - `DismantleTakesEveryAddOnDownOnce`: lay out all four, build the shutters, `DismantleBlueprintSite`/cabin dismantle → each add-on's refund counted once (compare inventory to the sum of the four `AddOnRefund`s plus the cabin's own refund).
  - `AddOnKindsAreFittingsOnModularCabinOnly`: `IsFittingHost(PileKind.CabinPorch, PileKind.ModularCabin)` true, `(PileKind.CabinPorch, PileKind.Cabin)` false.
  - `FireplaceStillLaysOut`: `StartFireplace(cabin) == FireplaceRules.LaidOut` (regression).
- [ ] **Step 2: Run** `CabinAddOnWiringTests`. Expected: FAIL (methods missing).
- [ ] **Step 3: Implement** the Interfaces above.
- [ ] **Step 4: Run** `CabinAddOnWiringTests` and every test class whose name contains `Fireplace`, `Blueprint`, `Cabin` or `Placement`. Expected: all PASS.
- [ ] **Step 5: Commit** "Cabin add-ons: lay out, cancel, take down and dismantle any add-on".

### Task 3: Shutters — art, swing, warmth, the fireplace window

**Files:**
- Create: `Assets/Scripts/World/ShutterView.cs`
- Modify: `ShutterRules.cs`, `BlueprintSiteView.cs`, `CabinHeat.cs`, `WoodManager.cs` (fireplace refusal, `SetShutterClosed`), `ModularArtBuilder.cs`
- Art: `Art/Modular Cabin/mod_window_shutters_00001.glb` → `mod_window_shutters`, `mod_window_shutters_side`
- Test: `Assets/Tests/EditMode/ShutterTests.cs`

**Interfaces:**
- Produces:
  - `ShutterRules`: `AddOn`, `Name`, `LumberPerPair = 2`, `ClosedLiftC = 1f`, `WarmBelowC = 15f`, `SwingSeconds = 0.5f`, `OpenAngle = 170f` (each leaf swings outward to lie against the logs), text `PromptClose = "Close the shutters"`, `PromptOpen = "Open the shutters"`, `RightWindowTaken = "Take down the shutters and flower box on that window first."`.
  - `public static bool AllClosed(BuildingBlueprint bp, IList<BlueprintPieceState> states)` — true when at least one shutter piece is built (and not skipped by `HangsOnReplaced`) and every such built piece is `closed`.
  - `public static float AirWithShutters(float outsideC, bool allClosed) => allClosed && outsideC < WarmBelowC ? outsideC + ClosedLiftC : outsideC`.
  - WoodManager: `public void SetShutterClosed(WoodPileState cabin, string pieceId, bool closed)` (sets state, `NotifyChanged`). The fireplace's `CanBuildHeatAt` refusal adds: any piece with `hangsOn == FireplaceRules.ReplacedWall` that is built or has stock → `ShutterRules.RightWindowTaken`.
  - `CabinHeat.AirC`: inside a modular cabin, the base air is `ShutterRules.AirWithShutters(outsideC, AllClosed(...))` before the heater's `Max`.
  - `ShutterView : MonoBehaviour, IInteractable` added by BlueprintSiteView to **built** shutter pieces: `InteractionPrompt` is `PromptOpen/PromptClose` when the Hammer is **not** equipped, empty when it is (BlueprintPieceView then offers take-down); `Interact` calls `SetShutterClosed`; `Update` eases child `LeafLeft`/`LeafRight` local Y rotation between 0 (closed) and ∓`OpenAngle` over `SwingSeconds`; on bind it snaps to the saved state.
- Art: in Blender, from Mike's shutter model: straighten, split into two leaves, pivot each at its hinge edge, decimate to about 9,000 triangles total, scale each leaf to half the window opening of `mod_window_wall` (measure the opening in `Art/Blender_Work/mod_log_wall`), bake to one texture set `mod_shutter_wood`; export FBX + PNGs to `Resources/Art/Modular/Source/`. `mod_window_shutters_side` is the same model positioned half a log (0.15 m) higher, as the side window wall is. Leaves named `LeafLeft`, `LeafRight` in the prefab. Add both ids and the texture set to `ModularArtBuilder`; run **Homestead > Art > Build Modular Cabin Prefabs**.

- [ ] **Step 1: Write the failing tests** in `ShutterTests.cs`:
  - `AllClosedNeedsABuiltPairAndEveryBuiltPairClosed`: none built → false; two built, one closed → false; both closed → true; a third laid out but unbuilt doesn't matter.
  - `ClosedShuttersLiftColdAirOneDegree`: `AirWithShutters(5f,true) == 6f`; `(5f,false) == 5f`; `(20f,true) == 20f`.
  - `ClosedSurvivesRoundTrip`: a state with `closed = true` through `JsonUtility.ToJson/FromJson` keeps `closed`.
  - `RelaidShuttersStartOpen`: `ResetAddOn(bp, states, "shutters")` leaves every shutter state `closed == false`.
  - `FireplaceRefusedOverRightWindowPieces`: with `shutters_right_1` stocked with 1 Lumber, `CanBuildHeatAt(PileKind.CabinFireplace, spot)` is false with reason `ShutterRules.RightWindowTaken`; with nothing on it, true.
  - `HammerTakesDownOthersToggle`: `ShutterView.PromptFor(bool hammer, bool closed)` returns "" with the Hammer and `PromptOpen` when closed without it (make the prompt choice a static pure function so it tests without a scene).
  - `ShutterArtHasTwoLeaves` (Editor-reflection test, as `CabinFireplaceArtTests`): `Resources.Load<GameObject>("Art/Modular/mod_window_shutters")` has children `LeafLeft` and `LeafRight` and under 12,000 triangles in total.
- [ ] **Step 2: Run** `ShutterTests`. Expected: FAIL.
- [ ] **Step 3: Implement** the Interfaces and the art.
- [ ] **Step 4: Run** `ShutterTests`, `CabinAddOnWiringTests`, `CabinFireplaceTests`, and any `CabinHeat`/`Hearth` test classes. Expected: all PASS.
- [ ] **Step 5: Play check (Claude):** on a finished cabin, lay out and build two pairs; E closes and opens them, they swing; take one pair down with the Hammer (confirm); screenshot front and inside with them closed.
- [ ] **Step 6: Commit** "Cabin add-ons: shutters that swing and warm the cabin".

### Task 4: Flower boxes — art and the season

**Files:**
- Create: `Assets/Scripts/World/FlowerBoxView.cs`
- Modify: `FlowerBoxRules.cs`, `BlueprintSiteView.cs`, `ModularArtBuilder.cs`
- Art: `Art/Modular Cabin/mod_window_flowerbox_00001.glb` → `mod_window_flowerbox`, `mod_window_flowerbox_side`; flowers from Mike's `Violets.glb` (ComfyUI Assets folder, listed in Art_Checklist section 4)
- Test: `Assets/Tests/EditMode/FlowerBoxTests.cs`

**Interfaces:**
- Produces:
  - `public enum FlowerBoxLook { Flowers, Faded, Soil }`; `FlowerBoxRules.LookFor(Season s)` → Spring/Summer `Flowers`, Fall `Faded`, Winter `Soil`.
  - Prefab children `Flowers`, `Faded`, `Soil` (Soil always on under the other two; `Faded` is the flowers with a browned material).
  - `FlowerBoxView : MonoBehaviour` added by BlueprintSiteView to built flower box pieces: on bind and when `TimeManager.Instance.CurrentSeason` changes (checked once a game hour is enough), shows the child for `LookFor`.
- Art: box straightened, decimated to about 6,000 triangles, scaled to the window opening's width plus 0.1 m, hung so its top sits just under the sill; a soil top surface; a few violet clumps decimated to about 3,000 triangles in all; `_side` half a log higher. Texture set `mod_flowerbox_wood`, `mod_flowerbox_soil`, `mod_violet`.

- [ ] **Step 1: Write the failing tests** in `FlowerBoxTests.cs`:
  - `LookFollowsTheSeason`: Spring→Flowers, Summer→Flowers, Fall→Faded, Winter→Soil.
  - `FlowerBoxArtHasThreeLooks` (reflection art test): prefab has `Flowers`, `Faded`, `Soil` children; under 10,000 triangles.
- [ ] **Step 2: Run** `FlowerBoxTests`. Expected: FAIL.
- [ ] **Step 3: Implement** the Interfaces and the art.
- [ ] **Step 4: Run** `FlowerBoxTests`, `CabinAddOnsTests`. Expected: PASS.
- [ ] **Step 5: Play check (Claude):** build a flower box; with the debug time keys, see it in summer and winter; screenshot.
- [ ] **Step 6: Commit** "Cabin add-ons: flower boxes that follow the season".

### Task 5: The porch — art, colliders, cover, furniture

**Files:**
- Modify: `PorchRules.cs`, `ModularArtBuilder.cs`, `PlacementMode`/furniture placement only if Step 5 shows furniture can't stand on the deck
- Art: `mod_porch_00001.glb` (deck), `mod_wooden_post_00001.glb`, `Modular Porch Roof.glb` (roof, posts removed), `mod_wooden_handrail_00001.glb` (rails), `mod_stairs_00001.glb` + `mod_stair_handrail_00001.glb` (steps) → `mod_porch_deck`, `mod_porch_post`, `mod_porch_roof`, `mod_porch_rail`, `mod_porch_rail_end`, `mod_porch_steps`
- Test: `Assets/Tests/EditMode/PorchTests.cs`

**Interfaces:**
- Produces:
  - `PorchRules`: `AddOn`, `Name`, `Depth = 2.0f`, `DeckSections = 3`, costs as in Global Constraints, `RoofLowAboveDeck = 2.3f` (the roof's front edge over the posts).
  - Prefab colliders (ModularArtBuilder): deck a box collider per section (top at the cabin floor's top); posts and rails mesh colliders; **steps a single sloped box (ramp) collider** under the treads plus the handrails' mesh colliders; roof a box collider along its slope (so `OverheadCover.Roofed` sees it).
- Art: each piece straightened, decimated (deck sections and roof sections up to about 20k triangles each, posts and rails about 3k, steps about 12k), scaled to: deck 2.1 m × 2.0 m each, posts to `RoofLowAboveDeck`, roof sections 2.1 m wide sloping from just under the cabin roof's front eave down to the posts, rails 0.9 m tall, steps from the deck top to the ground with the cabin's riser height (about 0.19 m). Shared texture sets `mod_porch_wood`, `mod_roof_shake` (reuse the cabin's).

- [ ] **Step 1: Write the failing tests** in `PorchTests.cs`:
  - `TakingThePorchDownBringsTheFrontStepsBack`: with `porch_steps` built, `IsReplaced(bp, states, "front_steps")` is true; after `ResetAddOn(bp, states, "porch")` it is false.
  - `HalfBuiltPorchKeepsTheFrontSteps`: deck built, steps not built → `IsReplaced(..., "front_steps")` false.
  - `PorchArtHasColliders` (reflection art test): `mod_porch_deck`, `mod_porch_steps`, `mod_porch_roof` prefabs each have at least one non-trigger collider; `mod_porch_steps` has a `BoxCollider` whose up axis is tilted between 20° and 45°.
- [ ] **Step 2: Run** `PorchTests`. Expected: FAIL.
- [ ] **Step 3: Implement** PorchRules and the art.
- [ ] **Step 4: Run** `PorchTests`, `CabinAddOnWiringTests`. Expected: PASS.
- [ ] **Step 5: Play check (Claude):** build the porch; walk up the steps, across the deck and through the door without catching; stand under the roof in rain (debug rain) and check `OverheadCover.Roofed` at the player's head is true; set up a Chair on the deck; take the porch down and see the front steps return; frame rate near the cabin with all add-ons built compared to without (Stats window), within a few fps.
- [ ] **Step 6: Commit** "Cabin add-ons: the covered porch".

### Task 6: Teaching, checklist and the full run

**Files:**
- Modify: `KnowHowRules.cs` and `05_Documentation/Game_Systems/Journal_KnowHow_Text.md` (the cabin entry: shutters, flower boxes, porch), `05_Documentation/Game_Systems/Art_Checklist.md` (section 1b: mark `mod_window_shutters`, `mod_window_flowerbox` and the porch line `[x]`, add a `## Done 2026-12-26` or later dated section with what went in; update the "Refreshed" line), `00_Project_Management/Development_Roadmap.md` (move the add-ons from Next to Built in the 2026-12-26 update).
- Test: existing Know-how tests.

- [ ] **Step 1: Write the failing test** in the existing Know-how test class: the cabin's Know-how text contains "shutters", "flower box" and "porch".
- [ ] **Step 2: Run** it. Expected: FAIL.
- [ ] **Step 3: Update** the Know-how text and docs.
- [ ] **Step 4: Run the full EditMode suite.** Expected: everything passes except the 18 `AiModelInboxTests` OneDrive-lock failures already known on this PC.
- [ ] **Step 5: Commit** "Cabin add-ons: know-how, art checklist and roadmap".
