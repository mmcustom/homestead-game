using System.Collections.Generic;
using System.Linq;

// One item in one store on the property, for the Inventory screen's Stored view (Mike, 2026-12-23): WoodManager.StoreEntries lists them.
public struct StoreEntry
{
    public string store;     // the store's name as the game shows it ("Pole Barn", "Root Cellar")
    public float distance;   // metres from the player, so the nearest store is listed first
    public string itemId;
    public int count;
}

// The Stored view's rows: one per item, its total across every store, and where it is, nearest store first. Engine-free so tests cover it.
public static class StoreTotals
{
    public struct Row
    {
        public string itemId;
        public int total;
        public List<(string store, int count)> where;
    }

    public static List<Row> Rows(IEnumerable<StoreEntry> entries)
    {
        var rows = new List<Row>();
        if (entries == null)
            return rows;
        foreach (IGrouping<string, StoreEntry> item in entries.Where(e => e.count > 0 && !string.IsNullOrEmpty(e.itemId)).GroupBy(e => e.itemId))
        {
            List<StoreEntry> places = item.OrderBy(e => e.distance).ToList();
            rows.Add(new Row
            {
                itemId = item.Key,
                total = places.Sum(e => e.count),
                where = places.Select(e => (e.store, e.count)).ToList(),
            });
        }
        return rows;
    }

    // "Pole Barn 20, Root Cellar 6"
    public static string Where(Row row) => row.where == null ? "" : string.Join(", ", row.where.Select(w => $"{w.store} {w.count}"));

    // The Find box: blank shows everything; otherwise a case-insensitive part of the name.
    public static bool Matches(string displayName, string find)
    {
        if (string.IsNullOrWhiteSpace(find))
            return true;
        return (displayName ?? "").IndexOf(find.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
