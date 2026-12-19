# Furniture Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Beds (three tiers), seats (stool, chair) and tables (table, end table) that are set up anywhere, picked up whole, slept in, sat on and used as small stores.

**Architecture:** The step ladders' "carried item, set up from the Build tab, picked up whole with the Hammer" becomes one shared set-up system: a table of rows in `SetUpRules` (Economy, engine-free, keyed by item id), mapped to new appended `PileKind`s in `WoodManager`. Each use gets a small view (`BedView`, `SeatView`; tables use the existing `WoodPile` store path), and the player's ladder code grows into a "perch" (ladder or seat) state.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (Economy/Blueprints assemblies directly; engine code by source text), Blender 5 (bpy) for the bed art.

**Spec:** `docs/superpowers/specs/2026-12-18-furniture-design.md`

## Global Constraints

- Never commit. Mike commits himself when he says "commit".
- Don't change anything beyond this plan without reviewing with Mike first.
- Update `05_Documentation/Game_Systems/Art_Checklist.md` as art lands, keeping its layout (`## ` headings, `- [ ]`/`- [x]` items, the "Refreshed YYYY-MM-DD" line, finished work under headings starting "Done").
- Everything the player can make is also sold at the Trading Post; homemade pieces priced high; sold back at two-fifths (as `LadderRules.SellCents`).
- New `PileKind`s are appended at the end of the enum; no saved fields added.
- New prices, recipes and numbers are the spec's, verbatim: Rough Log Bed 4 Logs, 6 Branches, 2 Cordage, $90, 25 kg, +0.25 recovery, 0.25 insulation; Mattress Bed 1 Rough Log Bed + 1 Straw Mattress, $150, 30 kg, +0.5, 0.33; Store-bought Bed store only, $450, 40 kg, +0.75, 0.45; Straw Mattress 10 Tall Grass + 2 Cordage, $30, 5 kg; Table 4 slots, End Table 2 slots; seated stamina comes back twice as fast.

## Review Focus

- A bed or seat set up inside the finished cabin on the built floor: placement passes, sleeping counts the cabin as shelter as well as the bed.
- Picking up a table that holds items returns the items too, and a full pack drops the overflow beside it rather than losing it.
- A save made while seated or on a ladder loads standing; a seat or bed removed (picked up, load) while in use never strands the player.
- Two beds: wake goes to the nearest one; no bed: today's shelter behaviour, unchanged.
- The existing ladders keep working exactly as before after moving onto the shared system.

---

### Task 1: The rules

**Files:**
- Create: `Assets/Scripts/Economy/FurnitureRules.cs`, `Assets/Scripts/Economy/SetUpRules.cs`
- Test: `Assets/Tests/EditMode/FurnitureRulesTests.cs`, `Assets/Tests/EditMode/SetUpRulesTests.cs`

**Interfaces:**
- Produces:
  - `FurnitureRules`: ids `bed_rough`, `bed_mattress`, `bed_store`, `straw_mattress`, and the existing `WorkshopRules.StoolId/ChairId/TableId/EndTableId`; `IsBed(id)`, `IsSeat(id)`, `IsTable(id)`; `RestBonus(bedId)` (0.25/0.5/0.75), `Insulation(bedId)` (0.25/0.33/0.45); `TableSlots(id)` (4/2); `SeatedStaminaFactor = 2f`; `StoreCents(id)` (9000/15000/45000/3000), `SellCents(id) = StoreCents*2/5`; `WeightKg(id)`.
  - `SetUpRules`: `enum SetUpUse { Ladder, Bed, Seat, Table }`; `struct SetUpRow { string itemId; SetUpUse use; float footX, footZ, height; float seatHeight; }`; `SetUpRules.Rows` (the three ladders from `LadderRules`, the three beds, stool, chair, table, end table); `RowFor(itemId)`, `IsSetUpItem(itemId)`.
- [ ] Step 1: failing tests: `TheBedsRestBetterUpTheTiers` (bonuses and insulation strictly rise), `StorePricesAndSellBack` (the spec's cents, sell = 2/5), `EveryPieceHasARow` (all 10 item ids have one row, ladders' footprints equal `LadderRules`), `TablesHoldFourAndTwo`, `SeatsHaveASeatHeight` (stool 0.45, chair 0.45 within 0.1; beds' footprint about 1.0 x 2.1 m).
- [ ] Step 2: run, expect compile failure. Step 3: implement. Step 4: run, PASS.

### Task 2: The items, recipes and store

**Files:**
- Create: item assets `Assets/Resources/Items/Materials/{bed_rough,bed_mattress,bed_store,straw_mattress}.asset` (category Material, the spec's weights)
- Modify: `WorkshopRules.Recipes` (Rough Log Bed, 6 hours), `Inventory/Crafting.cs` (Straw Mattress; Mattress Bed from a Rough Log Bed and a Straw Mattress), `MarketCatalog` + the MarketData asset (rows added by hand, never the Seed menu, which resets prices), `Ledger` (beds and mattress under household goods, or building materials if no household category exists), `KnowHowRules.ItemTip` (one line each), and every store count guard test (as on 2026-12-12)
- Test: `Assets/Tests/EditMode/FurnitureItemsTests.cs`
- [ ] Failing tests: `TheBenchMakesTheRoughBed`, `TheCraftTabMakesTheMattressAndTheMattressBed`, `TheStoreStocksEveryPiece` (also the stool, chair, table, end table: add their rows if missing), `TheItemsExistAsMaterials`, `TheHelpSaysHowToUseThem`. Then implement; run the Market, Workshop, Crafting, Item, Ledger, KnowHow groups and the store count guards; update guards (+rows) with a note each.

### Task 3: The shared set-up system (ladders move onto it)

**Files:**
- Modify: `WoodManager.cs` (append `PileKind` RoughStool, Chair, Table, EndTable, BedRough, BedMattress, BedStore; `IsSetUpKind`, `SetUpItemOf(kind)`, `SetUpKindOf(itemId)`; `CanSetUpLadderAt` becomes `CanSetUpAt(kind, ...)` reading the row's footprint and height; `SitePoint` for every set-up kind; `PickUpLadder` becomes `PickUpSetUp(state, view)`, returning the item and, for a table, its contents; `CostOf`, `PileName`, `Buildable`, `SpawnPile` per use), `CraftingScreen.cs` (Set Up for every set-up kind), `ArtSwap.StructureId` (beds `structure_<id>`, stool/chair/table/end table their `item_<id>` art), `PlacementGhost.cs`
- Modify: `LadderWiringTests`, `ModularCabinWiringTests`, and every PileKind count guard (+7, with a note each)
- Test: `Assets/Tests/EditMode/SetUpWiringTests.cs`
- [ ] Failing source-text tests: `TheSevenKindsGoOnTheEnd`, `OnePlacementRuleForEverySetUpKind` (`CanSetUpAt` reads `SetUpRules.RowFor`), `PickingUpReturnsTheItemAndWhatItHolds`, `EveryPieceShowsSetUp`. Then implement; run the Ladder*, SetUp*, ModularCabin, Placement, Crafting, ArtSwap groups and the count guards.

### Task 4: The bed art

**Files:**
- Create: `Art/Blender_Work/furniture_beds/build_beds.py`; `Assets/Resources/Art/Source/structure_bed_{rough,mattress,store}_model.fbx`; prefabs `Assets/Resources/Art/structure_bed_{rough,mattress,store}.prefab` via `Assets/Scripts/Editor/FurnitureArtBuilder.cs` (the `LadderArtBuilder` pattern: box collider, floor-plank wood for the rough frame); icons through `ItemIconRenderer`; Build-tab icons
- Modify: `Art_Checklist.md`
- Test: `Assets/Tests/EditMode/FurnitureArtTests.cs`: `EachBedHasItsPrefab`, `TheBedsAreTheirSize` (footprint within the row's), `EveryPieceHasIcons` (item and Build tab).
- [ ] Look at Mike's `mod_interior_furniture1.glb` first (render it); use what fits, otherwise list it on the Art_Checklist. Model, render and check by eye, export without embedded textures, build prefabs and icons; tests PASS.

### Task 5: Beds

**Files:**
- Create: `Assets/Scripts/World/BedView.cs` (`IInteractable`: "Sleep in the bed"; with the Hammer, "Pick up the bed"; `Bind`, `State`, `BedId`)
- Modify: `SleepManager.cs` (`Sleep(WoodPileState shelter, WoodPileState bed)`; the shelter a bed stands in is the finished cabin whose inside holds it; bed insulation and rest bonus replace the Sleeping Bag's; `NearestWakeShelter` prefers the nearest bed and wakes beside it)
- Test: `Assets/Tests/EditMode/BedTests.cs`: `ABedSleepsYouWithItsRest`, `ABedInTheCabinCountsBoth`, `YouWakeByYourBed`, `BedPrompts`.

### Task 6: Seats

**Files:**
- Create: `Assets/Scripts/World/SeatView.cs` (`IInteractable`: "Sit down"; Hammer: "Pick up the {name}"; `Occupied`, `SitPoint`, `FacingYaw`, `FrontSpot`)
- Modify: `PlayerController.cs`: a perch (ladder or seat); `SitOn(SeatView)`, `StandUp()`; `Perched` replaces `OnLadder` where movement, jump, E-on-nothing, aim, save, sleep and wait check it; stamina regen times `FurnitureRules.SeatedStaminaFactor` while seated; eyes at the seat height
- Modify: `LadderClimbTests` (text that moved to `Perched`)
- Test: `Assets/Tests/EditMode/SeatTests.cs`: `SittingSeatsYouFacingItsFront`, `NoWalkingWhileSeated`, `StaminaComesBackTwiceAsFast`, `SpaceStandsYouUp`, `SavingSeatedSavesStanding`.

### Task 7: Tables

**Files:**
- Modify: `WoodPile.cs` (table kinds use the transfer screen; draw their art and each held item on top), `WoodManager.cs` (`Accepts`: anything but water; room counted in items up to `FurnitureRules.TableSlots`)
- Test: `Assets/Tests/EditMode/TableTests.cs`: `ATableIsASmallStore`, `ItHoldsFourOrTwo`, `WhatItHoldsShowsOnTop`, `PickingUpGivesBackItsContents`.

### Task 8: Play Mode check, docs and handoff

- [ ] Play Mode (scratch saves, `Application.runInBackground`, no debug ghosts left): set each piece up inside the finished cabin; sleep in each bed (rest numbers in the log); collapse and wake by the bed; sit and stand; put 4 items on a table, pick it up with a full pack; save seated and load; the ladders still work.
- [ ] Docs: `Building_Housing_System.md` section; the spec's status; KnowHow; Art_Checklist; the Project copy of the spec.
- [ ] Full EditMode suite; hand Mike the rulings, deferred minors and changed files.
