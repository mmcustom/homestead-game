# New Game Setup Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** New Game asks for a name and Male/Female (no skin tones, no parcel list), and the name is saved and shown on the slot list and journal heading.

**Architecture:** Engine-free `HomesteaderRules` (cleaning, defaults, possessive heading) tested in EditMode; a self-installing `HomesteaderManager` saved in the player file like `HandsLookManager`; the main menu, land panel, save slot info, slot panel and journal read from them.

**Tech Stack:** Unity 6 HDRP, C#, NUnit EditMode tests (tests see Economy code; game code is checked with source-text asserts).

**Spec:** `docs/superpowers/specs/2026-12-23-new-game-setup-design.md`

## Global Constraints

- Name: max 24 characters; trimmed; inner whitespace runs collapsed to one space; control characters and `<` `>` removed; empty gives `"Homesteader"`.
- New game skin tone: 2 (Medium). `HandsLookRules.Default` is unchanged.
- Slot list Name column: `"Slot 3 · Mike"` (middle dot U+00B7) when the save has a non-default homesteader name, else the slot name alone.
- Journal heading: `"Mike's Field Journal"`; name ending in s or S → `"James' Field Journal"`; default name → `"Field Journal"`.
- On-screen text: at most 3 lines, nothing under size 26 for new labels where the screen allows (existing panel uses 22-26; new labels use 24+).
- Old saves (no homesteader entry) load as `"Homesteader"`.

## Review Focus

1. A name of only spaces or only `<>` → "Homesteader" (Task 1 test).
2. A 40-character pasted name → cut to 24, no trailing space left by the cut (Task 1 test).
3. A name with rich-text like `<b>Bob</b>` → "bBob/b", never bold tags in the slot list (Task 1 test).
4. Restart after a loss (MainMenuNote path) still opens the first screen with the name box (Task 3 source assert on ShowDifficulty unchanged).
5. Pioneer (no savings) opens the land panel straight on the loan summary, and Back from there returns to the first screen (Task 3 source assert).

---

### Task 1: HomesteaderRules

**Files:**
- Create: `Assets/Scripts/Economy/HomesteaderRules.cs`
- Test: `Assets/Tests/EditMode/HomesteaderTests.cs`

**Interfaces:**
- Produces: `public static class HomesteaderRules { const int MaxLength = 24; const string DefaultName = "Homesteader"; const int NewGameTone = 2; static string Clean(string raw); static bool IsDefault(string name); static string JournalTitle(string name); static string SlotLabel(string slotName, string homesteader); static HandsLook NewGameLook(ArmsKind arms); }`

- [ ] **Step 1: Write the failing tests** in `HomesteaderTests`:
  - `Clean(null)`, `Clean("")`, `Clean("   ")`, `Clean("<>")` → `"Homesteader"`
  - `Clean("  Mike   Mack ")` → `"Mike Mack"`
  - `Clean("<b>Bob</b>")` → `"bBob/b"`; `Clean("A\tB\nC")` → `"A B C"`
  - `Clean(new string('x', 23) + " yz")` → length ≤ 24 and does not end with a space
  - `JournalTitle("Mike")` → `"Mike's Field Journal"`; `JournalTitle("James")` → `"James' Field Journal"`; `JournalTitle("Homesteader")` and `JournalTitle(null)` → `"Field Journal"`
  - `SlotLabel("Slot 3", "Mike")` → `"Slot 3 · Mike"`; `SlotLabel("Slot 3", "")`, `SlotLabel("Slot 3", "Homesteader")` → `"Slot 3"`
  - `NewGameLook(ArmsKind.Female)` → arms Female, tone 2
- [ ] **Step 2:** run `HomesteaderTests` — expect compile failure (no type).
- [ ] **Step 3:** implement. Clean order: null→""; control chars (char.IsControl) → space; drop `<` `>`; collapse whitespace; trim; cut to 24; trim end; empty → DefaultName.
- [ ] **Step 4:** run `HomesteaderTests` — all pass.

### Task 2: HomesteaderManager, save slot info, slot list, journal heading

**Files:**
- Create: `Assets/Scripts/Managers/HomesteaderManager.cs`
- Modify: `Assets/Scripts/Managers/SaveManager.cs`, `Assets/Scripts/UI/SlotPanel.cs`, `Assets/Scripts/UI/JournalScreen.cs`, `Assets/Scripts/Managers/GameManager.cs`
- Test: `Assets/Tests/EditMode/HomesteaderTests.cs` (source asserts)

**Interfaces:**
- Consumes: Task 1.
- Produces: `HomesteaderManager.Instance`, `public static string PendingNewGame`, `public string Name` (never null, cleaned), `public static string CurrentName` (Instance?.Name ?? DefaultName), `public void ResetForNewGame()`; ISaveable file `"player"`, key `"homesteader"`, data `[Serializable] struct HomesteaderSaveData { public string name; }`. `SaveManager.SlotInfo.Homesteader` (string, "" when absent).

- [ ] **Step 1: Write the failing source asserts:** HomesteaderManager.cs contains `string ISaveable.SaveKey => "homesteader";`; GameManager.cs contains `HomesteaderManager.Instance.ResetForNewGame();`; SaveManager.cs contains `homesteader = HomesteaderManager.CurrentName,` and `info.Homesteader = data.homesteader ?? "";`; SlotPanel.cs contains `HomesteaderRules.SlotLabel(`; JournalScreen.cs contains `HomesteaderRules.JournalTitle(HomesteaderManager.CurrentName)`.
- [ ] **Step 2:** run — fail.
- [ ] **Step 3:** implement. Manager mirrors HandsLookManager (self-installing, DontDestroyOnLoad, Register/Unregister); RestoreState runs Clean; a save without the key keeps DefaultName — reset Name to DefaultName in ResetForNewGame before applying Pending, and on load GameManager's ResetManagers path must reset it too (call the same reset where HandsLook is reset, line ~173, before loads restore). SlotInfoData gains `public string homesteader;`. SlotPanel's name cell uses `HomesteaderRules.SlotLabel(info.Name, info.Homesteader)`. JournalScreen `Title` returns the journal title.
- [ ] **Step 4:** run `HomesteaderTests`, `SaveTests`/slot groups — pass.

### Task 3: New Game screen and land panel

**Files:**
- Modify: `Assets/Scripts/UI/MainMenuController.cs`, `Assets/Scripts/UI/LandPurchasePanel.cs`
- Test: `Assets/Tests/EditMode/HomesteaderTests.cs` (source asserts); existing land/menu tests updated where they assert the Land step.

**Interfaces:**
- Consumes: Tasks 1-2; `UiKit.Input(Transform, string name, string placeholder, int size, bool multiline)`.

- [ ] **Step 1: Write the failing source asserts:** MainMenuController.cs contains `HomesteaderManager.PendingNewGame = HomesteaderRules.Clean(` and `HandsLookManager.PendingNewGame = HomesteaderRules.NewGameLook(` and does not contain `HandsLookPicker.Build(`; LandPurchasePanel.cs contains `GoTo(HasSavings ? Step.Split : Step.Summary)` for opening and its Back from the first shown step calls onBack.
- [ ] **Step 2:** run — fail.
- [ ] **Step 3:** implement. In place of the arms row (y 420): label "Name" (24), input (placeholder "Homesteader", characterLimit 24, size 24) at x 140 w 360; Male / Female buttons (24) at x 540/670 w 120, selected style via UiKit.SetSelected, default Male. LandPurchasePanel: parcel index 0 always; open on Split, or Summary for no savings; Back from Split closes; Back from Summary goes to Split if HasSavings else closes; the Land group is never shown (leave LandRules.Starters/IsAvailable untouched).
- [ ] **Step 4:** run `HomesteaderTests` plus land/loan groups — pass; fix any test that asserted the old Land step, with a ruling.

### Task 4: Full suite and playtest hand-off

- [ ] Run full EditMode suite; only known noise allowed (AiModelInboxTests TearDown "Access denied").
- [ ] Self-review the branch diff against the spec; report to Mike for a playtest. No commit until he asks.
