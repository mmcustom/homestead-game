# Inventory Grid and HUD Quick-Key Bar Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Show the ten quick keys as an icon bar on the HUD (tools equip, food and water are used), and turn the Inventory screen's list into an icon grid with a selected-item panel and the same key bar to drag onto.

**Architecture:** A pure `HotkeyRules` (Homestead.Economy, testable) decides what a key may hold, what a press does and how a square looks. `InventoryManager` uses it. One `QuickKeyStrip` UI component draws the ten squares and is used twice: by a new `QuickKeyHud` (its own overlay canvas, made at scene load) and by `InventoryScreen`. `InventoryScreen`'s left side becomes a grid; every per-row action moves, unchanged in behaviour, into a selected-item panel.

**Tech Stack:** Unity 6 HDRP, uGUI built in code with `UiKit`, NUnit EditMode tests (test assembly sees only Homestead.Economy; game code is checked by source text, as the project's *WiringTests do).

**Spec:** `docs/superpowers/specs/2026-12-22-inventory-grid-and-hotbar-design.md`

## Global Constraints
- Ten keys, 1-9 then 0 (`InventoryManager.HotkeySlots`, `HotkeyKeys`, `HotkeyLabel`), unchanged.
- A key holds a Tool that equips (not `IsCarriedOnly`), or an item with `IsFood` (food or water). Nothing else.
- Press: Tool → equip, or put away if it is the equipped one; food/water → `Food.Consume(item)` once; not carried → "Not carrying the {name}." flash; empty → "Nothing on key {N}." flash.
- HUD bar: bottom centre, ten squares, icon + key number; equipped outlined; count shown when more than one carried; not carried dimmed; empty faint. Shown only while the game is live (`GameState.Playing`).
- Grid: rows of **8**, sorted category then name (as today); big count on each square.
- Every action the list row has today stays: main use (equip/put away, eat, drink, wear/take off, sleep), quantity stepper, Drop, Cook/Boil/Split/Refill/Salt (+ salt hides), Cancel, queue progress, info/tips, freshness/fuel/seed-age/food detail.
- Keys set by dragging an item onto a square of the inventory's strip; dragging a set square off the strip clears it; pointing at a square and pressing a number still sets that key.
- Text no smaller than 26 on screen, except the key number in a square's corner.
- Old saves keep their key setup; food on a key round-trips through save.
- **No git commits until Mike says "commit".**

## Review Focus
1. **A key holding food when the last one is eaten**: the square dims (not carried) and keeps the assignment; pressing it flashes "Not carrying". Test in Task 1.
2. **Pressing a food key while the player can't eat (full, or the screen open)**: `Food.Consume` decides; the bar refreshes its count. Covered by Task 1's rule (press → Consume) and Task 2's source check.
3. **An old save with a non-equippable item on a key** (e.g. a Tent from a hand-edited save): dropped on load, as today. Test in Task 1 (CanHold).
4. **The HUD bar overlapping the tool status line or interaction prompt**: checked in Play Mode in Task 3 by screenshot; bar sits at least 20 px above the bottom and below the status line.
5. **A selected item that is dropped/eaten to zero**: the panel clears to "Choose an item"; no stale buttons act on a missing item. Test in Task 4 (source check for the clear) and Play Mode.

---

### Task 1: HotkeyRules and food on keys

**Files:**
- Create: `Assets/Scripts/Economy/HotkeyRules.cs`
- Modify: `Assets/Scripts/Managers/InventoryManager.cs` (`SetHotkey`, `PressHotkey`, `RestoreState` filter)
- Test: `Assets/Tests/EditMode/QuickKeyTests.cs`

**Interfaces:**
- Produces:
  - `public enum KeyPress { Empty, NotCarried, Equip, PutAway, Consume }`
  - `public enum KeyLook { Empty, Dim, Normal, Equipped }`
  - `HotkeyRules.CanHold(bool isTool, bool carriedOnly, bool isFood) -> bool` = `(isTool && !carriedOnly) || isFood`
  - `HotkeyRules.OnPress(bool assigned, bool carried, bool isTool, bool equipped) -> KeyPress`
  - `HotkeyRules.Look(bool assigned, bool carried, bool equipped) -> KeyLook`
  - `HotkeyRules.CountText(int carried) -> string` ("" for 0 or 1, else the number)
  - `HotkeyRules.EmptyFlash(string keyLabel)` = `$"Nothing on key {keyLabel}."`; `NotCarriedFlash(string name)` = `$"Not carrying the {name}."`

- [ ] **Step 1: Write the failing tests**
```csharp
[Test] public void AKeyHoldsEquippableToolsAndFoodAndWaterOnly() {
    Assert.That(HotkeyRules.CanHold(true, false, false), Is.True);
    Assert.That(HotkeyRules.CanHold(true, true, false), Is.False, "Tent, Sleeping Bag, Weather Station");
    Assert.That(HotkeyRules.CanHold(false, false, true), Is.True, "food or water");
    Assert.That(HotkeyRules.CanHold(false, false, false), Is.False, "logs, stone, clothing");
}
[Test] public void APressEquipsPutsAwayOrUses() {
    Assert.That(HotkeyRules.OnPress(false, false, false, false), Is.EqualTo(KeyPress.Empty));
    Assert.That(HotkeyRules.OnPress(true, false, true, false), Is.EqualTo(KeyPress.NotCarried));
    Assert.That(HotkeyRules.OnPress(true, true, true, false), Is.EqualTo(KeyPress.Equip));
    Assert.That(HotkeyRules.OnPress(true, true, true, true), Is.EqualTo(KeyPress.PutAway));
    Assert.That(HotkeyRules.OnPress(true, true, false, false), Is.EqualTo(KeyPress.Consume));
    Assert.That(HotkeyRules.OnPress(true, false, false, false), Is.EqualTo(KeyPress.NotCarried), "the last one eaten: the key stays set"); // Review Focus 1
}
[Test] public void ASquareLooksByWhatItHolds() {
    Assert.That(HotkeyRules.Look(false, false, false), Is.EqualTo(KeyLook.Empty));
    Assert.That(HotkeyRules.Look(true, false, false), Is.EqualTo(KeyLook.Dim));
    Assert.That(HotkeyRules.Look(true, true, false), Is.EqualTo(KeyLook.Normal));
    Assert.That(HotkeyRules.Look(true, true, true), Is.EqualTo(KeyLook.Equipped));
    Assert.That(HotkeyRules.CountText(1), Is.EqualTo(""));
    Assert.That(HotkeyRules.CountText(12), Is.EqualTo("12"));
}
[Test] public void TheInventoryUsesTheRules() { // Review Focus 2, 3
    string src = SourceText("Scripts/Managers/InventoryManager.cs");
    Assert.That(src, Does.Contain("HotkeyRules.CanHold("));
    Assert.That(src, Does.Contain("HotkeyRules.OnPress("));
    Assert.That(src, Does.Contain("Food.Consume("));
}
```
- [ ] **Step 2:** Refresh Unity; console shows CS0103 for `HotkeyRules`.
- [ ] **Step 3:** Implement `HotkeyRules`. In `InventoryManager`: `SetHotkey` and the `RestoreState` filter use `CanHold(item.Category == ItemCategory.Tool, IsCarriedOnly(id), item.IsFood)`; `PressHotkey` switches on `OnPress(...)`: Equip → `Equip(id)`, PutAway → `Unequip()`, Consume → `Food.Consume(item)` then `HotkeysChanged?.Invoke()`, NotCarried/Empty → `ToolStatus.Flash(...)` with the rules' words.
- [ ] **Step 4:** Run `QuickKeyTests` and the existing hotkey/inventory tests (`InventoryManager`-related suites, `LedgerItemTests`). Expected: all pass, console 0 errors.

### Task 2: QuickKeyStrip (the shared ten squares)

**Files:**
- Create: `Assets/Scripts/UI/QuickKeyStrip.cs`
- Test: `Assets/Tests/EditMode/QuickKeyTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces: `public class QuickKeyStrip : MonoBehaviour` with
  - `public static QuickKeyStrip Create(RectTransform parent, float square, bool editable)` — ten squares in a row, `square` px each, 8 px apart.
  - `public void Refresh()` — icon (`ItemIcons.For(id)`), key label (`InventoryManager.HotkeyLabel`), count (`HotkeyRules.CountText`), look (`HotkeyRules.Look`): Equipped = gold outline, Dim = icon at 35% alpha, Empty = faint frame.
  - `public int SlotUnderPointer` (-1 if none).
  - When `editable`: each square is an `IDropHandler` (a dropped `GridItemDrag` sets that key via `SetHotkey`) and an `IBeginDragHandler`/`IEndDragHandler` (dragging a set square off the strip clears it).
  - Subscribes to `InventoryManager.HotkeysChanged`, `EquippedToolChanged`, `Player.Changed`; unsubscribes on destroy.

- [ ] **Step 1: Failing test**
```csharp
[Test] public void TheStripDrawsTenSquaresFromTheRules() {
    string src = SourceText("Scripts/UI/QuickKeyStrip.cs");
    Assert.That(src, Does.Contain("InventoryManager.HotkeySlots"));
    Assert.That(src, Does.Contain("HotkeyRules.Look("));
    Assert.That(src, Does.Contain("HotkeyRules.CountText("));
    Assert.That(src, Does.Contain("IDropHandler"));
    Assert.That(src, Does.Contain("HotkeysChanged -="), "unsubscribes");
}
```
- [ ] **Step 2:** Run; fails (file missing).
- [ ] **Step 3:** Implement as the Interfaces say; text sizes: count 26, key number 18.
- [ ] **Step 4:** Run `QuickKeyTests`; pass; console 0 errors.

### Task 3: QuickKeyHud on the HUD

**Files:**
- Create: `Assets/Scripts/UI/QuickKeyHud.cs`
- Test: `Assets/Tests/EditMode/QuickKeyTests.cs`

**Interfaces:**
- Consumes: Task 2.
- Produces: `public class QuickKeyHud : MonoBehaviour`, made by `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Make()` on a DontDestroyOnLoad object with its own Screen Space Overlay canvas (CanvasScaler set like the game's other code-built screens, e.g. CoopScreen's), sort order below the game screens. A `QuickKeyStrip.Create(root, 72f, false)` anchored bottom centre, 24 px up. Visible only while `GameManager.Instance.State == GameState.Playing`.

- [ ] **Step 1: Failing test**
```csharp
[Test] public void TheHudBarSitsBottomCentreAndShowsOnlyInPlay() {
    string src = SourceText("Scripts/UI/QuickKeyHud.cs");
    Assert.That(src, Does.Contain("RuntimeInitializeOnLoadMethod"));
    Assert.That(src, Does.Contain("QuickKeyStrip.Create("));
    Assert.That(src, Does.Contain("GameState.Playing"));
}
```
- [ ] **Step 2:** Run; fails.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run tests; pass. Play Mode: load a save, screenshot the HUD; the bar must not overlap the tool status line, interaction prompt, survival bars or weather line (Review Focus 4). Move it up if it does, and note the ruling.

### Task 4: The inventory grid and selected-item panel

**Files:**
- Modify: `Assets/Scripts/UI/InventoryScreen.cs` (left side: grid; right side: Carrying, selected item, Wearing, Craft and Build; bottom: the editable strip)
- Create: `Assets/Scripts/UI/GridItemDrag.cs` (a square's drag source: carries the item id; draws a ghost icon under the pointer)
- Test: `Assets/Tests/EditMode/QuickKeyTests.cs`

**Interfaces:**
- Consumes: Tasks 1, 2.
- Produces:
  - `InventoryGridRules` in `HotkeyRules.cs` file's Economy assembly: `public const int GridColumns = 8;` `public static (int row, int col) Cell(int index)`.
  - `InventoryScreen`: `string selectedId` kept across refreshes; cleared (panel shows "Choose an item") when the selected item is no longer carried.
  - The list-row action code (`AddRow`'s stepper, Drop, action button choice, queue row, info line, `Relabel`) moves into `BuildSelectedPanel(ItemDefinition item, int quantity, bool equipped, bool atFire, PlayerController player)`, behaviour unchanged; plus a main-use button labelled `MainUseLabel(item)`: "Equip"/"Put away"/"Eat"/"Drink"/"Wear"/"Take off"/"Sleep here", none for carried-only items.
  - Squares: 104 px, icon, count (size 30, bottom right), equipped/worn tint; click selects; double-click does the main use; `GridItemDrag` on each square whose item `CanHold`.
  - The old "Key" row button and its `CycleHotkey` go; `PollHotkeyAssign` now reads the item under the pointer from the grid squares.

- [ ] **Step 1: Failing tests**
```csharp
[Test] public void TheGridIsEightWide() {
    Assert.That(InventoryGridRules.GridColumns, Is.EqualTo(8));
    Assert.That(InventoryGridRules.Cell(0), Is.EqualTo((0, 0)));
    Assert.That(InventoryGridRules.Cell(9), Is.EqualTo((1, 1)));
}
[Test] public void EveryRowActionLivesOnInTheSelectedPanel() {
    string src = SourceText("Scripts/UI/InventoryScreen.cs");
    foreach (string a in new[] { "\"Drop\"", "\"Split\"", "\"Refill\"", "\"Salt\"", "\"Cancel\"", "QuantityStepper.Create(", "FreshnessOfPack(", "SeedAgeOfPack(", "FoodDetail(" })
        Assert.That(src, Does.Contain(a), a);
    Assert.That(src, Does.Contain("BuildSelectedPanel("));
    Assert.That(src, Does.Contain("QuickKeyStrip.Create("), "the editable strip along the bottom");
    Assert.That(src, Does.Contain("InventoryGridRules.GridColumns"));
    Assert.That(src, Does.Contain("Choose an item"), "a selection that is gone clears the panel"); // Review Focus 5
    Assert.That(src, Does.Not.Contain("CycleHotkey("), "the old Key button is gone");
}
```
- [ ] **Step 2:** Run; fails.
- [ ] **Step 3:** Implement. Keep `TypingInRows`/`refreshPending` working for the stepper (now inside the panel).
- [ ] **Step 4:** Run `QuickKeyTests` and the screen's existing tests (search the test folder for `InventoryScreen` and run those classes). Fix any that assert the old row layout, with a ruling. Play Mode: open the inventory, select items of each kind (tool, food, water, raw meat at a fire, logs with the Axe, lamp oil with a lantern, a hide with salt), check each button; drag a tool and a food onto the strip; press the keys in play.

### Task 5: Docs and the full suite
**Files:**
- Modify: `05_Documentation/Systems/Inventory_System.md` (an "As built 2026-12-22: grid and quick-key bar" section), `Journal_KnowHow_Text.md` only if an entry names the Key button (search; update word for word with KnowHowRules if so).
- [ ] Run the full EditMode suite. Expected: everything passes except the known AiModelInboxTests OneDrive lock. **Stop for Mike's playtest.**
