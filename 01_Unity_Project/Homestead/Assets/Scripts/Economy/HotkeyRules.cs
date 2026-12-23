// The quick keys (Mike, 2026-12-22): ten keys, 1-9 then 0, each holding a Tool that goes in hand, or a food or water. Pure: what a key may hold,
// what pressing it does, and how its square on the HUD bar and the inventory strip looks.
public enum KeyPress { Empty, NotCarried, Equip, PutAway, Consume }
public enum KeyLook { Empty, Dim, Normal, Equipped }

public static class HotkeyRules
{
    public static bool CanHold(bool isTool, bool carriedOnly, bool isFood) => (isTool && !carriedOnly) || isFood;

    public static KeyPress OnPress(bool assigned, bool carried, bool isTool, bool equipped)
    {
        if (!assigned)
            return KeyPress.Empty;
        if (!carried)
            return KeyPress.NotCarried;
        if (!isTool)
            return KeyPress.Consume;
        return equipped ? KeyPress.PutAway : KeyPress.Equip;
    }

    public static KeyLook Look(bool assigned, bool carried, bool equipped) =>
        !assigned ? KeyLook.Empty : !carried ? KeyLook.Dim : equipped ? KeyLook.Equipped : KeyLook.Normal;

    public static string CountText(int carried) => carried > 1 ? carried.ToString() : "";

    public static string EmptyFlash(string keyLabel) => $"Nothing on key {keyLabel}.";
    public static string NotCarriedFlash(string name) => $"Not carrying the {name}.";
}

// The inventory screen's grid (2026-12-22): squares in rows of eight.
public static class InventoryGridRules
{
    public const int GridColumns = 8;
    public static (int row, int col) Cell(int index) => (index / GridColumns, index % GridColumns);
}
