# Request Board Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Board view on the Trading Post screen with 3-5 neighbours' requests that pay over market, filled from the pack and barns.

**Architecture:** Engine-free `RequestRules` (pool, eligibility, posting, pay, expiry; seeded `System.Random`) tested in EditMode; a
self-installing `RequestBoardManager` (saved in the player file) owns open requests, the seen-items set and the day tick; `TradingPostScreen`
gets a Board toggle that draws the list.

**Tech Stack:** Unity 6, C#, NUnit EditMode (game code by source asserts).

**Spec:** `docs/superpowers/specs/2026-12-23-request-board-design.md`

## Global Constraints

- Open requests: min 3, max 5; daily: expire, then post 1 if count < 3, or with 50% if count < 5. New game starts with 3.
- Pay multiplier 1.3-1.6; pay rounded to whole dollars; minimum $5. Deadline 3-7 days.
- Starter goods always eligible: firewood, logs, stone, branches, cordage (use the game's real item ids; verify in ItemDatabase).
- No two open requests with the same item. Names invented; eight of them.
- On-screen text: at most 3 lines per request row, font sizes 20+ like the store rows.
- New ledger category appended (never inserted): `Requests` income.

## Review Focus

1. A pool with fewer eligible templates than needed: post as many as possible, never duplicate, never throw (Task 1 test).
2. Fill with items split between pack and two barns: takes exactly the quantity, pack first (Task 2 source assert + Task 1 count rule).
3. Load a save made before the board: no section → a fresh board of 3 starter requests, not an empty board (Task 2 test).
4. A day skipped by sleeping several days: expiry uses the current day, not one step (Task 1 test: expire at day >= deadline).
5. Market price of 0 for an item (not sellable): template skipped, never a $0 request (Task 1 test).

---

### Task 0: Stored tab (do first)

**Files:** Create `Assets/Scripts/Economy/StoreTotals.cs`; Modify `Managers/WoodManager.cs` (`public static bool IsStore(PileKind k)`, the one list WoodPile.UsesTransferScreen now reads; `public int CountInStores(string itemId)`; `public List<WoodStack> TakeFromStores(string itemId, int count)` nearest the player first), `World/WoodPile.cs`, `UI/InventoryScreen.cs` (Pack | Stored tabs); Test `Assets/Tests/EditMode/StoredTabTests.cs`.

**Interfaces — Produces:** `public struct StoreEntry { public string store; public float distance; public string itemId; public int count; }`; `public static class StoreTotals { static List<Row> Rows(IEnumerable<StoreEntry> entries); struct Row { string itemId; int total; List<(string store,int count)> where; } static string Where(Row r); static bool Matches(string displayName, string find); }`.

- [ ] Tests: two stores holding the same item sum to one row; where is nearest first; two stores with the same name are listed separately ("Storage Bin 3, Storage Bin 2"); zero counts are left out; Where("Pole Barn 20, Root Cellar 6"); Matches is case-insensitive and empty matches all; source asserts: WoodPile's UsesTransferScreen uses `WoodManager.IsStore(state.kind)`; InventoryScreen has a "Stored" tab using `StoreTotals.Rows(`.
- [ ] RED, implement, GREEN.

### Task 1: RequestRules

**Files:** Create `Assets/Scripts/Economy/RequestRules.cs`; Test `Assets/Tests/EditMode/RequestBoardTests.cs`

**Interfaces — Produces:**
- `[Serializable] public class BoardRequest { public int id; public string itemId; public int count; public long payCents; public int postedDay; public int dueDay; public int neighbour; public int template; }`
- `public struct RequestTemplate { public string itemId; public int min, max; public string reason; }`
- `public static class RequestRules { const int MinOpen=3, MaxOpen=5, MinDays=3, MaxDays=7; const float MinMul=1.3f, MaxMul=1.6f; static readonly string[] Neighbours (8); static readonly string[] StarterItems; static readonly RequestTemplate[] Pool; static long Pay(long unitSellCents, int count, double mul); static bool Eligible(RequestTemplate t, ICollection<string> seen); static List<BoardRequest> Expire(List<BoardRequest> open, int today); static BoardRequest Post(System.Random rng, IList<BoardRequest> open, ICollection<string> seen, Func<string,long> unitSell, int today, ref int nextId); static int NewPostsToday(System.Random rng, int openCount); static string Line(BoardRequest r, Func<string,string> displayName); }`

- [ ] Step 1: tests: `Pay(100, 3, 1.5)` → 500 ($4.50 → min $5 → 500); `Pay(1000,4,1.3)` → 5200; Eligible for a starter item with empty seen → true; a non-starter item → false until in seen; Expire removes `dueDay <= today`... (due means last day: remove when today > dueDay); Post never repeats an open item and returns null when nothing eligible; Post skips items with unitSell 0; Post's dueDay-today in 3..7 and pay matches Pay range; NewPostsToday: count 2 → 1, count 5 → 0; neighbour index 0..7; 8 names distinct; every Pool item id exists in MarketCatalog with a sell price (pool is valid).
- [ ] Step 2: run, RED. Step 3: implement; Pool ≈ 20 templates over goods the game makes (eggs, milk, firewood, charcoal, potash, maple syrup, tanned hide, cordage, baskets, clay pots, honey if present, crops present in the catalog) with one reason line each. Step 4: GREEN.

### Task 2: RequestBoardManager

**Files:** Create `Assets/Scripts/Managers/RequestBoardManager.cs`; Modify `Economy/Ledger.cs` (append `Requests` income category, labels), (uses Task 0's `CountInStores` / `TakeFromStores`), `Managers/GameManager.cs` (reset); Test: `RequestBoardTests` source asserts.

**Interfaces — Produces:** `RequestBoardManager.Instance`, `IReadOnlyList<BoardRequest> Open`, `event Action Changed`, `int Have(string itemId)` (pack + barns), `bool Fill(int id, out string message)`, `void ResetForNewGame()`; ISaveable `"player"`/`"requests"` with `{ open, seen, nextId, seed, lastDay }`.

- [ ] Step 1: source asserts: save key; `ResetForNewGame()` called in GameManager.ResetManagers; Fill takes pack first then `TakeFromStores`; records `LedgerCategory.Requests`; the seen set grows from the inventory's change event; restore of a save without the section posts 3.
- [ ] Step 2: RED. Step 3: implement; day tick on `TimeManager.DayChanged` loops each missed day up to today. Step 4: GREEN, plus Ledger/market count tests updated with a ruling if they count categories.

### Task 3: Board view on the Trading Post screen

**Files:** Modify `Assets/Scripts/UI/TradingPostScreen.cs`; Test source asserts.

- [ ] Step 1: asserts: a "Board" toggle button; rows show `RequestRules.Line`; a `Fill` button calling `RequestBoardManager.Instance.Fill(`; the "Land for Sale" heading and its placeholder line.
- [ ] Step 2: RED. Step 3: implement (Board replaces both columns while on; row: two text lines + Fill at right; greyed Fill shows "You have n of m"). Step 4: GREEN.

### Task 4: Full suite, playtest hand-off

- [ ] Full EditMode suite; check the failed count equals the known OneDrive noise (18) since the failure list caps at 25.
- [ ] Report to Mike for a playtest; no commit until asked.
