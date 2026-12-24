using System.Text;

// A simpler New Game (docs/superpowers/specs/2026-12-23-new-game-setup-design.md; Mike, 2026-12-23): the homesteader's name, typed on the first
// New Game screen with Male or Female. Engine-free so tests cover it; HomesteaderManager keeps the name and saves it.
public static class HomesteaderRules
{
    public const int MaxLength = 24;
    public const string DefaultName = "Homesteader";
    public const int NewGameTone = 2; // Medium skin; changeable later in the pause menu's Arms panel

    // Trimmed, inner whitespace collapsed, control characters and the rich-text brackets removed, cut to 24; nothing left is the default.
    public static string Clean(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return DefaultName;
        var sb = new StringBuilder(raw.Length);
        bool space = false;
        foreach (char c in raw)
        {
            if (c == '<' || c == '>')
                continue;
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                space = sb.Length > 0;
                continue;
            }
            if (space)
            {
                sb.Append(' ');
                space = false;
            }
            sb.Append(c);
        }
        string name = sb.ToString();
        if (name.Length > MaxLength)
            name = name.Substring(0, MaxLength).TrimEnd();
        return name.Length == 0 ? DefaultName : name;
    }

    public static bool IsDefault(string name) => string.IsNullOrEmpty(name) || name == DefaultName;

    // The journal screen's heading: "Mike's Field Journal", "James' Field Journal", or just "Field Journal" for the default name.
    public static string JournalTitle(string name)
    {
        if (IsDefault(name))
            return "Field Journal";
        bool endsInS = name.EndsWith("s") || name.EndsWith("S");
        return name + (endsInS ? "'" : "'s") + " Field Journal";
    }

    // The slot list's Name column: "Slot 3 · Mike", or the slot name alone for a save with no name (or the default).
    public static string SlotLabel(string slotName, string homesteader) =>
        IsDefault(homesteader) ? slotName : slotName + " \u00b7 " + homesteader;

    public static HandsLook NewGameLook(ArmsKind arms) => HandsLookRules.Clamp(new HandsLook { arms = arms, tone = NewGameTone });
}
