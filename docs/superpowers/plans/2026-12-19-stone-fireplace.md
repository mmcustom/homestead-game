# Stone Fireplace & Chimney Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A finished modular Small Cabin can have a stone fireplace and chimney added outside its right gable end, built piece by piece with Stone and Clay, giving it an open-hearth fire.

**Architecture:** The fireplace is two optional "add-on" pieces of the cabin's own blueprint. `BlueprintRules` learns add-ons (shown once laid out, opened in order, one piece replacing another, refunds). A Build-tab entry lays the add-on out on the cabin; the cabin's existing `BlueprintSiteView`/`BlueprintPieceView`/Hammer code builds it; finishing it creates a furnished fire with a new `HearthRules.Host.Fireplace`.

**Tech Stack:** Unity 6 HDRP (6000.3.24f1), C#, EditMode tests (NUnit), Blender (bpy) for art.

**Spec:** `docs/superpowers/specs/2026-12-19-stone-fireplace-design.md`

## Global Constraints

- Never commit or push: Mike commits when he says "commit". Commit steps below are replaced by "leave uncommitted".
- EditMode tests can't reference Assembly-CSharp: pure rules (`Assets/Scripts/Economy/...`) are tested directly; engine code is checked by source text (`SourceText`, `Body(source, signature)`).
- New `PileKind` values are appended at the end of the enum, never inserted.
- Prompts and tips: KnowHow tips at most 80 characters; on-screen headers at most 3 short lines.
- The blueprint asset `Resources/Blueprints/SmallCabin.asset` gets the new pieces appended; nothing else in it changes.
- Art_Checklist.md is updated as art is done (`- [x]`, the "Refreshed YYYY-MM-DD" line, a "Done 2026-12-19" entry).
- Names and messages, verbatim from the spec: "Fireplace & Chimney", "Hearth & Firebox", "Chimney", "Lay Out", "Fireplace built - feed it with R and light it with E.", "Take down the fireplace (put the fire out first)", "Take down the fireplace (gives back half its stone)", "Can't dismantle the Small Cabin - let the fireplace burn out first."

## Review Focus

1. **A cabin saved before this change** (no `addOns` list, no states for the new pieces): it loads, shows its window wall, and can lay out a fireplace. Test in Task 3 (`addOns` null reads as none) and the existing `EnsureBlueprintStates`.
2. **Something standing where the chimney goes** (a wood pile, a ladder, another building within the chimney's footprint): laying out is refused with a reason, not built through it. Test in Task 3.
3. **Sleeping beside a lit fireplace** counts as a warm night, as the old hearth does. Checked in Task 4 (the warm-night lookup reaches any lit fire near the bed, or is extended to the fireplace's fire).
4. **Taking the fireplace down with a pot on the crane, or the Fire Back fitted:** they come back whole. Test in Task 4 (`TakeDownFireplace` goes through `FireManager.RemoveFire`).
5. **Cancelling after the Hearth & Firebox is built but before the Chimney:** half its stone comes back and the window wall returns; no fire is left behind. Test in Task 1 (`AddOnRefund`, `ResetAddOn`) and Task 3.

---

### Task 1: Blueprint add-on rules

**Files:**
- Modify: `Assets/Scripts/Economy/Blueprints/BuildingBlueprint.cs`
- Modify: `Assets/Scripts/Economy/Blueprints/BlueprintRules.cs`
- Test: `Assets/Tests/EditMode/BlueprintAddOnTests.cs`

**Interfaces:**
- Produces: `BlueprintPiece.addOn` (string, null for required pieces), `BlueprintPiece.replaces` (string piece id or null); `BlueprintRules.AddOnOpen(bp, states, piece) : bool`, `BlueprintRules.ShownOnFinished(bp, states, piece, Func<string,bool> laidOut) : bool`, `BlueprintRules.IsReplaced(bp, states, pieceId) : bool`, `BlueprintRules.AddOnComplete(bp, states, addOn) : bool`, `BlueprintRules.AddOnRefund(bp, states, addOn) : List<BlueprintCost>`, `BlueprintRules.ResetAddOn(bp, states, addOn)`.

- [ ] **Step 1: Write the failing tests** on a small test blueprint (one required wall `w`, add-on "fp" pieces `h` (step 0, replaces `w`) and `c` (step 1)):
  - `AnAddOnPieceOpensOnlyOnceTheBuildingIsDone`: `StepOpen` false for `h` while `w` unbuilt; true once built.
  - `TheChimneyWaitsForTheHearth`: `AddOnOpen(c)` false until `h` built.
  - `AddOnPiecesShowOnceLaidOutOrBuilt`: `ShownOnFinished(h)` false with `laidOut("fp") == false`, true when laid out; a built `h` shows either way.
  - `ABuiltPieceHidesTheOneItReplaces`: `IsReplaced("w")` false, then true once `h` is built.
  - `AddOnCompleteNeedsEveryPiece`: false with only `h`, true with both.
  - `TheAddOnRefundIsStockedWholeAndHalfOfBuilt`: `h` built (8 stone, 3 clay), `c` stocked 5 stone → 4+5 = 9 stone, 1 clay.
  - `ResettingAnAddOnClearsItsPiecesOnly`: `w` stays built; `h`, `c` unbuilt, nothing stocked.
  - `TheHeaderOfAnAddOnPieceNamesTheAddOn`: header starts `"Hearth & Firebox (Fireplace & Chimney: 0 of 2 built)"` when the add-on's display name is passed; it does not say "Step".
- [ ] **Step 2: Run them; expect compile failure** (`addOn`, `AddOnOpen` not defined). Run: Unity MCP `run_tests` group `BlueprintAddOnTests`.
- [ ] **Step 3: Implement.** `StepOpen` for an optional piece = `Complete(bp, states) && AddOnOpen(...)`; `AddOnOpen` = every piece of the same `addOn` with a lower `step` is built. `PieceHeader` gains an optional `string addOnName = null` and, for an optional piece, writes `"{name} ({addOnName}: {built} of {total} built)"`; `NotYet` for an optional piece says `"Build the {previous piece's name} first"`. Required pieces behave exactly as before.
- [ ] **Step 4: Run** `BlueprintAddOnTests` and `BlueprintRulesTests` (all existing blueprint tests). Expected: all pass.

### Task 2: The fireplace's rules and blueprint pieces

**Files:**
- Create: `Assets/Scripts/Economy/FireplaceRules.cs`
- Modify: `Assets/Scripts/Economy/Blueprints/SmallCabinBlueprint.cs`
- Modify (data): `Assets/Resources/Blueprints/SmallCabin.asset` (append the two pieces with `execute_code` loading the asset, adding the pieces from `Default()` whose ids are missing, `EditorUtility.SetDirty`, `AssetDatabase.SaveAssets`)
- Test: `Assets/Tests/EditMode/FireplaceRulesTests.cs`

**Interfaces:**
- Produces: `FireplaceRules.Name = "Fireplace & Chimney"`, `AddOn = "fireplace"`, `HearthId = "fireplace_hearth"`, `ChimneyId = "fireplace_chimney"`, `ReplacedWall = "wall_right_1"`, `HearthStone = 8, HearthClay = 3, ChimneyStone = 8, ChimneyClay = 2`, `BlowWeight = 3f`, `ChimneyAboveRidge = 0.6f`, the spec's messages as constants (`Built`, `TakeDownLit`, `TakeDownOut`, `DismantleLit`, `NotFinished = "Lay it out on a finished cabin's right gable end."`, `Taken = "This cabin already has a fireplace."`, `Blocked = "Something is in the way of the chimney."`).

- [ ] **Step 1: Write the failing tests:** `TheCabinBlueprintHasTheTwoFireplacePieces` (both optional, `addOn == "fireplace"`, steps 0 and 1, at `wall_right_1`'s ring x/y), `TheirCostsAreTheSpecs` (8/3 and 8/2, blow weight 3), `TheHearthReplacesTheWindowWall`, `TheCabinStillFinishesWithoutThem` (`Complete` true with every required piece built and the fireplace pieces unbuilt), `TheSavedAssetHasThemToo` (`SmallCabinBlueprint.Load()` contains both ids).
- [ ] **Step 2: Run; expect failure** (`FireplaceRules` missing).
- [ ] **Step 3: Implement** `FireplaceRules` and the two `Add(...)` lines in `Default()` (art ids `mod_fireplace_hearth`, `mod_fireplace_chimney`; fallback sizes about 1.6 x 1.2 x 1.4 m and 1.0 x 4.4 x 0.8 m), then append them to the asset.
- [ ] **Step 4: Run** `FireplaceRulesTests` and `BlueprintAddOnTests`. Expected: pass.

### Task 3: Laying it out, the ghosts, cancelling

**Files:**
- Modify: `Assets/Scripts/Managers/WoodManager.cs` (`WoodPileState.addOns`, `PileKind.CabinFireplace` appended, fittings, `BuildPile`, new methods)
- Modify: `Assets/Scripts/World/BlueprintSiteView.cs`, `Assets/Scripts/World/BlueprintPieceView.cs`
- Modify: `Assets/Scripts/UI/CraftingScreen.cs`, `Assets/Scripts/Economy/KnowHowRules.cs`
- Modify: every count/enum-end check (`131`/`132` → `133`, `names.Last()` → `"CabinFireplace"`) in the Bloomery, Cart, CharcoalPit, Kiln, Pottery, Regrow, Smithy, SmithyTool, Workshop and SetUpWiring tests, and the GreenhouseG5/G6 pinned `IsHouseFitting`/`SpotGroup` lines
- Test: `Assets/Tests/EditMode/CabinFireplaceWiringTests.cs`

**Interfaces:**
- Consumes: Task 1's rules, Task 2's `FireplaceRules`.
- Produces: `WoodManager.FireplaceLaidOut(cabin) : bool` (null `addOns` = false), `FireplaceSpotOf(cabin) : Vector3` (outside the right gable, centred on `wall_right_1`), `StartFireplace(cabin) : string` (message), `CancelFireplace(cabin, view) : string`, `IsFireplaceBlocked(cabin) : bool`.

- [ ] **Step 1: Write the failing source-text tests:** `ItIsAHouseFittingOfTheModularCabin` (`IsHouseFitting` includes `PileKind.CabinFireplace`, `SpotGroup` gives 7, `IsFittingHost` → `ModularCabin`), `LayingItOutMakesNoPile` (`BuildPile`'s body calls `StartFireplace` and returns before a pile is added), `ItIsRefusedWithReasons` (`CanBuildHeatAt` uses `FireplaceRules.NotFinished`, `Taken`, `Blocked`, and needs no Hammer), `AnOldSaveHasNoFireplace` (`FireplaceLaidOut` handles `addOns == null`), `AFinishedCabinShowsItsAddOnGhosts` (`BlueprintSiteView.Refresh` uses `ShownOnFinished` and `IsReplaced`, and binds a `BlueprintPieceView` to add-on ghosts), `CancellingConfirmsAndRefunds` (`BlueprintPieceView` calls `CancelFireplace` on the second E; `CancelFireplace` uses `AddOnRefund` and `ResetAddOn`), `TheBuildTabOffersIt` (CraftingScreen: Home and Shelter, verb "Lay Out").
- [ ] **Step 2: Run; expect failures.**
- [ ] **Step 3: Implement.** The Build ghost snaps to `FireplaceSpotOf` (house-fitting spot rules). `IsFireplaceBlocked` looks for any other pile within the chimney's footprint. `StartFireplace` adds `"fireplace"` to `addOns`, calls `NotifyChanged`, and flashes "Fireplace laid out - stock its pieces and build them with the Hammer." A finished cabin's add-on ghosts take R/E/Hammer exactly as a site's pieces; other built pieces stay unaimable.
- [ ] **Step 4: Run** `CabinFireplaceWiringTests`, the nine count-check test files, `SetUpWiringTests`, `GreenhouseG5Tests`, `GreenhouseG6Tests`, `CabinStoveWiringTests`. Expected: pass.

### Task 4: The fire, taking it down, dismantling

**Files:**
- Modify: `Assets/Scripts/Economy/HearthRules.cs` (`Host.Fireplace` appended; Fire Back and Screen accept `Hearth` or `Fireplace`)
- Modify: `Assets/Scripts/Managers/WoodManager.cs`, `Assets/Scripts/Managers/FireManager.cs`, `Assets/Scripts/Player/AxeTool.cs`
- Create: `Assets/Scripts/World/FireplaceSmoke.cs` (a `KilnSmoke` at the chimney top, on while the fireplace's fire is lit)
- Test: `Assets/Tests/EditMode/FireplaceHostTests.cs` (pure), `Assets/Tests/EditMode/CabinFireplaceTests.cs` (source text)

**Interfaces:**
- Consumes: Task 3's `FireplaceLaidOut`, Task 1's `AddOnComplete`.
- Produces: `WoodManager.FireplaceFireSpot(cabin) : Vector3`, `FireplaceFire(cabin) : CampfireState`, `CabinOfFireplace(fire) : WoodPileState`, `CompleteFireplace(cabin) : bool`, `TakeDownFireplace(cabin, view) : string`.

- [ ] **Step 1: Write the failing tests.** Pure: `CanFit` on `Host.Fireplace` → FireBack Ok, Screen Ok, Crane Ok, Stove WrongFire, Ring WrongFire; the old `Host.Hearth` results unchanged. Source text: `AxeTool.HammerBlueprintPiece` calls `CompleteFireplace` after a finishing blow and flashes `FireplaceRules.Built`; `CompleteFireplace` calls `BuildFurnished(FireplaceFireSpot(cabin), ...)` with no pieces; `HostOf` returns `Host.Fireplace` via `CabinOfFireplace`; `IsStructureFire` includes it; `PieceSecondaryPrompt`/`PieceSecondary` use `TakeDownLit`/`TakeDownOut` and call `TakeDownFireplace`; `TakeDownFireplace` refuses while lit, calls `RemoveFire`, refunds `AddOnRefund`, calls `ResetAddOn` and removes `"fireplace"` from `addOns`; `DismantleCabin` takes the fireplace down first and uses `DismantleLit`; the warm-night check reaches the fireplace's fire (Review Focus 3).
- [ ] **Step 2: Run; expect failures.**
- [ ] **Step 3: Implement.** The fire sits in the firebox, about 0.15 m outside the right wall's inside face, centred on the opening, yaw facing into the room; found again by `FireNear(FireplaceFireSpot(cabin), 0.5f)`.
- [ ] **Step 4: Run** `FireplaceHostTests`, `CabinFireplaceTests`, `CabinHeatH1Tests`, `CabinStoveTests`, `CabinStoveWiringTests`. Expected: pass.

### Task 5: Art

**Files:**
- Create: `Art/Blender_Work/fireplace/` (scripts, `.blend`, README)
- Create: `Assets/Resources/Art/Modular/Source/mod_fireplace_hearth_model.fbx`, `mod_fireplace_chimney_model.fbx`; prefabs `Assets/Resources/Art/Modular/mod_fireplace_hearth.prefab`, `mod_fireplace_chimney.prefab`
- Modify: `Assets/Scripts/Editor/ModularArtBuilder.cs` (the two art ids), `Assets/Scripts/Editor/ItemIconRenderer.cs` (Build icon for `CabinFireplace`)
- Modify: `05_Documentation/Game_Systems/Art_Checklist.md`
- Test: `Assets/Tests/EditMode/CabinFireplaceArtTests.cs`

- [ ] **Step 1: Write the failing tests:** both prefabs load from `Resources/Art/Modular/`; the hearth's bounds reach the wall's inside face and leave an opening at floor level (no collider across the opening's centre at 0.4 m height); the chimney's top is at least `ridge + 0.5 m` above the cabin's origin; the chimney has no collider inside the cabin's walls.
- [ ] **Step 2: Run; expect failures** (prefabs missing).
- [ ] **Step 3: Make the art.** Mike's `mod_fireplace` extracted, levelled, slimmed and split at the shoulders; the stack lengthened to ridge + 0.6 m; the side log wall section with a 0.9 x 0.75 m opening at floor level, joined to the firebox mass. Build the prefabs with ModularArtBuilder; render the Build icon.
- [ ] **Step 4: Run** `CabinFireplaceArtTests`. Expected: pass. Then look in the editor: lay out and build one on a test cabin, screenshot from outside (chimney against the gable, clear of the roof's overhang) and inside (opening, fire in the firebox); remove the test objects; leave the scene unsaved.

### Task 6: Docs and the whole suite

**Files:**
- Modify: `05_Documentation/Game_Systems/Building_Housing_System.md` (a "STONE FIREPLACE BUILT 2026-12-19" section), the spec's status line (repo and the Project copy `claude/2026-12-19-stone-fireplace-design.md`), `05_Documentation/Game_Systems/Art_Checklist.md`, the KnowHow tip for the fireplace (at most 80 characters)

- [ ] **Step 1:** Run the full EditMode suite. Expected: every test passes; fix any stale count or pinned-text check and re-run its file.
- [ ] **Step 2:** Update the docs; report to Mike with the rulings and a playtest checklist. Leave everything uncommitted.
