# Buried Utilities Part 1 (Conduit and Panels) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** New power runs go through dug trenches as grey PVC conduit, from the Power Shed's main panel to one panel per building (inside or outside), live only once the trench is filled; the electrician crew does the same; old saves keep working.

**Architecture:** Pure numbers and words in a new `UtilityRules` (Homestead.Economy). Trenches (Earthworks) learn what run is laid in them and which ends they join. PowerManager's wire list points at the trench carrying each run (`trenchId`, 0 for old straight runs) and keeps a new panel list; a building is powered when its run is live. A small fitting mode (like `TrenchLayout`) fits panels from the Build tab; `TrenchVisuals` draws conduit, sweeps, risers and panels.

**Tech Stack:** Unity 6.3 HDRP, C#, NUnit EditMode tests through unityMCP; Blender (MCP) for the six models.

**Spec:** `docs/superpowers/specs/2026-12-27-buried-utilities-design.md` (approved by Mike for the electrical part).

## Global Constraints

- Every new wire run needs a trench dug end to end, conduit laid, and every stretch filled before the building is powered *(spec 2)*.
- One run per building; trench ends within **3 m** of the Power Shed's walls and the building's walls (or the well's disconnect) *(spec 2, 3)*.
- 150 m limit, now on the trench's length (`PowerRules.MaxRunMetres`).
- Parts: PVC Conduit 10 ft stick ~$8 (`pvc_conduit`); Conduit Sweep ~$6 (`conduit_sweep`), two a run; wire = existing `buried_cable` at $1.50/ft renamed **Building Wire**; Load Center ~$90 (`load_center`), Outdoor Load Center ~$120 (`load_center_outdoor`), Fused Disconnect ~$45 (`fused_disconnect`). Prices checked against real 2026 prices in Task 2.
- No breakers, amps, gauge or voltage drop; water (PEX) untouched this round; coop and rabbitry stay unwireable.
- Old saves: every existing wire run stays live (trenchId 0, nothing to dig), its painted strip goes; every wired building gets an outdoor panel; a wired Drilled Well gets its disconnect. Pipe runs and their strips are untouched.
- Save fields are only appended. Assembly rules as before: Economy types called directly in tests, game types by reflection.
- One swap point per new visual: `Resources/Art/util_conduit`, `util_sweep90`, `util_strut`, `util_panel_indoor`, `util_panel_outdoor`, `util_disconnect`.

## Review Focus

1. **An old save with wired buildings** loads with every one still powered, an outdoor panel drawn on each, no painted strips, and nothing to dig. Test in Task 3 (`OldRunsStayLiveAndGetPanels`).
  - `LiveOnlyWhenWiredAndEveryStretchFilled` (Review Focus 2): lay, fill all -> not live (no wire); pull -> live; another: lay, pull, fill 2 of 10 -> not live; save/restore -> still not live; fill the rest -> live.
3. **A building taken down** (or the shed): its run goes dead, its panel goes, the trench stays, nothing throws. Test in Task 3 (`ATakenDownBuildingLosesPanelAndPower`).
4. **Several trenches leaving one shed** side by side lay out, but two trenches still may not cross away from the shed. Test in Task 5 (`TrenchesMayShareTheShedEnd`).
5. **The crew's runs** are live at once, keep their trench data forever (a settled trench with a run is never removed), and don't block a later player trench leaving the same shed. Test in Task 7.

---

### Task 1: UtilityRules

**Files:**
- Create: `Assets/Scripts/Economy/UtilityRules.cs`
- Test: `Assets/Tests/EditMode/UtilityRulesTests.cs`

**Interfaces:**
- Produces:
  - ids `ConduitId = "pvc_conduit"`, `SweepId = "conduit_sweep"`, `PanelId = "load_center"`, `OutdoorPanelId = "load_center_outdoor"`, `DisconnectId = "fused_disconnect"`; `WireId => PowerRules.CableId`.
  - `EndReach = 3f`, `RiseMetres = 1.6f` (floor to the panel's height), `StickFeet = 10`.
  - `struct RunParts { int sticks, sweeps, wireFeet; }`; `RunParts PartsFor(float trenchMetres, float depth)`: wireFeet = `PowerRules.CableFeet(trenchMetres + 2 * (depth + RiseMetres))`, sticks = ceil(feet of trench + 2 * depth, in feet / 10), sweeps = 2.
  - `string Missing(RunParts need, int sticks, int sweeps, int wireFeet)` (null when enough; else e.g. `"needs 3 more PVC Conduit, 40 ft more Building Wire"`).
  - `enum Mount { Indoor, Outdoor, Disconnect }`; `bool IndoorRoom(bool cabinBarnOrShop)`; `Mount[] MountsFor(bool roomInside, bool isWell)` (well → only Disconnect; room → Indoor, Outdoor; else Outdoor).
  - `string MountItem(Mount m)`.
  - `(Vector3 pos, float yaw) Spot(Vector3 centre, Vector3 halfSize, float buildingYaw, Vector3 aim, Mount m)`: on the face of the building's box nearest the aim, at 1.5 m up, facing out (Outdoor) or in (Indoor, 0.15 m inside the face); Disconnect: 0.8 m from the box toward the aim, facing it.
  - `float WallDistance(Vector3 centre, Vector3 halfSize, float yaw, Vector3 point)` (0 inside; horizontal distance to the box otherwise).
  - Words: `TrenchNotDug = "dig the whole trench first"`, `NoEnds = "this trench doesn't join the Power Shed to a building"`, `NoPanel(name) => $"fit a panel at the {name} first"`, `AlreadyFed(name) => $"the {name} has its run already"`, `Laid = "conduit laid - fill the trench to power it"`, `Live(name) => $"the {name} is powered"`.

- [ ] **Step 1: Write the failing tests** in `UtilityRulesTests`:
  - `PartsForTwentyMetresOfCableTrench`: `PartsFor(20f, 0.6f)` → wireFeet = `PowerRules.CableFeet(20 + 2*(0.6+1.6))` = 81, sticks = 7 (20 m + 1.2 m = 69.6 ft → 7), sweeps 2.
  - `MissingListsWhatIsShort`: enough → null; short 3 sticks and 40 ft → contains "3 more PVC Conduit" and "40 ft more Building Wire".
  - `MountsByRoom`: well → {Disconnect}; room → {Indoor, Outdoor}; no room → {Outdoor}.
  - `SpotSitsOnTheNearestFaceAtChestHeight`: box centre (0,0,0) half (3,2,2), yaw 0, aim (0,1,5) Outdoor → pos z = 2 (±0.01), y = 1.5, yaw 0 (facing +z); Indoor → z = 1.85, yaw 180.
  - `WallDistanceIsFromTheWalls`: point (0,0,5) with half (3,2,2) → 3; inside → 0; rotated 90° box → matches.
- [ ] **Step 2: Run** `UtilityRulesTests`. Expected: FAIL (compile: UtilityRules missing).
- [ ] **Step 3: Implement** `UtilityRules` as above.
- [ ] **Step 4: Run** `UtilityRulesTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"UtilityRules: conduit run parts, panel mounts and spots"`.

### Task 2: The parts at the Trading Post

**Files:**
- Create: `Assets/Resources/Items/Materials/{pvc_conduit,conduit_sweep,load_center,load_center_outdoor,fused_disconnect}.asset` (copies of `buried_cable.asset` with id, displayName, weightKg), icons `Assets/Resources/Icons/<id>.png` (rendered with `ItemIconRenderer` from a primitive stand-in until the art lands; re-rendered in Task 8)
- Modify: `Assets/Resources/Market/MarketData.asset` (group 7 rows like `buried_cable`), `buried_cable.asset` displayName → "Building Wire", `PowerRules.CableNeeded` words, `KnowHowRules.ItemTip` for the new ids
- Test: `Assets/Tests/EditMode/UtilityPartsTests.cs`

**Interfaces:** Consumes Task 1 ids.
- [ ] **Step 1: Look up real 2026 prices** (1 in Sch 40 PVC 10 ft, 1 in long sweep 90, small 100 A main-lug load center indoor and NEMA 3R, 30 A fused disconnect) and use them if they differ from the spec's working numbers; ledger a ruling with the sources.
- [ ] **Step 2: Write the failing tests:** `TheFivePartsExistWithPricesAndWeights` (ItemDatabase by reflection finds each id with weight > 0; MarketData has a buy row per id with the chosen cents); `BuriedCableIsNowBuildingWire` (displayName "Building Wire", id unchanged); the existing `ArtSwapTests.EveryItemHasAnIconTheInventoryCanFind` covers the icons.
- [ ] **Step 3: Run.** Expected: FAIL.
- [ ] **Step 4: Make the assets, market rows, icons and words.**
- [ ] **Step 5: Run** `UtilityPartsTests`, `ArtSwapTests`, `MarketTests` (whatever covers MarketData). Expected: PASS.
- [ ] **Step 6: Commit** `"Trading Post: conduit, sweeps, panels and disconnect; Building Wire"`.

### Task 3: PowerManager: panels, trench-carried runs, old saves

**Files:**
- Modify: `Assets/Scripts/Economy/PowerRules.cs` (`WireRun.trenchId`, `PowerState.panels`, `PanelFit`), `Assets/Scripts/Managers/PowerManager.cs`, its callers of `StartWiring`
- Test: `Assets/Tests/EditMode/PowerPanelTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] class PanelFit { int buildingId; int mount; Vector3 position; float yaw; }` (appended `List<PanelFit> panels` on `PowerState`); `WireRun.trenchId` (appended; 0 = an old straight run, always live).
  - `PowerManager`: `PanelFit PanelOf(int buildingId)`, `bool FitPanel(WoodPileState building, UtilityRules.Mount m, Vector3 pos, float yaw)`, `void RemovePanel(int buildingId)`; `bool HasRun(WoodPileState t)` (any run to it); `bool IsWired(t)` now means **a live run** (trenchId 0, or its trench's every stretch filled via `Earthworks.Instance.RunLive(trenchId)`); `public static Func<int, bool> RunLiveOf` hook (defaults to Earthworks).
  - `static void Migrate(PowerState s, Func<int, (bool exists, bool isWell, Vector3 pos, float yaw, Vector3 half)> pileInfo)`: a panel (Outdoor, or Disconnect for a well) for every target of a trenchId-0 run with none, spotted with `UtilityRules.Spot` toward the shed; runs to piles that no longer exist dropped (as today).
  - Wire strips no longer drawn (`DrawTrenches` draws pipes only); `StartWiring` replaced: R at the Power Shed flashes `"Dig a trench from the shed to a building, lay conduit in it and fill it to wire it"`; `TryWire` removed with its E route (the pipe route stays).
- [ ] **Step 1: Write the failing tests:**
  - `OldRunsStayLiveAndGetPanels` (Review Focus 1): a PowerState with two trenchId-0 runs (a cabin and a Drilled Well) → after `Migrate`, 2 panels (Outdoor, Disconnect), and `IsWired` true for both with `RunLiveOf` never asked.
  - `ATrenchRunIsDeadUntilLive`: run with trenchId 5, `RunLiveOf = id => false` → not wired; `=> true` → wired.
  - `ATakenDownBuildingLosesPanelAndPower` (Review Focus 3): target missing → run and panel dropped, no exception.
  - `PanelsAndTrenchIdSaveAndLoad`: JsonUtility round trip of PowerState keeps panels and trenchId; an old JSON without them loads with an empty list and 0.
  - `WiringIsNoLongerAClick`: PowerManager source has no `TryWire(` and has the new R words.
- [ ] **Step 2: Run** `PowerPanelTests`. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `PowerPanelTests` and every existing power test group (`PowerTests`, `PoweredUpgradesTests`, `ElectricianTests`, `CordlessTests`, `CabinHeatTests`; whatever names exist). Update any that wired with the click, ledgering each. Expected: PASS.
- [ ] **Step 5: Commit** `"Power: panels, trench-carried runs, old runs kept live"`.

### Task 4: Fitting a panel from the Build tab

**Files:**
- Create: `Assets/Scripts/Player/PanelFitting.cs`, `Assets/Scripts/World/PanelViews.cs`
- Modify: `Assets/Scripts/UI/CraftingScreen.cs` (three entries under Power), `PlacementMode.Active` (or `|| PanelFitting.Active`)
- Test: `Assets/Tests/EditMode/PanelFittingTests.cs`

**Interfaces:**
- Consumes: Task 1 `Spot`, `MountsFor`; Task 3 `FitPanel`, `PanelOf`.
- Produces: Build entries "Electrical Panel (indoor)", "Electrical Panel (outdoor)", "Fused Disconnect" (category Power; cost = the item; act → `PanelFitting.Begin(mount)`); `PanelFitting.Begin(UtilityRules.Mount)`, `Active`: aim at a wireable building (Drilled Well with pump for the disconnect) within 6 m; the ghost sits at `Spot(...)` from the building's world bounds; green when the building allows the mount, has no panel, and the pack holds the item and the Hammer; click fits (takes the item); Esc/right click cancels. `PanelViews`: draws every `PanelFit` (swap points `util_panel_indoor`, `util_panel_outdoor`, `util_disconnect`; primitives until then) and the Power Shed's main panel on its wall; redraws on `PowerManager.Changed`. Room inside: finished cabins, barns, Workshop, Potter Shed, Smithy (Claude's list); others outside only.
- [ ] **Step 1: Write the failing tests:** `ThreeBuildEntries` (source: names and `PanelFitting.Begin(`, `PlacementMode` includes `PanelFitting.Active`); `RoomInsideList` (a static `PanelFitting.RoomInside(PileKind)` by reflection: cabin, barn, workshop true; walk-in greenhouse, Kitchen false); `FitTakesTheItemAndRefusesASecond` (FitPanel twice on one building id with a fake pack hook → second refused, one item taken).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `PanelFittingTests`, `TrenchLayoutTests`, `EquipNameFadeTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"Panels: fitted from the Build tab, inside or out; the well's disconnect"`.

**Playtest A (Mike):** fit an indoor panel in the cabin, an outdoor one on a greenhouse, a disconnect at the Drilled Well; check heights and facing; an old save's wired buildings show their panels and stay lit.

### Task 5: Trenches carry a conduit run

**Files:**
- Modify: `Assets/Scripts/World/Earthworks.cs` (`TrenchSave` appended `runFrom`, `runTo`; `laid` = "conduit"), `EarthworksBlockers.cs` / `TrenchLayoutProblem` (shared shed end), `TrenchVisuals.cs` (no stakes or string once laid)
- Test: `Assets/Tests/EditMode/TrenchConduitTests.cs`

**Interfaces:**
- Consumes: Tasks 1, 3; Earthworks' Pack hooks (`PackCount`, `PackTake`).
- Produces:
  - `public static Func<Vector3, float, int> ShedNear` (id of a Power Shed whose walls are within the reach, else 0) and `public static Func<Vector3, float, int> FedNear` (id of a wireable building with a panel, or a well with a disconnect, within reach, else 0); defaults use WoodManager piles, PowerManager panels and `UtilityRules.WallDistance` on view bounds.
  - `bool RunEnds(TrenchSave t, out int shedId, out int targetId)` (one end by a shed, the other by a fed target; either order).
  - `string LayProblem(int trenchId)`: null when laying can go; else `TrenchNotDug` (not every stretch dug, or any filled), `NoEnds`, `NoPanel`, `AlreadyFed`, too long (> MaxRunMetres), or `UtilityRules.Missing(...)`.
  - `bool LayConduit(int trenchId, out string why)`: takes the conduit sticks and both sweeps (no wire) by `WoodManager.Have`/`Spend` (pack, then barns within 50 m), sets `laid = "conduit"`, `runFrom`, `runTo`, raises `TrenchesChanged` and `RunLaid(trenchId)`. Needs both ends' panels fitted (Mike, after Playtest A).
  - `string PullProblem(int trenchId)` / `bool PullWire(int trenchId, out string why)`: only once conduit is laid and connected; takes `wireFeet` of Building Wire by `Have`/`Spend`, sets the appended `TrenchSave.wired`; refuses "the wire is pulled already". Filled stretches don't block it.
  - `bool RunLive(int trenchId)`: conduit laid, wire pulled, and every stretch filled.
  - Pack hooks: Earthworks' `PackCount`/`PackTake` defaults become `WoodManager.Have`/`WoodManager.Spend`; `PanelFitting` takes its panel the same way.
  - A trench with a run is never removed by `SettleRidges` (its ridges still settle); `RemoveTrench` refuses one with a run.
  - Layout: sample points within `UtilityRules.EndReach` of a Power Shed's walls skip the crossing check (`CrossesATrench`) and the 1.6 m line keep-out; elsewhere unchanged.
  - PowerManager listens to `RunLaid`: adds `WireRun { shedId, targetId, metres = trench length, trenchId }`.
- [ ] **Step 1: Write the failing tests** (fake hooks as in `TrenchDigTests`):
  - `LayingNeedsTheWholeTrenchDug` → `TrenchNotDug`.
  - `LayingNeedsAShedAndAFedBuilding` → `NoEnds` with no shed; `NoPanel` style when the building has no panel (FedNear 0 but a wireable building there: FedNear returns -id for "wireable, no panel").
  - `LayingTakesConduitAndSweepsOnly`: 10 m cable trench, hooks hold enough -> sticks and 2 sweeps taken per `PartsFor`, no wire; short -> `why` from `Missing` and nothing taken.
  - `WireOnlyAfterTheConduit`: `PullProblem` before laying -> refused; after laying -> takes exactly `wireFeet`; again -> "pulled already".
  - `PartsComeFromThePackThenTheBarns`: source check that the default hooks are `WoodManager.Have`/`Spend`, and `PanelFitting` uses them.
  - `LiveOnlyWhenWiredAndEveryStretchFilled` (Review Focus 2): lay, fill all -> not live (no wire); pull -> live; another: lay, pull, fill 2 of 10 -> not live; save/restore -> still not live; fill the rest -> live.
  - `ASettledTrenchWithARunStays`: fill all, 30 days → trench still there, `RunLive` true.
  - `TrenchesMayShareTheShedEnd` (Review Focus 4): two trenches starting 1 m apart beside a shed (ShedNear hook) lay out; two crossing 20 m away still refused.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `TrenchConduitTests`, `TrenchDigTests`, `TrenchLayoutTests`, `EarthworksSaveTests`, `PowerPanelTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"Trenches carry conduit: laid by the trench's ends, live when filled"`.

### Task 6: Laying by hand, and what you see

**Files:**
- Create: `Assets/Scripts/World/TrenchStretchView.cs` (IInteractable, ISecondaryInteractable on each open stretch's frame)
- Modify: `TrenchVisuals.cs` (conduit, sweeps, risers on strut), `AxeTool.cs` only if needed
- Test: `Assets/Tests/EditMode/TrenchConduitViewTests.cs`

**Interfaces:**
- Consumes: Task 5 `LayProblem`, `LayConduit`; Task 3 panels.
- Produces: looking at an open stretch without the Shovel: prompt `"Trench (cable) - R: lay conduit to the {name}"`, then once laid `"R: pull the wire to the {name}"`, or the `LayProblem`/`PullProblem` words; `CanInteract` false with the Shovel equipped (so Shovel R still fills). Drawn: a conduit along the trench floor 0.05 m up following `FloorY` (stretches with the run, open or not drawn once filled), a sweep at each trench end turning up, and at each end a riser from the ground at the panel's wall up a strut rail to the panel (`util_conduit`, `util_sweep90`, `util_strut`; primitives until then). Risers stay after filling.
- [ ] **Step 1: Write the failing tests:** `ShovelStillFills` (source: `CanInteract` checks `ToolRules.IsShovel`); `PromptNamesTheBuildingOrTheProblem` (a static `TrenchStretchView.PromptFor(string kindWord, string target, string problem)`); `RisersAreDrawnPerRun` (source: TrenchVisuals uses the three swap points).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `TrenchConduitViewTests`, `TrenchConduitTests`, `TrenchDigTests`, `FreeDiggingTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"Conduit in the trench, sweeps and risers to the panels"`.

### Task 7: The electrician digs too

**Files:**
- Modify: `Assets/Scripts/Economy/TradingPost.cs` (`CrewWireTargets`, the finishing step), `ElectricRules.cs` (bill words and parts), `PowerManager.WireByCrew`, `Earthworks` (`AddCrewRun`)
- Test: `Assets/Tests/EditMode/CrewConduitTests.cs`

**Interfaces:**
- Produces: `Earthworks.AddCrewRun(int shedId, Vector3 from, int targetId, Vector3 to)` → a two-point cable trench, every stretch dug and filled with ridge days 0, `laid = "conduit"`, run ends set, raised `RunLaid` (live at once). `WireByCrew` fits an Outdoor panel (Disconnect for a well) when there is none, then calls `AddCrewRun` from the shed's wall point nearest the target to the target's wall point nearest the shed (`UtilityRules.Spot` faces). Bill: per target the panel (or disconnect), two sweeps, sticks and wire by `PartsFor`.
- [ ] **Step 1: Write the failing tests:** `CrewRunIsLiveAtOnce` (Review Focus 5); `CrewTrenchStaysAndDoesntBlockTheShedEnd` (a player trench laid out beside the shed after a crew run is allowed); `CrewBillIncludesTheParts` (ElectricRules cost for a 20 m target = labour + panel + `PartsFor(20,0.6)` priced).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `CrewConduitTests` and the electrician tests. Expected: PASS.
- [ ] **Step 5: Commit** `"The electrician trenches, lays conduit and fits panels"`.

### Task 8: The art

**Files:** `Art/Blender_Work/utilities/*.py` and `.blend`, `Assets/Art/Utilities/*.fbx`, prefabs `Assets/Resources/Art/util_*.prefab`, icons re-rendered.
- [ ] **Step 1:** Model in Blender to real size: 1 in Sch 40 conduit (1.315 in OD, grey RAL 7038-ish, bell end), long sweep 90 (24 in radius), 1-5/8 in strut with two straps, indoor load center (~14 x 24 x 4 in, grey door), NEMA 3R outdoor (rain hood), 30 A fused disconnect with handle on a 4x4 post. Render previews for Mike.
- [ ] **Step 2: Mike approves the renders** (a stop: art taste is his).
- [ ] **Step 3:** Export, import, prefab at the swap points; re-render the five icons.
- [ ] **Step 4: Run** `ArtSwapTests`, `TrenchConduitViewTests`, `PanelFittingTests`. Expected: PASS.
- [ ] **Step 5: Commit** `"Art: conduit, sweep, strut, panels and disconnect"`.

### Task 9: Know-how, docs, full suite

**Files:** `KnowHowRules.cs` and `Journal_KnowHow_Text.md` (the power entry: panels, trenches, conduit, filling), `Development_Roadmap.md`, `Art_Checklist.md` (Done rows), `Power_System.md` (wiring section).
- [ ] **Step 1: Write the failing test** `KnowHowTellsConduitAndPanels`: the power entry contains "panel", "conduit", "trench", "fill".
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Write the text and docs.**
- [ ] **Step 4: Run the full EditMode suite** (Unity focused, or allow ~1 h unfocused). Expected: all pass except the 18 known `AiModelInboxTests`; no compile errors.
- [ ] **Step 5: Commit** `"Conduit and panels: Know-how, roadmap, docs"`.

**Playtest B (Mike):** dig a cable trench from the Power Shed to the Workshop, fit its panel, lay conduit, see it in the trench and up the walls, fill it and watch the lights come on at dusk; two trenches leaving the shed side by side; hire the electrician on a fresh shed and see its runs; save and load half filled; load an old save.
