# Auto-Routed Conduit Trench Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** E on a fitted building panel stakes a routed cable trench from a power source's panel (Power Shed or a powered building) to it, previewed green/red, one click to stake.

**Architecture:** A pure, engine-free grid router (`TrenchRouter`, Homestead.Economy) finds a path between two trench ends given a "blocked" test; `Earthworks` supplies that test from its existing layout rules, records the trench's two panels, and re-checks the result with `TrenchLayoutProblem`. A new `TrenchStaking` mode (like `TrenchLayout`) draws the preview and stakes it. The manual layout's aim check is fixed.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (`Assets/Tests/EditMode`, game types by reflection as in `TrenchLayoutTests`; Economy types directly).

**Spec:** `docs/superpowers/specs/2026-12-28-auto-routed-conduit-trench-design.md` (amends `2026-12-27-buried-utilities-design.md`).

## Global Constraints

- Trench rules unchanged except the length: max 8 bends, each leg at least 1 m, slope at most 25 degrees, tree clear 1 m, keep-apart 1.6 m (`TrenchRules.LineClear`).
- Cable trench length limit 150 m (was 80 m); the text "a trench can be at most 150 m".
- The keep-apart is waived within 3 m (`UtilityRules.EndReach`) of the walls of either building the routed trench joins (the Power Shed already has this waiver).
- Accept / redo only: no editing of a route. Left click stakes, Esc / right click cancels.
- Manual layout stays in the Build tab.
- Old saves: a trench without recorded panels keeps working by its ends, as today.
- Comments in the codebase's style: dated, say whose decision (Mike / Claude's call).

## Review Focus

- Panel B's building already has a trench staked to it but not yet laid: E on the panel must not stake a second one; it says "a trench to the <building> is staked already".
- No source at all (no shed panel reachable, nothing powered): E on the panel says so instead of opening an empty preview.
- Source and target buildings side by side (< 3 m apart): the route still has legs of at least 1 m or reports a clear reason, never a zero-length trench.
- A recorded panel whose building was taken down: `RunEnds` falls back to the trench's ends, never throws.
- Route around a building that sits exactly on the straight line: no staked point within 0.6 m of anything built (Earthworks re-check).

---

### Task 1: Trench length limit 150 m

**Files:**
- Modify: `01_Unity_Project/Homestead/Assets/Scripts/Economy/TrenchRules.cs`, `Scripts/UI/CraftingScreen.cs` (`TrenchHelp`), `Scripts/Economy/KnowHowRules.cs` (Dirt and Topsoil entry: "up to 80 m" -> "up to 150 m")
- Test: `Assets/Tests/EditMode/TrenchRulesTests.cs`

**Interfaces:** Produces `TrenchRules.MaxLength = 150f`, `TrenchRules.TooLong = "a trench can be at most 150 m"`.

- [ ] **Step 1:** Change the existing test at TrenchRulesTests.cs:37 to a 151 m line (`Pts(0, 0, 0, 76, 75, 76)`) expecting `"a trench can be at most 150 m"`, and add `Assert.That(TrenchRules.LayoutProblem(Pts(0, 0, 0, 74, 74, 74)), Is.Null)` (148 m).
- [ ] **Step 2:** Run EditMode tests `TrenchRulesTests`. Expected: FAIL on the message.
- [ ] **Step 3:** Set the constant and message; update the two help texts.
- [ ] **Step 4:** Run `TrenchRulesTests` and `TrenchLayoutTests`. Expected: PASS.
- [ ] **Step 5:** Commit `"Trenches: 150 m limit to match buried utilities"`.

### Task 2: TrenchRouter (pure)

**Files:**
- Create: `Assets/Scripts/Economy/TrenchRouter.cs`
- Test: `Assets/Tests/EditMode/TrenchRouterTests.cs`

**Interfaces:**
- Produces:
  - `public static class TrenchRouter`
  - `public const float Cell = 0.5f; public const float Margin = 20f; public const int MaxNodes = 200000;`
  - `public const string NoWay = "no way through - something is in the way";`
  - `public static List<(float x, float z)> Route((float x, float z) start, (float x, float z) end, Func<float, float, bool> blocked, out string problem)`: returns the staked points (start and end included) or null with `problem` set (`NoWay`, or a `TrenchRules` message such as `TooLong`, `TooManyBends`, `LegTooShort`).

Approach: A* on a `Cell` grid over the box around start and end grown by `Margin`, 8 neighbours, cost = distance + 0.5 per change of direction (prefers straight legs); start and end cells are never blocked. Then simplify: from each kept point, jump to the farthest later path point whose straight segment is clear (sample `blocked` every 0.25 m). Then drop any interior point that leaves a leg under `TrenchRules.MinLeg` if the joined segment is clear. Finally return `TrenchRules.LayoutProblem(points)` as `problem` if it isn't null (with points null).

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void OpenGroundIsOneStraightLeg()
{ var p = TrenchRouter.Route((0,0),(20,0),(x,z)=>false,out string why);
  Assert.That(why, Is.Null); Assert.That(p.Count, Is.EqualTo(2)); }

[Test] public void GoesAroundABlockAndNeverThroughIt()
{ Func<float,float,bool> wall = (x,z) => x>8 && x<12 && z>-5 && z<5;
  var p = TrenchRouter.Route((0,0),(20,0),wall,out string why);
  Assert.That(why, Is.Null); Assert.That(p.Count, Is.InRange(3, 10));
  for (int i=1;i<p.Count;i++) for (float f=0;f<=1;f+=0.02f)
    Assert.That(wall(Mathf.Lerp(p[i-1].x,p[i].x,f), Mathf.Lerp(p[i-1].z,p[i].z,f)), Is.False);
  Assert.That(TrenchRules.LayoutProblem(p), Is.Null); }

[Test] public void WalledInSaysNoWay()
{ Func<float,float,bool> ring = (x,z) => { float r = Mathf.Sqrt((x-20)*(x-20)+z*z); return r>3 && r<4; };
  Assert.That(TrenchRouter.Route((0,0),(20,0),ring,out string why), Is.Null);
  Assert.That(why, Is.EqualTo(TrenchRouter.NoWay)); }

[Test] public void TooFarSaysTooLong()
{ Assert.That(TrenchRouter.Route((0,0),(160,0),(x,z)=>false,out string why), Is.Null);
  Assert.That(why, Is.EqualTo(TrenchRules.TooLong)); }

[Test] public void EndsCloseTogetherStillMakeAValidTrenchOrAReason()
{ var p = TrenchRouter.Route((0,0),(1.5f,0),(x,z)=>false,out string why);
  Assert.That(p != null ? TrenchRules.LayoutProblem(p) : why, p != null ? Is.Null : Is.Not.Null); }
```

- [ ] **Step 2:** Run `TrenchRouterTests`. Expected: FAIL (type missing).
- [ ] **Step 3:** Implement `TrenchRouter.Route` as above in Homestead.Economy (no UnityEngine; use `System.Math`).
- [ ] **Step 4:** Run `TrenchRouterTests`. Expected: PASS, each test under 1 s.
- [ ] **Step 5:** Commit `"TrenchRouter: grid route between two trench ends"`.

### Task 3: Where a routed trench ends at a building

**Files:**
- Modify: `Assets/Scripts/Economy/UtilityRules.cs`
- Test: `Assets/Tests/EditMode/UtilityRulesTests.cs`

**Interfaces:** Produces `public const float TrenchEndOut = 1.2f;` and `public static (float x, float z) TrenchEnd(float cx, float cz, float halfX, float halfZ, float yaw, float towardX, float towardZ)`: the point `TrenchEndOut` outside the wall nearest (towardX, towardZ), level with it along that wall (clamped to the wall's length). For a building the toward point is its panel; for the Power Shed it is the other building's centre.

- [ ] **Step 1:** Tests: a 4x6 box at the origin, yaw 0, toward (1, 10) gives (1, 4.2); toward (1, 1) (an indoor panel near the +Z wall's inside) gives (1, 4.2); yaw 90 rotates the answer; the result's `WallDistance` is 1.2 within 0.01 (inside `EndReach`, outside the 0.6 m built clearance).
- [ ] **Step 2:** Run; expect FAIL.
- [ ] **Step 3:** Implement with the existing `ToLocal` and its inverse.
- [ ] **Step 4:** Run `UtilityRulesTests`; expect PASS.
- [ ] **Step 5:** Commit `"UtilityRules.TrenchEnd: where a routed trench meets a building"`.

### Task 4: Earthworks routes between two panels and remembers them

**Files:**
- Modify: `Assets/Scripts/World/Earthworks.cs` (TrenchSave, AddTrench, RunEnds, TrenchLayoutProblem, new RouteBetween)
- Test: `Assets/Tests/EditMode/TrenchRouteTests.cs` (set-up copied from `TrenchLayoutTests`, swapping `ShedNear`, `FedNear`, `HasRunTo`, `CanFeed` and a new `BoxOfPile` static as `TrenchConduitTests` does)

**Interfaces:**
- Consumes: `TrenchRouter.Route`, `UtilityRules.TrenchEnd`.
- Produces:
  - `TrenchSave`: appended `public int plannedFrom, plannedTo;` (0 in older saves).
  - `public TrenchSave AddTrench(TrenchRules.Kind kind, List<(float x, float z)> points, int plannedFrom = 0, int plannedTo = 0)`.
  - `public static Func<int, (bool exists, float cx, float cz, float halfX, float halfZ, float yaw)> BoxOfPile` (default from `PowerManager.BoxOf`).
  - `public static Func<int, (bool has, float x, float z)> PanelSpot` (default from `PowerManager.Instance.PanelOf`).
  - `public string TrenchLayoutProblem(TrenchRules.Kind kind, IReadOnlyList<(float x, float z)> points, params int[] sharedEnds)`: the existing check, with the keep-apart also waived within `EndReach` of the walls of any building in `sharedEnds`. The old two-argument call keeps working.
  - `public List<(float x, float z)> RouteBetween(int sourceId, int targetId, out string problem)`: ends from `TrenchEnd` (target toward its panel; source toward its panel, or toward the target's centre for a Power Shed), blocked test = `EarthworksBlockers.TrenchProblemAt` at the terrain height plus the keep-apart (waived near both buildings), route by `TrenchRouter.Route`, then `TrenchLayoutProblem(Cable, points, sourceId, targetId)` must be null.
  - `public TrenchSave TrenchStakedTo(int targetId)`: a trench not yet laid whose `plannedTo` is the target (null if none).
  - `RunEnds`: when `plannedFrom` and `plannedTo` are both non-zero and both buildings still exist, `sourceId = plannedFrom`, `targetId = plannedTo` (negative when it has no panel); otherwise the existing end-based logic.

- [ ] **Step 1: Failing tests:** `RoutedTrenchRecordsItsPanels` (AddTrench with 3, 7 saves and reloads `plannedFrom == 3`, `plannedTo == 7`); `RunEndsUsesTheRecordedPanels` (ends nowhere near either building, `RunEnds` gives 3 and 7); `RunEndsFallsBackWhenABuildingIsGone` (`BoxOfPile(3)` not existing, no throw, uses the ends); `RouteBetweenTwoBuildingsIsLayable` (two boxes 20 m apart on the flat test terrain: points not null, first point 1.2 m from the source's wall, last 1.2 m from the target's, `TrenchLayoutProblem(Cable, points, 3, 7)` null); `RouteGoesBesideAnotherTrenchNearTheSharedBuilding` (an existing trench ending at building 7: a route to 7 is still found); `StakedToFindsAnUnlaidTrench`.
- [ ] **Step 2:** Run `TrenchRouteTests`; expect FAIL.
- [ ] **Step 3:** Implement the interfaces above.
- [ ] **Step 4:** Run `TrenchRouteTests`, `TrenchLayoutTests`, `TrenchConduitTests`; expect PASS.
- [ ] **Step 5:** Commit `"Earthworks: route a trench between two panels and remember them"`.

### Task 5: Stake it from the panel (E, preview, click)

**Files:**
- Create: `Assets/Scripts/Player/TrenchStaking.cs`
- Modify: `Assets/Scripts/World/PanelSwitch.cs`, `Assets/Scripts/Player/PlacementMode.cs` (add `TrenchStaking.Active`)
- Test: `Assets/Tests/EditMode/TrenchStakingTests.cs`

**Interfaces:**
- Consumes: `Earthworks.RouteBetween`, `Earthworks.TrenchStakedTo`, `Earthworks.AddTrench(kind, points, from, to)`.
- Produces:
  - `public static List<int> TrenchStaking.SourcesFor(int targetId, IEnumerable<(int id, bool isShed, bool hasRun, bool canFeed, float distance)> candidates)`: Power Sheds and buildings with their own run that can feed, never the target, nearest first.
  - `public static string TrenchStaking.BlockedReason(bool hasPanel, bool fedAlready, bool stakedAlready, int sourceCount, string name)`: null when staking may start; else `"fit a panel at the {name} first"`, `"the {name} has its run already"`, `"a trench to the {name} is staked already"`, or `"nothing has power to run from yet - the Power Shed or a powered building"`.
  - `public static void TrenchStaking.Begin(int targetId)`; `public static bool TrenchStaking.Active`.
  - The prompt line: `"Trench from the {source} to the {target}: {m} m, {b} bends"` or `"... - {problem}"`, then `"Left click: stake it    Q: next source    Esc / Right click: cancel"` (Claude's call: cycling sources in the preview stands in for the spec's list).
  - On stake: `"Trench staked out ({m} m) - dig it a metre at a time: Shovel, hold click on the line."` (the manual layout's words).
- PanelSwitch: on a building panel (`!mainPanel`) with no trench feeding it (`Trench() == null`), the prompt is `"Stake a trench to the {target}"` and Interact calls `TrenchStaking.Begin(buildingId)` (Begin flashes `BlockedReason` when not null). Everything else on the panel is unchanged. The breaker toggle for a panel with no run moves to after a run exists (it does nothing useful before).

- [ ] **Step 1: Failing tests:** `SourcesAreShedsAndPoweredBuildingsNearestFirst`; `TheWellAndUnpoweredBuildingsAreNotSources`; each `BlockedReason` message (the Review Focus cases: staked already, no source); source checks that `PanelSwitch.cs` contains `"TrenchStaking.Begin("` and `PlacementMode.cs` contains `"TrenchStaking.Active"`.
- [ ] **Step 2:** Run `TrenchStakingTests`; expect FAIL.
- [ ] **Step 3:** Implement `TrenchStaking` on the `TrenchLayout` pattern (DontDestroyOnLoad helper object, LineRenderer with the same green/red unlit materials, `ToolStatus.Report`, settle frame, `StillLaying` checks). Route once on Begin and on each Q, not every frame.
- [ ] **Step 4:** Run `TrenchStakingTests` and the whole EditMode suite; expect PASS.
- [ ] **Step 5:** Commit `"Stake a conduit trench from the panel"`.

### Task 6: Manual layout aim works on dug ground

**Files:**
- Modify: `Assets/Scripts/Player/TrenchLayout.cs`
- Test: `Assets/Tests/EditMode/TrenchLayoutTests.cs`

**Interfaces:** Produces `public const float GroundTolerance = 0.2f;` and `public static bool IsGroundHit(float hitY, float terrainY)` (true when `|hitY - terrainY| <= 0.2`). `Aim` uses `Physics.RaycastAll`, sorted by distance, skipping colliders under the player's transform and triggers, and takes the first hit that `IsGroundHit` (or is a `TerrainCollider`).

- [ ] **Step 1:** Tests: `IsGroundHit(10.1f, 10f)` true, `IsGroundHit(10.5f, 10f)` false, `IsGroundHit(9.85f, 10f)` true; source check that `Aim` no longer requires `is TerrainCollider` alone.
- [ ] **Step 2:** Run; expect FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run `TrenchLayoutTests`; expect PASS.
- [ ] **Step 5:** Commit `"Trench layout: aim counts dug ground and ignores the player"`.

### Task 7: Playtest checklist and help text

**Files:**
- Create: `06_AI_Collaboration/Auto_Trench_Playtest_Checklist.md`
- Modify: `Scripts/Economy/KnowHowRules.cs` (the power/utilities entry: "E on a building's panel stakes a trench to it from the Power Shed or a powered building; Q picks another source")

- [ ] **Step 1:** Checklist: the barn from the screenshots (fit panel, E, green, stake, dig, lay conduit, pull wire, fill, breakers); cabin fed from the barn (Q to pick the barn); a route round a building; a blocked route's red reason; panel with a staked trench says so; manual layout goes green on dug ground; old save loads with its runs live.
- [ ] **Step 2:** Run the whole EditMode suite; expect PASS. Enter Play mode once; expect no console errors.
- [ ] **Step 3:** Commit `"Auto trench: playtest checklist and Know-how"`.

Not in this plan: the electrician crew. It doesn't lay trenches yet (ElectricianSite has no trench code); when it does, it calls `Earthworks.RouteBetween`.
