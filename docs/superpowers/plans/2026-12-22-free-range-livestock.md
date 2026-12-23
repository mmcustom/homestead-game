# Free-Range Livestock Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let chickens and goats free-range day by day from a switch on their screens, coming home by themselves at dusk, with the real trade-off (less bought feed; more hawk risk, garden damage, hidden nests, browsed saplings).

**Architecture:** One pure rules class, `FreeRangeRules`, holds every number and a row per animal kind. The hourly `LivestockManager` tick works out all effects from home and range, never from drawn positions. One shared drawing helper, `FreeRangeRoam`, gives the flock and herd views wander spots and the walk home. Chickens are slice FR1; goats are slice FR2, started only after Mike playtests FR1.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (`Assets/Tests/EditMode`, run through the Unity MCP `run_tests`).

**Spec:** `docs/superpowers/specs/2026-12-22-free-range-livestock-design.md`

## Global Constraints

- Free range **off** behaves exactly as the game does today: no changes to coop, run, pen, predators or feed.
- Saved switch: coop `cropFlags` bit **8**; goat shed `cropFlags` bit **4**. Old saves load with free range off and no hidden nests.
- Ranges: chickens **30 m** from the coop, goats **40 m** from the shed.
- Come home: head home from **19:00**, home by **19:30**; anything unable to reach home by 19:30 is placed home.
- Chicken feed found outside: spring/summer/fall **1/3**, winter **1/10**. Goat browse a day (of 2 kg): spring **1.6**, summer **1.8**, fall **1.2**, winter **0.2**.
- Hawk on a free-range day: **1/4** (rooster halves it); netting doesn't count while birds are out.
- Chicken garden scratch: **a quarter of a deer's bite** (`FenceRules.DeerBite / 4`); any closed fence ring protects a bed from chickens.
- Hidden nest: **1 in 10** per laying hen per free-range day; up to **12** eggs; gone (spoiled) **14** days after the first egg.
- Sapling browse: once a day per free-range goat, chance **1/2**; growth below **0.5** only; under **day 35** back to a fresh sprout, otherwise **14 days** lost.
- Who stays home: sick or hurt, a hen sitting in the nest box, a goat on the Milk Stand or at the Gambrel. Chicks under 6 weeks and kids under 60 days follow their mother.
- On-screen text at most 3 lines, nothing under size 26. Banners for scratching/browsing at most once every few hours (browse: once a day).
- Every new visual has one swap point for a prefab (hidden nest: `Art/livestock_hidden_nest`).
- Journal know-how stays current (new entry "Free-Ranging Your Animals").
- **No git commits** until Mike says "commit". Tasks end with tests passing, not with a commit.

## Review Focus

1. **An old save** (no bit 8/4, no `hiddenNests`, no `BirdState.outside`) must load with free range off and play exactly as before. Test in Task 6.
2. **Door shut while birds are out, then a sleep or time skip through the night**: the birds stay outside and the fox can take one even though the door is shut; opening the door brings them in. Test in Task 3.
3. **Switch turned off, or door shut, mid-day**: off brings them home within the hour; a shut door shuts them out, not in. Test in Task 3.
4. **A hidden nest hatches into a full coop**: chicks are capped by the coop's room, as the nest box is. Test in Task 4.
5. **The coop or shed is taken down** while nests exist or animals are out: its hidden nests are removed and nothing points at a missing building. Test in Task 4.

---

# Slice FR1: the shared system and chickens

### Task 1: FreeRangeRules

**Files:**
- Create: `Assets/Scripts/Economy/FreeRangeRules.cs`
- Test: `Assets/Tests/EditMode/FreeRangeFR1Tests.cs`

**Interfaces:**
- Produces:
  - `public enum FreeRangeKind { Chicken, Goat }`
  - `public static float RangeMetres(FreeRangeKind k)` (30, 40)
  - `public const int HeadHomeHour = 19; public const float HomeByHour = 19.5f;`
  - `public static bool IsOutHour(float hourOfDay)` true from 06:30 up to 19:00
  - `public static float ChickenFoundShare(int season)` (season 0 spring … 3 winter)
  - `public static float GoatBrowseKg(int season)`
  - `public const float FreeRangeHawkChance = 0.25f;`
  - `public const float ChickenScratchBite = FenceRules.DeerBite / 4f;`
  - `public const float HiddenNestChance = 0.1f; public const int HiddenNestCap = 12; public const int HiddenNestSpoilDays = 14;`
  - `public const float SaplingBrowseChance = 0.5f; public const int SaplingSmallDays = 35; public const int SaplingSetbackDays = 14;`
  - `public static bool StaysHome(bool ailing, bool sittingInBox, bool away)`
  - `public static bool GoesOut(bool freeRange, bool doorShut, float hourOfDay, bool staysHome)`
  - `public static bool ShutOut(bool wasOut, bool doorShut, float hourOfDay)`: true when an animal that was out finds the door shut at or after 19:00, or is out when the door is shut by day
  - `public const int CoopFreeRangeFlag = 8, ShedFreeRangeFlag = 4;`

- [ ] **Step 1: Write the failing tests** in `FreeRangeFR1Tests` (same header style as `PredatorsL1cTests`, comment citing Mike 2026-12-22):

```csharp
[Test] public void RangesAndHomeHoursMatchTheDesign() {
    Assert.That(FreeRangeRules.RangeMetres(FreeRangeKind.Chicken), Is.EqualTo(30f));
    Assert.That(FreeRangeRules.RangeMetres(FreeRangeKind.Goat), Is.EqualTo(40f));
    Assert.That(FreeRangeRules.IsOutHour(6.5f), Is.True);
    Assert.That(FreeRangeRules.IsOutHour(18.9f), Is.True);
    Assert.That(FreeRangeRules.IsOutHour(19f), Is.False);
    Assert.That(FreeRangeRules.IsOutHour(3f), Is.False);
}
[Test] public void FoodFoundOutsideBySeason() {
    Assert.That(FreeRangeRules.ChickenFoundShare(0), Is.EqualTo(1f/3f).Within(1e-6f));
    Assert.That(FreeRangeRules.ChickenFoundShare(2), Is.EqualTo(1f/3f).Within(1e-6f));
    Assert.That(FreeRangeRules.ChickenFoundShare(3), Is.EqualTo(0.1f).Within(1e-6f));
    Assert.That(new[]{0,1,2,3}.Select(FreeRangeRules.GoatBrowseKg), Is.EqualTo(new[]{1.6f,1.8f,1.2f,0.2f}));
}
[Test] public void WhoGoesOut() {
    Assert.That(FreeRangeRules.GoesOut(true, false, 10f, false), Is.True);
    Assert.That(FreeRangeRules.GoesOut(false, false, 10f, false), Is.False, "off is today's game");
    Assert.That(FreeRangeRules.GoesOut(true, true, 10f, false), Is.False, "a shut door keeps them in");
    Assert.That(FreeRangeRules.GoesOut(true, false, 20f, false), Is.False);
    Assert.That(FreeRangeRules.StaysHome(true, false, false), Is.True);
    Assert.That(FreeRangeRules.StaysHome(false, true, false), Is.True);
    Assert.That(FreeRangeRules.StaysHome(false, false, true), Is.True);
}
[Test] public void ADoorShutOnAnimalsOutsideShutsThemOut() {
    Assert.That(FreeRangeRules.ShutOut(true, true, 12f), Is.True);
    Assert.That(FreeRangeRules.ShutOut(true, true, 21f), Is.True);
    Assert.That(FreeRangeRules.ShutOut(false, true, 12f), Is.False);
    Assert.That(FreeRangeRules.ShutOut(true, false, 21f), Is.False);
}
[Test] public void TradeOffNumbers() {
    Assert.That(FreeRangeRules.FreeRangeHawkChance, Is.EqualTo(0.25f));
    Assert.That(FreeRangeRules.ChickenScratchBite, Is.EqualTo(FenceRules.DeerBite / 4f).Within(1e-6f));
    Assert.That(FreeRangeRules.HiddenNestChance, Is.EqualTo(0.1f));
    Assert.That(FreeRangeRules.HiddenNestCap, Is.EqualTo(12));
    Assert.That(FreeRangeRules.HiddenNestSpoilDays, Is.EqualTo(14));
    Assert.That(FreeRangeRules.CoopFreeRangeFlag & (ChickenRules.DoorShutFlag | ChickenRules.AutoDoorFlag | ChickenRules.NettingFlag), Is.EqualTo(0));
    Assert.That(FreeRangeRules.ShedFreeRangeFlag & (GoatRules.DoorShutFlag | GoatRules.GoatProofFlag), Is.EqualTo(0));
}
```

- [ ] **Step 2:** Run EditMode tests filtered to `FreeRangeFR1Tests`. Expected: compile failure, `FreeRangeRules` not defined.
- [ ] **Step 3:** Implement `FreeRangeRules` with the signatures and values above (pure static class, no `UnityEngine` calls).
- [ ] **Step 4:** Run `FreeRangeFR1Tests`. Expected: all pass.

### Task 2: The coop switch, hawk chance and screen

**Files:**
- Modify: `Assets/Scripts/Economy/ChickenRules.cs` (HawkChance, banner words)
- Modify: `Assets/Scripts/World/ChickenCoop.cs` (flag accessors)
- Modify: `Assets/Scripts/UI/CoopScreen.cs` (button, header)
- Test: `Assets/Tests/EditMode/FreeRangeFR1Tests.cs`

**Interfaces:**
- Consumes: `FreeRangeRules.CoopFreeRangeFlag`, `FreeRangeHawkChance`.
- Produces:
  - `ChickenCoop.FreeRange(WoodPileState coop) -> bool`, `ChickenCoop.SetFreeRange(WoodPileState coop, bool on)`
  - `ChickenRules.HawkChance(bool netting, bool doorShut, bool grownRooster, bool freeRange) -> float`; the old 3-argument overload stays and calls it with `freeRange: false`.
  - `ChickenRules.HawkTook(string bird, bool yard)`: "A hawk took a {bird} from the yard." when `yard`.
  - `ChickenRules.FreeRangeWords(bool on) -> string`: "Free range" / "In the run".

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void TheHawkComesOftenerOnAFreeRangeDayAndNettingDoesntHelp() {
    Assert.That(ChickenRules.HawkChance(true, false, false, true), Is.EqualTo(0.25f).Within(1e-6f));
    Assert.That(ChickenRules.HawkChance(false, false, true, true), Is.EqualTo(0.125f).Within(1e-6f));
    Assert.That(ChickenRules.HawkChance(false, true, false, true), Is.EqualTo(0f), "door shut: nobody out");
    Assert.That(ChickenRules.HawkChance(false, false, false, false), Is.EqualTo(1f/7f).Within(1e-6f), "off is unchanged");
}
[Test] public void TheCoopScreenHasAFreeRangeButton() {
    string src = SourceText("Scripts/UI/CoopScreen.cs");
    Assert.That(src, Does.Contain("ChickenCoop.SetFreeRange"));
    Assert.That(ChickenRules.FreeRangeWords(true), Is.EqualTo("Free range"));
    Assert.That(ChickenRules.FreeRangeWords(false), Is.EqualTo("In the run"));
}
```

- [ ] **Step 2:** Run. Expected: compile failure on the new overloads.
- [ ] **Step 3:** Implement the interfaces. Add a ninth action button "Free range: On/Off" to `CoopScreen` (64 px high like the rest, text 26+), and put `FreeRangeWords` in the header beside "Door open/shut".
- [ ] **Step 4:** Run `FreeRangeFR1Tests` and `PredatorsL1cTests`. Expected: all pass.

### Task 3: The chicken hour (feed, hawks, shut out, foxes, garden)

**Files:**
- Modify: `Assets/Scripts/Managers/LivestockManager.cs` (`RunHour`, `Predators`, `TakeBird`, `BirdState`)
- Modify: `Assets/Scripts/World/GardenBeds.cs` (scratch)
- Test: `Assets/Tests/EditMode/FreeRangeFR1Tests.cs`

**Interfaces:**
- Consumes: Task 1, Task 2.
- Produces:
  - `BirdState.outside` (bool, appended field): the bird is out in the range now.
  - `FreeRangeRules.FeedNeedKg(float baseNeed, bool out, int season) -> float` (added to Task 1's file): `baseNeed * (1 - ChickenFoundShare(season))` when out.
  - `FreeRangeRules.FoxCanReach(bool doorShut, bool anyOutside) -> bool`: `!doorShut || anyOutside`.
  - `GardenBeds.ChickenScratch(Vector3 home, float reach, float bite) -> string` (crop name or null): like `GoatNibble`, but skips any bed inside any closed fence ring (`FenceProtectionAt(bed).rabbit || .deer`, i.e. any ring).
  - `LivestockManager.UpdateOutside(WoodPileState coop, List<BirdState> birds, int hourOfDay)`: sets each bird's `outside` from `GoesOut`/`ShutOut`/`StaysHome` (a chick follows its mother by `motherId`-free rule: chicks follow any outside hen of the coop; a hen sitting a hidden nest stays `outside`).

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void OutBirdsEatLessBoughtFeed() {
    Assert.That(FreeRangeRules.FeedNeedKg(0.3f, true, 1), Is.EqualTo(0.2f).Within(1e-6f));
    Assert.That(FreeRangeRules.FeedNeedKg(0.3f, true, 3), Is.EqualTo(0.27f).Within(1e-6f));
    Assert.That(FreeRangeRules.FeedNeedKg(0.3f, false, 1), Is.EqualTo(0.3f));
}
[Test] public void AFoxReachesBirdsShutOutsideEvenWithTheDoorShut() { // Review Focus 2
    Assert.That(FreeRangeRules.FoxCanReach(true, true), Is.True);
    Assert.That(FreeRangeRules.FoxCanReach(true, false), Is.False);
    Assert.That(FreeRangeRules.FoxCanReach(false, false), Is.True, "an open door, as now");
}
[Test] public void ShuttingTheDoorMiddayShutsThemOutAndOffBringsThemHome() { // Review Focus 3
    Assert.That(FreeRangeRules.ShutOut(true, true, 13f), Is.True);
    Assert.That(FreeRangeRules.GoesOut(false, false, 13f, false), Is.False);
}
[Test] public void TheChickenHourUsesTheFreeRangeRules() {
    string src = SourceText("Scripts/Managers/LivestockManager.cs");
    Assert.That(src, Does.Contain("FreeRangeRules.FeedNeedKg"));
    Assert.That(src, Does.Contain("FreeRangeRules.FoxCanReach"));
    Assert.That(src, Does.Contain("GardenBeds.ChickenScratch"));
    Assert.That(src, Does.Contain("UpdateOutside("));
}
```

- [ ] **Step 2:** Run. Expected: compile failure.
- [ ] **Step 3:** Implement. In `RunHour`'s coop loop: call `UpdateOutside` first; feed need per eater uses `FeedNeedKg` for outside birds; the 7 a.m. hawk roll uses the 4-argument `HawkChance` with `freeRange` = switch on and door open; a free-range hawk takes from `outside` birds only, banner `HawkTook(name, true)`; the fox (both the sent raider and the worked-out case) proceeds when `FoxCanReach(doorShut, anyOutside)` and takes from outside birds when the door is shut; each daylight hour with birds out, roll `ChickenScratch(coop.position, RangeMetres(Chicken), ChickenScratchBite)` at chance 1/4, banner at most every 3 hours. At 19:30 birds not shut out go in (`outside = false`).
- [ ] **Step 4:** Run `FreeRangeFR1Tests`, `ChickensL1aTests`, `ChicksL1bTests`, `PredatorsL1cTests`. Expected: all pass.

### Task 4: Hidden nests and sitting outside

**Files:**
- Modify: `Assets/Scripts/Managers/LivestockManager.cs` (laying split, `Brood`, coop removal)
- Create: `Assets/Scripts/World/HiddenNestView.cs` (draws a nest, E picks eggs, swap point `Art/livestock_hidden_nest`)
- Test: `Assets/Tests/EditMode/FreeRangeFR1Tests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 3.
- Produces:
  - `[Serializable] public class HiddenNest { public int id; public int coopId; public float x, z; public int eggs; public int firstEggDay; public int sitterId; }` and `LivestockState.hiddenNests` (`List<HiddenNest>`, appended).
  - `FreeRangeRules.NestSpoiled(int firstEggDay, int today) -> bool` (`today - firstEggDay >= 14`).
  - `FreeRangeRules.NestRoom(int eggs) -> int` (`12 - eggs`, never below 0).
  - `LivestockManager.PickNest(int nestId) -> int` (eggs given to the player as `chicken_eggs`; removes the nest unless a hen sits on it, which can't be picked).
  - `LivestockManager.RemoveNestsOf(int coopId)`, called where a coop is taken down.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void AHiddenNestHoldsTwelveAndSpoilsAfterFourteenDays() {
    Assert.That(FreeRangeRules.NestRoom(10), Is.EqualTo(2));
    Assert.That(FreeRangeRules.NestRoom(14), Is.EqualTo(0));
    Assert.That(FreeRangeRules.NestSpoiled(100, 113), Is.False);
    Assert.That(FreeRangeRules.NestSpoiled(100, 114), Is.True);
}
[Test] public void AHiddenNestHatchesNoMoreThanTheCoopHasRoomFor() { // Review Focus 4
    Assert.That(ChickenRules.ClutchSize(10, 9), Is.EqualTo(3), "the nest-box cap applies outside too");
    StringAssert.Contains("ChickenRules.ClutchSize(", SourceText("Scripts/Managers/LivestockManager.cs"));
}
[Test] public void TakingDownACoopRemovesItsNests() { // Review Focus 5
    string src = SourceText("Scripts/Managers/LivestockManager.cs");
    Assert.That(src, Does.Contain("public void RemoveNestsOf(int coopId)"));
    Assert.That(SourceText("Scripts/World/ChickenCoop.cs"), Does.Contain("RemoveNestsOf("));
}
[Test] public void TheHiddenNestHasASwapPoint() {
    Assert.That(SourceText("Scripts/World/HiddenNestView.cs"), Does.Contain("Art/livestock_hidden_nest"));
}
```

- [ ] **Step 2:** Run. Expected: compile failure.
- [ ] **Step 3:** Implement. Once a day at 8 a.m., each laying, outside hen rolls `HiddenNestChance`; on a hit her eggs that day go to her nest (made on the first hit at a spot from `FreeRangeRoam.Spot`, Task 5, preferring long grass or brush). Eggs over `NestRoom` are lost. At 6 a.m. in the broody season a nest with 6+ eggs and no sitter can take a hen by `MayGoBroody`/`ClutchSize` rules; she sets `sitterId`, stays `outside` at night (fox reachable). After 21 days chicks are added to the coop, capped by room, and the nest is removed. Nests past `NestSpoiled` (and not sat) are removed daily. Coop screen line "A hen is laying outside" while any nest of that coop exists.
- [ ] **Step 4:** Run `FreeRangeFR1Tests`, `ChicksL1bTests`. Expected: all pass.

### Task 5: Drawing the flock out and home (shared roam)

**Files:**
- Create: `Assets/Scripts/World/FreeRangeRoam.cs`
- Modify: `Assets/Scripts/World/CoopFlock.cs`
- Test: `Assets/Tests/EditMode/FreeRangeFR1Tests.cs`

**Interfaces:**
- Consumes: Task 1, `BirdState.outside`.
- Produces:
  - `public static class FreeRangeRoam` with `Vector3 Spot(Vector3 home, float range, System.Func<Vector3,bool> allowed)` (samples up to 12 tries around `home`; falls back to `home`) and `bool OpenGround(Vector3 p, Vector3 home, bool hopsWattle)` (false over water, within 1.5 m of a built structure or inside the cabin footprint, or inside a closed fence ring that does not also hold `home`; for `hopsWattle` only deer-fence rings count).
  - `CoopFlock`: a bird with `outside` walks to `Spot(coop, 30, OpenGround)` targets; from 19:00 targets the pop door; at 19:30 any not there are placed in the house.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void ASpotNeverFallsOutsideTheRange() {
    var home = new Vector3(10, 0, 10);
    for (int i = 0; i < 50; i++)
        Assert.That(Vector3.Distance(FreeRangeRoam.Spot(home, 30f, p => true), home), Is.LessThanOrEqualTo(30.001f));
    Assert.That(FreeRangeRoam.Spot(home, 30f, p => false), Is.EqualTo(home), "never stuck: falls back to home");
}
[Test] public void TheFlockUsesTheSharedRoam() {
    string src = SourceText("Scripts/World/CoopFlock.cs");
    Assert.That(src, Does.Contain("FreeRangeRoam.Spot"));
    Assert.That(src, Does.Contain("FreeRangeRules.HomeByHour"));
}
```

- [ ] **Step 2:** Run. Expected: compile failure.
- [ ] **Step 3:** Implement as the interfaces say; reuse `CoopFlock`'s walk speed and idle/walk/eat animations.
- [ ] **Step 4:** Run `FreeRangeFR1Tests`, `AnimalArtTests`. Expected: pass. Then Play Mode check with Mike's save: switch on at a coop, birds walk out at 6:30, come in by 19:30; console 0 errors.

### Task 6: Saving, old saves and know-how

**Files:**
- Modify: `Assets/Scripts/Managers/LivestockManager.cs` (`RestoreState`: null `hiddenNests` becomes empty)
- Modify: KnowHowRules (new entry and Happening `FreeRanged`), `05_Documentation/Game_Systems/Journal_KnowHow_Text.md` (entry text, word for word), Keeping Chickens entry (one line on free range)
- Modify: `05_Documentation/Game_Systems/Farming_and_Livestock.md` (an "FR1 as built" section)
- Modify: `05_Documentation/Game_Systems/Art_Checklist.md` (a `- [ ]` item for `livestock_hidden_nest` with an image-generator prompt, keeping its layout: `## ` headings, `- [ ]`/`- [x]`, the "Refreshed YYYY-MM-DD" line)
- Test: `Assets/Tests/EditMode/FreeRangeFR1Tests.cs`, `KnowHowTests.cs` (entry count)

**Interfaces:**
- Consumes: everything above.
- Produces: `KnowHowRules.Happening.FreeRanged`, noted the first time a switch is turned on.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void AnOldSaveLoadsWithFreeRangeOff() { // Review Focus 1
    var old = JsonUtility.FromJson<LivestockState>("{\"birds\":[{\"id\":1,\"coopId\":5}]}");
    Assert.That(old.birds[0].outside, Is.False);
    Assert.That(old.hiddenNests == null || old.hiddenNests.Count == 0, Is.True);
    Assert.That(ChickenRules.Flag(7, FreeRangeRules.CoopFreeRangeFlag), Is.False, "a coop saved with door, auto door and netting");
}
[Test] public void TheKnowHowHasAFreeRangeEntry() {
    Assert.That(SourceText("../05_Documentation/Game_Systems/Journal_KnowHow_Text.md"), Does.Contain("Free-Ranging Your Animals"));
}
```
(Fix the relative path to `05_Documentation` the way `KnowHowTests` already reads it.)

- [ ] **Step 2:** Run. Expected: fail.
- [ ] **Step 3:** Implement; write the know-how text (short lines) and update the docs.
- [ ] **Step 4:** Run the full EditMode suite. Expected: everything passes (count the new total for Mike). **Stop for Mike's FR1 playtest.**

---

# Slice FR2: goats (start after Mike's FR1 playtest)

### Task 7: The shed switch and the goat hour

**Files:**
- Modify: `Assets/Scripts/World/GoatShed.cs`, `Assets/Scripts/UI/GoatScreen.cs`, `Assets/Scripts/Economy/GoatRules.cs`, `Assets/Scripts/Managers/LivestockManager.cs` (`GoatHour`, `Loose`, `Coyote`, `GoatState`)
- Test: `Assets/Tests/EditMode/FreeRangeFR2Tests.cs`

**Interfaces:**
- Consumes: Task 1 (`ShedFreeRangeFlag`, `GoatBrowseKg`, `GoesOut`, `ShutOut`, `StaysHome`), Task 3's `FoxCanReach` (same rule for coyotes).
- Produces:
  - `GoatShed.FreeRange(WoodPileState)`, `GoatShed.SetFreeRange(WoodPileState, bool)`; `GoatRules.FreeRangeWords(bool)` "Free range" / "In the pen".
  - `GoatState.outside` (appended).
  - `GoatRules.EatFreeRange(float needKg, float browseKg, ref float hay) -> bool`: browse first, then hay; pen grass untouched.
  - `GoatRules.MayEscape` is not called for goats that are `outside`.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void OutGoatsBrowseFirstThenEatHayAndLeaveThePenGrass() {
    float hay = 10f;
    Assert.That(GoatRules.EatFreeRange(2f/24f, 1.6f/24f, ref hay), Is.True);
    Assert.That(hay, Is.EqualTo(10f - 0.4f/24f).Within(1e-5f));
}
[Test] public void FreeRangeGoatsDontHopTheFenceAndCoyotesReachOnlyThoseShutOut() {
    string src = SourceText("Scripts/Managers/LivestockManager.cs");
    Assert.That(src, Does.Contain("GoatRules.EatFreeRange"));
    Assert.That(src, Does.Contain("goat.outside"));
    Assert.That(FreeRangeRules.FoxCanReach(true, true), Is.True);
}
[Test] public void TheShedScreenHasAFreeRangeButton() {
    Assert.That(SourceText("Scripts/UI/GoatScreen.cs"), Does.Contain("GoatShed.SetFreeRange"));
    Assert.That(GoatRules.FreeRangeWords(false), Is.EqualTo("In the pen"));
}
```

- [ ] **Step 2:** Run. Expected: compile failure.
- [ ] **Step 3:** Implement. Kids under 60 days follow their mother (`motherId`); a goat with `Away` or an ailment stays home. Outside goats nibble gardens hourly with `GardenBeds.GoatNibble(shed.position, RangeMetres(Goat), GoatRules.EscapeBitePerHour)` (deer fence protects). The coyote proceeds when `FoxCanReach(doorShut || goatProof, anyOutside)` and takes from outside goats.
- [ ] **Step 4:** Run `FreeRangeFR2Tests` and all `GoatsL2*Tests`. Expected: pass.

### Task 8: Goats browse saplings

**Files:**
- Modify: `Assets/Scripts/Economy/RegrowRules.cs`, `Assets/Scripts/Managers/WoodManager.cs`, `Assets/Scripts/Managers/LivestockManager.cs`
- Test: `Assets/Tests/EditMode/FreeRangeFR2Tests.cs`

**Interfaces:**
- Produces:
  - `RegrowRules.BrowsedStamp(int stamp, int today) -> int`: if days since < 35, `HeldStamp(today)` (fresh sprout); else `stamp + 14`.
  - `RegrowRules.Browsable(float growth) -> bool`: `growth > 0 && growth < StumpGoneGrowth`.
  - `WoodManager.BrowseSapling(Vector3 near, float range) -> bool`: picks one growing felled entry within range whose growth is `Browsable` and that isn't inside a deer-fence ring; sets its `fellStamp` with `BrowsedStamp`; sets `regrowDirty = true`.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void ASmallSaplingIsEatenBackAndABiggerOneLosesTwoWeeks() {
    int today = 200;
    Assert.That(RegrowRules.BrowsedStamp(today - 20 + 1, today), Is.EqualTo(RegrowRules.HeldStamp(today)));
    Assert.That(RegrowRules.BrowsedStamp(today - 50 + 1, today), Is.EqualTo(today - 50 + 1 + 14));
    Assert.That(RegrowRules.Browsable(0.3f), Is.True);
    Assert.That(RegrowRules.Browsable(0.5f), Is.False, "past half grown: too tall");
}
[Test] public void FreeRangeGoatsBrowseOnceADay() {
    Assert.That(SourceText("Scripts/Managers/LivestockManager.cs"), Does.Contain("BrowseSapling("));
    Assert.That(FreeRangeRules.SaplingBrowseChance, Is.EqualTo(0.5f));
}
```

- [ ] **Step 2:** Run. Expected: compile failure.
- [ ] **Step 3:** Implement; roll once a day at noon per outside goat; one banner a day at most ("The goats are browsing your young trees.").
- [ ] **Step 4:** Run `FreeRangeFR2Tests`, `RegrowTests`. Expected: pass.

### Task 9: Drawing the herd, know-how and docs

**Files:**
- Modify: `Assets/Scripts/World/GoatHerd.cs` (a `Mode.Range` using `FreeRangeRoam`, `hopsWattle: true`; walk home from 19:00, placed in the shed at 19:30), know-how goat entries, `Journal_KnowHow_Text.md`, `Farming_and_Livestock.md` ("FR2 as built")
- Test: `Assets/Tests/EditMode/FreeRangeFR2Tests.cs`

- [ ] **Step 1: Write the failing test:**

```csharp
[Test] public void TheHerdUsesTheSharedRoam() {
    string src = SourceText("Scripts/World/GoatHerd.cs");
    Assert.That(src, Does.Contain("FreeRangeRoam.Spot"));
    Assert.That(src, Does.Contain("Mode.Range"));
}
```

- [ ] **Step 2:** Run. Expected: fail.
- [ ] **Step 3:** Implement; update know-how and docs.
- [ ] **Step 4:** Run the full EditMode suite. Expected: everything passes. Play Mode check with Mike's save; console 0 errors. **Stop for Mike's FR2 playtest.**
