# Fence Layout and Supply Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Lay out a whole fence line at once as planned Fence Sites, build each one with the Hammer from a Fence Supply pile, Pole Barn or pack within 50 m, and add the Split Rail Fence.

**Architecture:** The pure maths (chaining, closing, split rail, supply order) goes in `FenceRules` and is edit-mode tested. A planned section is a `WoodPileState` of the new kind `FenceSite`, so it saves and loads like any pile. It stays out of `IsFenceKind`, so rings, raids and gate heights only ever see built panels. Building a site turns it, in place, into the same panel kind the game builds today. `PlacementMode` gains a layout state that keeps placing sites until the player stops.

**Tech Stack:** Unity 6 HDRP, C#, NUnit edit-mode tests (Assets/Tests/EditMode), run through MCP for Unity `run_tests`.

**Spec:** `05_Documentation/Game_Systems/Fence_Layout_and_Supply.md` (approved by Mike 2026-12-07)

Paths below are relative to `01_Unity_Project/Homestead/` unless they start with `05_Documentation`.

## Global Constraints

- New `PileKind` values are appended to the end of the enum, never inserted (saves are numbers). New `WoodPileState` fields are appended too, so older saves load them as 0.
- Fence panels already in saves (WattleFence, DeerFence, FenceGate) must load and behave exactly as before.
- Supply radius: 50 m (`BarnRules.FeedRadius`). Order of drawing: pack, then Fence Supply piles within 50 m of the site (nearest first), then Pole Barns within 50 m of the site (nearest first).
- Blows: 6 per section, 8 per gate.
- Split rail: 1.2 m tall, 2 Logs per section, keeps nothing out. Split rail gate: 2 Logs + 1 Cordage, split rail height.
- Fitted last section: `MinLength` 0.3 m up to full + `CloseMetres` (2.4 + 0.8 = 3.2 m); longer gaps get full sections first.
- Layout keys: left click adds, right click removes the last planned section, G makes the next section a gate, Enter (or a click on the line's own last end) ends the line open, Esc leaves layout keeping what was laid.
- Planning costs nothing and needs no Hammer. Building a site needs the Hammer.
- Never commit. Mike commits himself when he says "commit". Each task ends by listing its changed files.
- Tests may use pure static classes (`FenceRules`, `BarnRules`) directly. For engine types, assert on source text the way `GardenGB4bTests.SourceText` does, or reach them by reflection.

## Review Focus

1. Clicking back over the line just laid (aim behind the last end): the new section would lie on a planned one. Expected: red, "There's a fence there already". Pinned in Task 3.
2. Materials in a supply pile just outside 50 m of the site. Expected: they don't count, and the prompt names what is still missing. Pinned in Task 4.
3. Saving and loading with planned sites, or loading in the middle of a layout. Expected: the sites come back as sites, and layout mode ends. Pinned in Task 6 (Play Mode check plus `StillPlacing` unchanged).
4. Taking down a Fence Supply pile that still holds materials. Expected: refused while it isn't empty, so nothing is lost. Pinned in Task 4.
5. Pressing E to swap a gate on a built panel. Expected: nothing happens, because only unbuilt sites swap. Pinned in Task 5.

---

### Task 1: FenceRules maths (split rail, chaining, closing)

**Files:**
- Modify: `Assets/Scripts/Economy/FenceRules.cs`
- Test: `Assets/Tests/EditMode/FenceLayoutRulesTests.cs` (new)

**Interfaces:**
- Produces:
  - `enum Type { Wattle, Deer, Gate, SplitRail }` (SplitRail appended)
  - `const float SplitRailHeight = 1.2f; const int SplitRailLogs = 2, SplitGateLogs = 2, SplitGateCordage = 1;`
  - `Height(Type.SplitRail) == SplitRailHeight`; `DeerProof(SplitRail) == false`
  - `static float GateHeight(bool besideDeer, bool besideWattle, bool besideSplit)`: deer beside, or nothing beside → DeerHeight; else wattle beside → WattleHeight; else SplitRailHeight. The old 2-argument overload stays and calls it with `besideSplit=false`.
  - `ProtectionAt` drops SplitRail segments before both ring checks, and a bed inside a ring that has split rail in it is protected from nothing. Implement this as: the rabbit ring uses non-split segments only.
  - `static List<Placement> Run(Point from, Point aim, IList<Segment> standing, Point? lineStart, Type type)`: the sections one click adds.
  - `const int SectionBlows = 6, GateBlows = 8;`

- [ ] **Step 1: Write the failing tests** in `FenceLayoutRulesTests`:
  - `SplitRailIsWaistHighAndKeepsNothingOut`: `Height(SplitRail)==1.2f`. A closed square ring of 4 SplitRail segments around (0,0) gives `ProtectionAt(...).rabbits==false && .deer==false`. A ring of 3 Deer + 1 SplitRail gives both false.
  - `GateBesideSplitRailIsSplitRailHeight`: `GateHeight(false,false,true)==1.2f`; `GateHeight(true,false,true)==DeerHeight`; `GateHeight(false,false,false)==DeerHeight`.
  - `ARunAwayFromAnyEndIsOneFullSection`: from (0,0), aim (10,0), nothing standing, no lineStart → 1 placement, length 2.4, centre (1.2,0), closes false.
  - `ARunCloseToAnEndIsFittedToIt`: from (0,0), aim (2.9,0.1), standing has a lone segment ending at (3.0,0) → 1 placement, closes, length 3.0 ±0.01.
  - `ARunShrinksToAShortGap`: free end at (1.0,0), aim (1.0,0) → 1 placement, closes, length 1.0 ±0.01.
  - `ALongGapGetsFullSectionsThenAFittedOne`: lineStart (7.0,0), aim (7.0,0) → 3 placements, lengths 2.4, 2.4, 2.2 (±0.01), only the last closes.
  - `AGapUnderMinLengthIsNotFitted`: free end at (0.2,0), aim there → no placement has closes==true.
  - `ARunNeverClosesOntoItsOwnStart`: a free end equal to `from` is never the target.

- [ ] **Step 2: Run** `run_tests` EditMode, group `FenceLayoutRulesTests`. Expected: compile failure or FAIL.

- [ ] **Step 3: Implement** in `FenceRules.cs`. `Run` algorithm:
  - **Targets:** the free ends of `standing` plus `lineStart`, minus any within `JoinMetres` of `from`. Pick the target nearest the aim, within `SnapMetres` (1.6) of the aim.
  - **No target:** one full section from `from` toward the aim. With the aim within 0.05 m of `from`, it carries on the way `AwayFrom` gives.
  - **A target at distance d from `from`:**
    - `d < MinLength`: treat it as no target.
    - `d <= full + CloseMetres`: one fitted section that closes.
    - Otherwise: `k = ceil((d - full - CloseMetres) / full)` full sections along the line, then one fitted section of `d - k*full` that closes.

  Also add SplitRail to `Name`, `Header` and the help strings: the name is "Split Rail Fence", and the header is `$"Split Rail Fence ({length:0.0} m) - marks a boundary; keeps nothing out"`.

- [ ] **Step 4: Run.** Expected: `FenceLayoutRulesTests` and `GardenGB4bTests` PASS.

- [ ] **Step 5: List the changed files** for Mike.

### Task 2: Costs and supply order (pure)

**Files:**
- Modify: `Assets/Scripts/Economy/FenceRules.cs`
- Test: `Assets/Tests/EditMode/FenceLayoutRulesTests.cs`

**Interfaces:**
- Produces:
  - `public struct Cost { public string itemId; public int count; }` and `static Cost[] CostOf(Type type, Type line)`:
    - Wattle: 4 `sticks` + 6 `branches`
    - Deer: 1 `logs` + 1 `wire_mesh`
    - SplitRail: 2 `logs`
    - Gate in a SplitRail line: 2 `logs` + 1 `cordage`
    - Gate in any other line: 2 `lumber` + 1 `cordage`
  - `static int[] SupplyTake(int want, int pack, IList<int> supplies, IList<int> barns)`: counts in order `[pack, supplies..., barns...]`, built on `BarnRules.Allocate`.
  - `static readonly string[] SupplyItems = { SticksId, BranchesId, LogsId, LumberId, CordageId, WireMeshId };`

- [ ] **Step 1: Failing tests:**
  - `GatesCostWhatTheirLineIsMadeOf`: the five cost cases above, with exact ids and counts.
  - `ThePackIsUsedFirstThenSuppliesThenBarns`: `SupplyTake(5, 1, [2, 9], [9])` equals `[1, 2, 2, 0]`. `SupplyTake(5, 0, [], [3])` equals `[0, 3]`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: List the changed files.**

### Task 3: New kinds, saved fields, sites that don't count as fence

**Files:**
- Modify: `Assets/Scripts/Managers/WoodManager.cs` (PileKind enum ~line 47, WoodPileState, `IsFenceKind`, `FenceTypeOf`, `FenceSegments`, `CanBuildFenceAt` ~2647, `PileName`, `CostOf`, `Buildable`, `GateHeightOf`)
- Modify: `Assets/Scripts/World/PlacedStructure.cs` (build switch ~89, header switch ~3644, secondary prompt ~3756)
- Modify: `Assets/Scripts/World/FenceVisuals.cs`
- Test: `Assets/Tests/EditMode/FenceLayoutWiringTests.cs` (new; source-text asserts)

**Interfaces:**
- Produces:
  - `PileKind.SplitRailFence, PileKind.FenceSite, PileKind.FenceSupply`, appended in that order after `Rabbitry`.
  - `WoodPileState` appended: `public int fenceSiteType; public int fenceLineType;` (a `FenceRules.Type` as int: what the site becomes, and the line it is in). Site length goes in `jobHours`, as panels do.
  - `IsFenceKind` adds `SplitRailFence` (not `FenceSite`); `FenceTypeOf(SplitRailFence) == Type.SplitRail`.
  - `static bool IsFenceSite(PileKind k)`, `static FenceRules.Type SiteTypeOf(WoodPileState s)`, `static PileKind PanelKindFor(FenceRules.Type t)`.
  - `List<FenceRules.Segment> FenceSegments(bool includeSites)`. The no-argument version stays built-only. Sites give a segment of their `SiteTypeOf` type and length.
  - `CanBuildFenceAt` treats sites like fences: the "There's a fence there already" check covers them, and they are skipped by the "Runs into the ..." spacing check.
  - `GateHeightOf` passes `besideSplit` from joined built SplitRail panels.
  - `FenceVisuals.Build` draws two new things:
    - **A SplitRail panel:** Mike's model when `Resources.Load<GameObject>("Art/world_fence_split_rail")` exists; otherwise placeholder rails, 3 rails between 2 posts, 1.2 m tall.
    - **A site:** the ghost of its panel, drawn as stakes at each end with a string line at 0.9 m, in one shared translucent material. Its collider is a thin box along the line, so it can be aimed at.

- [ ] **Step 1: Failing tests** in `FenceLayoutWiringTests` (source text):
  - The enum ends with `Rabbitry, SplitRailFence, FenceSite, FenceSupply }`.
  - WoodPileState's source contains `public int fenceSiteType;`.
  - `IsFenceKind` contains `PileKind.SplitRailFence` and not `PileKind.FenceSite`.
  - `FenceSegments(bool includeSites)` exists.
  - `ASiteLyingOnAPlannedSectionIsRefused`: `CanBuildFenceAt` contains `IsFenceSite(other.kind)` within its "already" check (Review Focus 1).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
  - `PileName(FenceSite)` is "<type name> site", for example "Wattle Fence site" or "Gate site".
  - `CostOf(FenceSite)` and `CostOf(FenceSupply)` are empty.
  - `CostOf(SplitRailFence)` maps `FenceRules.CostOf(SplitRail, SplitRail)`.
  - Import Mike's `Fences\split rail fence.glb` and `split rail gate 1.glb` as `Resources/Art/world_fence_split_rail` and `world_fence_split_rail_gate`. Follow the homestead-blender-art import steps: real size, one panel 2.4 m between post centres, pivot at the middle of the panel on the ground, panel running along local +X. A SplitRail-line gate site, once built, uses the gate model.
- [ ] **Step 4: Run** the whole EditMode suite (ArtSwapTests included, because new kinds go through PlacedStructure). Expected: PASS. The console has no errors.
- [ ] **Step 5: List the changed files.**

### Task 4: Fence Supply pile and spending near a site

**Files:**
- Modify: `Assets/Scripts/Managers/WoodManager.cs`
- Modify: the Storage Bin's transfer path (find it with a grep for `PileKind.StorageBin`). FenceSupply reuses it, accepting only `FenceRules.SupplyItems`.
- Modify: `Assets/Scripts/World/PlacedStructure.cs`:
  - Model: a placeholder stack of rails and stakes.
  - Header: `"Fence Supply - fence sites within 50 m build from it"`.
- Test: `Assets/Tests/EditMode/FenceLayoutWiringTests.cs`

**Interfaces:**
- Consumes: `FenceRules.SupplyTake`, `FenceRules.CostOf`, `FenceRules.SupplyItems` (Task 2); `BarnsFeeding(Vector3)` and `TakeFromBarns` (existing).
- Produces:
  - `List<WoodPileState> WoodManager.SuppliesFeeding(Vector3 at)`: FenceSupply piles that `BarnRules.Feeds`, nearest first.
  - `int WoodManager.FenceHave(Vector3 at, string itemId)`: pack + supplies + barns at `at`.
  - `int WoodManager.SpendForFence(Vector3 at, string itemId, int count)`: draws through `SupplyTake`.
  - `string WoodManager.FenceSiteNeeds(WoodPileState site)`: null when everything is there; otherwise something like "2 more Logs".
  - A FenceSupply can't be dismantled while it holds anything. Message: "Empty the Fence Supply first".

- [ ] **Step 1: Failing tests** (source asserts):
  - `SpendForFence` calls `FenceRules.SupplyTake`.
  - `SuppliesFeeding` uses `BarnRules.Feeds` (Review Focus 2).
  - "Empty the Fence Supply first" exists (Review Focus 4).
  - `Buildable` contains `PileKind.FenceSupply`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the EditMode suite. Expected: PASS.
- [ ] **Step 5: List the changed files.**

### Task 5: Building a site with the Hammer; swapping and clearing sites

**Files:**
- Modify: `Assets/Scripts/Player/AxeTool.cs` (`UpdateHammering`, ~line 323)
- Modify: `Assets/Scripts/Managers/WoodManager.cs`
- Modify: `Assets/Scripts/World/PlacedStructure.cs` (E prompt and action on sites)
- Test: `Assets/Tests/EditMode/FenceLayoutWiringTests.cs`, `FenceLayoutRulesTests.cs`

**Interfaces:**
- Consumes: Task 3 kinds and fields; `FenceSiteNeeds`, `SpendForFence`, `FenceHave` (Task 4).
- Produces:
  - `bool WoodManager.FenceBlow(WoodPileState site, float efficiency)`:
    - On the first blow (`buildProgress == 0`), if `FenceSiteNeeds` is not null it does nothing. Otherwise it spends the whole cost through `SpendForFence(site.position, ...)`.
    - Progress uses `WellsAndOuthouses.AdvanceBuild(progress, efficiency, SectionBlows or GateBlows)`.
    - Returns true on the finishing blow.
  - `bool WoodManager.CompleteFenceSite(WoodPileState site)`: sets kind to `PanelKindFor(SiteTypeOf(site))` and buildProgress to 0; respawns the pile in place (the same respawn `FinishSite` uses); calls `RefreshGatesBeside`; notes `KnowHowRules.Happening.FencePlaced`.
  - `void WoodManager.ToggleSiteGate(WoodPileState site)`: only for `IsFenceSite` with `buildProgress == 0`. Swaps `fenceSiteType` between Gate and `fenceLineType`, then redraws.
  - Site prompts:
    - E prompt: `"E: make it a gate"` or `"E: make it a section"`.
    - Secondary prompt with the Hammer: `"Clear the site (free)"`. It removes the pile.
  - `UpdateHammering` on a site:
    - Prompt: `$"{name} ({length:0.0} m) - hold click with the Hammer to build"`.
    - Short of materials: `$"Need {needs} - bring them to a Fence Supply, a Pole Barn or your pack"`.
    - On finish, flash `$"{FenceRules.Name(type)} built."`

- [ ] **Step 1: Failing tests:**
  - `UpdateHammering` source contains `WoodManager.IsFenceSite(placed.State.kind)` and `wood.FenceBlow(`.
  - `ToggleSiteGate` source checks `IsFenceSite` and `buildProgress` (Review Focus 5).
  - `CompleteFenceSite` calls `RefreshGatesBeside`.
  - Pure test `SectionsTakeSixBlowsAndGatesEight`.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the EditMode suite. Expected: PASS, with no console errors.
- [ ] **Step 5: List the changed files.**

### Task 6: Layout mode in Placement Mode and the Build screen

**Files:**
- Modify: `Assets/Scripts/Player/PlacementMode.cs`
- Modify: `Assets/Scripts/UI/CraftingScreen.cs` (~795 and ~1080): add Split Rail Fence and Fence Supply entries; the fence entries' help says the line is laid out, then built with the Hammer from a Fence Supply.
- Modify: `Assets/Scripts/Managers/WoodManager.cs`
- Test: `Assets/Tests/EditMode/FenceLayoutWiringTests.cs`

**Interfaces:**
- Consumes: `FenceRules.Run`, `FenceRules.Place` (Task 1), and `FenceSegments(true)`, `CanBuildFenceAt` (Task 3).
- Produces:
  - `WoodPileState WoodManager.PlanFenceSite(FenceRules.Type siteType, FenceRules.Type lineType, BuildSpot spot, float yaw, float length)`:
    - Runs `CanBuildFenceAt` with a new `bool needHammer` parameter (default true) set to false.
    - Adds and spawns a FenceSite pile and returns it, or returns null if refused.
  - PlacementMode layout state: `List<WoodPileState> laid` (for undo), `FenceRules.Point? lineStart, lineEnd`, `bool nextIsGate`.
    - **Before the first click:** today's single ghost, `FenceRules.Place` on `FenceSegments(true)`, turned by the mouse wheel when on its own.
    - **After it:** one `PlacementGhost` for each placement that `FenceRules.Run(lineEnd, aim, FenceSegments(true), lineStart, lineType)` returns. Each is scaled to its length and goes red when its `CanBuildFenceAt` says no; the first red reason is shown.
    - **Left click:** plans all the placements, only if every one is valid. If the last one closes, layout ends with "Fence laid out - build each section with the Hammer".
    - **G:** sets `nextIsGate`, which applies to the first placement of the next click.
    - **Right click:** removes `laid`'s last pile and steps `lineEnd` back. With nothing laid, it cancels as today.
    - **Enter, or a click within `JoinMetres` of `lineEnd`:** ends the line open.
    - **Esc:** ends layout, keeping what was laid.
    - Key line, exactly: `"Left click: add    G: gate    Right click: undo    Enter: stop here    Esc: done"`.
  - `Confirm` no longer calls `BuildPile` for fence kinds; it goes through `PlanFenceSite`.

- [ ] **Step 1: Failing tests:**
  - The PlacementMode source contains `FenceRules.Run(`, `PlanFenceSite(` and the exact key line.
  - The CraftingScreen source contains `PileKind.SplitRailFence` and `PileKind.FenceSupply`.
  - `StillPlacing` still returns false when the game leaves Playing (Review Focus 3).
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the EditMode suite. Expected: PASS, with no console errors.
- [ ] **Step 5: Play Mode check** (Claude, through MCP; screenshots with `manage_camera`):
  1. Lay a 4-section ring round a bed and close it; confirm the last section was fitted.
  2. Undo one section and close the ring again.
  3. Swap one section to a gate with E.
  4. Stock a Fence Supply and hammer every site.
  5. Confirm a deer-fence ring makes the bed read "fenced against deer and rabbits".
  6. Save, load, and confirm the sites and panels come back.
- [ ] **Step 6: List the changed files.**

### Task 7: Docs and hand-over

**Files:**
- Modify: `05_Documentation/Game_Systems/Gardening_Basics.md`: section 6 now says the fence is laid out as a line rather than placed panel by panel, and points to the spec.
- Modify: `05_Documentation/Game_Systems/Art_Checklist.md`: the split rail fence and gate are in use; the Fence Supply model is a placeholder and wanted as art.
- Modify: `05_Documentation/Game_Systems/Fence_Layout_and_Supply.md`: Status becomes "built, awaiting Mike's playtest".

- [ ] **Step 1: Update the three docs.**
- [ ] **Step 2: Give Mike** the full list of changed code and test files for his "commit", and what to try in his playtest.
