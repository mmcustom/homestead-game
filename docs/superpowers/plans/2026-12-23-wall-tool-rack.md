# Wall Tool Rack Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A second, better tool rack (Mike's model) that is carried, set up against a wall like furniture, holds tools, cordless tools,
Battery Packs and a fitted Battery Charger, shows each kind of tool in its own spot, and charges packs when powered.

**Architecture:** A new set-up kind (`PileKind.WallToolRack`, appended) that is also a store, following the Table: `SetUpRules` row,
`WoodManager` set-up tables, `WoodPile` drawing and room, the stores' transfer screen. Pure rules in `Economy/WallRackRules.cs`
(what it holds, spots, capacity, words); drawing in `World/WallRackView.cs` called from `WoodPile`; charging added to `CordlessTools.Hour`.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (run through Unity MCP), Blender 5.2 for the art.

**Spec:** `docs/superpowers/specs/2026-12-23-wall-tool-rack-design.md`

## Global Constraints

- Item id `wall_tool_rack`, name "Wall Tool Rack"; 30 kg; Trading Post $180 stocked, sold back at two-fifths.
- Craft tab recipe: 6 Lumber (`lumber`), 2 Iron Bars (`iron_bar`), 1 Box of Nails (`nails_box`).
- Footprint 2.4 m x 0.35 m, 1.9 m tall; slides back to a wall within 0.3 m.
- Holds every Tool, `battery_pack`, `battery_pack_empty`, `battery_charger`; up to 20 items.
- Charger: one empty pack an hour, powered wired building within 6 m (CordlessRules), up to 4 packs charging (ChargerBays).
- On-screen text at most 3 lines, nothing under size 26. KnowHow text file matches `KnowHowRules` word for word.
- Never commit `Resources/Art`, `Resources/Audio`, pack folders, `07_Marketing`, `Claude outputs`. Commit only when Mike asks.

## Review Focus

1. A rack picked up with a fitted charger and packs on it: everything comes back (charger included), nothing duplicated.
2. R at a full rack (20 items): nothing taken from the pack, a "full" message.
3. R with only the in-hand tool: it is not hung (the tool in hand stays).
4. More kinds than spots: the extra kinds are stored, not drawn, no error.
5. Old saves: `PileKind` values unchanged (WallToolRack appended last).

---

### Task 1: The rules

**Files:**
- Create: `Assets/Scripts/Economy/WallRackRules.cs`
- Test: `Assets/Tests/EditMode/WallToolRackTests.cs`

**Interfaces:**
- Produces: `WallRackRules.ItemId = "wall_tool_rack"`, `Name = "Wall Tool Rack"`, `Capacity = 20`, `WeightKg = 30f`, `StoreCents = 18000`,
  `SellCents => StoreCents*2/5`, `FootX = 2.4f, FootZ = 0.35f, Height = 1.9f, WallSnapMetres = 0.3f`,
  `Lumber = 6, IronBars = 2, Nails = 1`, `ChargerFlag = 1`;
  `enum Spot { Hook, Long, Holster, Shelf }`; `static Spot SpotFor(string itemId, bool isTool)` (cordless → Holster; packs and the charger →
  Shelf; `LongTools` set {shovel, iron_shovel, hoe, rake, fishing_rod, cane_pole, bolt_action_rifle?} → Long; other tools → Hook);
  `static bool Holds(string itemId, bool isTool)`; `static int Room(int total) => max(0, Capacity-total)`;
  `static int[] SpotCounts = {8, 4, 4, 4}` (Hook, Long, Holster, Shelf);
  `static List<(string id, Spot spot, int index)> Layout(IList<string> kindsInOrder, Func<string,bool> isTool)` — each kind once, first
  free spot of its own type, else any free Hook; kinds beyond the free spots are left out.
  Words: `Prompt(int total)` = `$"Wall Tool Rack  ({total}/{Capacity})"`, `HangPrompt(int n)`, `Full`, `ChargerFitted`, `ChargerTakenOff`.

- [ ] Step 1: tests — `HoldsToolsPacksAndTheCharger` (Holds(axe,true) true; Holds(logs,false) false; packs/charger true),
  `CordlessGoInHolstersLongToolsOnLongHooks`, `LayoutPutsEachKindOnceAndOverflowFallsToHooks` (9 hook tools + 1 shovel: shovel Long 0,
  first 8 hook tools Hook 0..7, the 9th dropped; 5 cordless: 4 holsters + 1 on... no free hook → dropped),
  `RoomStopsAtTwenty` (Room(20)==0, Room(19)==1), `NumbersMatchTheSpec`.
- [ ] Step 2: run, expect compile failure (WallRackRules missing).
- [ ] Step 3: implement.
- [ ] Step 4: run `WallToolRackTests`, expect PASS.

### Task 2: The item, recipe and shop

**Files:** item asset `Assets/Resources/Items/.../wall_tool_rack.asset` (made the way FurnitureArtBuilder/ItemDatabase makes furniture items:
category Material like the beds, weight 30), `Inventory/Crafting.cs` (Make with lumber 6, iron_bar 2, nails_box 1), `Economy/MarketCatalog.cs`
(stocked row, sellCents) + `Resources/Market/MarketData.asset` refresh as the beds were, `Economy/Ledger.cs` (BuyShelterBedding? no —
BuyTools), `Economy/KnowHowRules.cs` item tip (≤ 80 chars).

- [ ] Step 1: tests — `TheRackIsAnItemYouCanCraftAndBuy` (ItemDatabase.Get(ItemId) not null, weight 30; a Crafting recipe outputs it with
  the three ingredients; MarketCatalog has a stocked row at 18000 selling at 7200; the tip exists and is ≤ 80).
- [ ] Step 2: run, expect FAIL. Step 3: implement. Step 4: run, PASS.

### Task 3: Set up, placed, stored, picked up

**Files:** `Managers/WoodManager.cs` (append `PileKind.WallToolRack`; `IsSetUpKind` includes it; `SetUpKinds`; `SetUpItemOf`; `PileName`;
`Accepts` → `WallRackRules.Holds`; capacity/room; Build tab group; wall snap in `SitePoint`/`SetUpFeetPoint` for this kind only;
`PickUpSetUp` already returns contents), `Economy/SetUpRules.cs` (new `SetUpUse.Rack`, row), `World/WoodPile.cs` (UsesTransferScreen,
RoomFor via `WallRackRules.Room`, Build → WallRackView), `UI/CraftingScreen.cs` (Build tab entry + help line), `World/FurnitureView.cs`
(Rack use: no sit/sleep), `World/ArtSwap.cs` (SetUpArtId → `structure_wall_tool_rack`).

- [ ] Step 1: tests — `TheRackIsASetUpPieceThatIsAStore` (IsSetUpKind, TrySetUpKindOf(ItemId), row footprint 2.4/0.35/1.9, Accepts tools
  and packs not logs), `ItIsAppendedSoOldSavesKeepTheirKinds` (`(int)PileKind.WallToolRack == Enum.GetValues(...).Length-1`),
  `TheWallSnapIsPureMath` (`WallRackRules.SnapBack(float gap)` → slide = gap when 0 < gap ≤ 0.3, else 0).
- [ ] Step 2: FAIL. Step 3: implement (wall snap: from the placed point, raycast backwards (−Z of the rack's turn) at 0.3, 1.0 and 1.6 m
  height from the back edge; the nearest non-terrain, near-vertical hit within 0.3 m slides the rack back by that gap). Step 4: PASS.

### Task 4: R, the drawing and the charger

**Files:** `World/WallRackView.cs` (create: `static void Draw(Transform rack, WoodPileState s, List<GameObject> pieces)` — the model,
then each laid-out kind at its spot transform), `World/WoodPile.cs` (R hangs: every held kind in the pack except the equipped tool, up to
Room; a carried charger is fitted (flag, kept in contents); Hammer + R takes the charger off), `World/CordlessTools.cs` (`Hour`: a
WallToolRack with the flag and empty packs, powered → one charged), prompts.

- [ ] Step 1: tests — `RHangsWhatYouCarryButNotWhatIsInHand` (source: WoodPile rack R path skips `EquippedTool`),
  `TheRackChargesOnePackAnHourWithAChargerFitted` (source: CordlessTools.Hour handles PileKind.WallToolRack and ChargerFlag),
  `ASpotTransformExistsForEverySlot` (when the prefab exists: children `Spot_Hook_0..7`, `Spot_Long_0..3`, `Spot_Holster_0..3`, `Spot_Shelf_0..3`).
- [ ] Step 2: FAIL. Step 3: implement. Step 4: PASS.

### Task 5: The art

Blender (homestead-blender-art skill, a model of Mike's): clean, decimate to ~25k tris, 2.4 m wide x 1.9 m tall, back on Y = 0 facing −Y,
origin at the floor centre; empties `Spot_*` at the hooks, long hooks, holster slots and shelf; bake 2048 basecolor/normal/mask; export
`structure_wall_tool_rack_model.fbx`; Unity prefab `Resources/Art/structure_wall_tool_rack` with the spots; icon `item_wall_tool_rack`.
Then `ASpotTransformExistsForEverySlot` passes against the real prefab.

### Task 6: Know-how and the full suite

- Cordless entry gets: "A Battery Charger can also be fitted to a Wall Tool Rack (R): it charges the packs on the rack the same way."
  (KnowHowRules and Journal_KnowHow_Text.md, word for word.)
- Run the whole EditMode suite; known noise: AiModelInboxTests TearDown (OneDrive lock).
