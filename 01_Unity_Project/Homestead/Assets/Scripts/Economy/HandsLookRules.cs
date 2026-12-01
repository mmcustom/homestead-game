// New hands H2a (Mike, 2026-11-30): the player's arms, chosen at New Game and changeable any time in the pause menu (looks only, saved with the game).
// Male or female arms from the VR Hands and FP Arms Pack, each in three skin tones (the pack's colour variants 1 to 3, light to dark).
// Pure and engine-free; HandsLookManager keeps the choice and PlayerHands shows it.
public enum ArmsKind { Male, Female }

public struct HandsLook
{
    public ArmsKind arms;
    public int tone;   // 1 light, 2 medium, 3 dark
}

public static class HandsLookRules
{
    public const int Tones = 3;
    public static readonly string[] ToneNames = { "Light", "Medium", "Dark" };

    public static HandsLook Default => new HandsLook { arms = ArmsKind.Male, tone = 1 };

    public static HandsLook Clamp(HandsLook look)
    {
        if (look.arms != ArmsKind.Male && look.arms != ArmsKind.Female)
            look.arms = ArmsKind.Male;
        if (look.tone < 1 || look.tone > Tones)
            look.tone = 1;
        return look;
    }

    public static string Sex(ArmsKind arms) => arms == ArmsKind.Female ? "female" : "male";

    // The hands prefabs (ArtSwap's swap point) for each kind of arm: relaxed and gripping. The male ones keep the original names.
    public static string IdlePrefab(ArmsKind arms) => arms == ArmsKind.Female ? "hands_player_female" : "hands_player";
    public static string GripPrefab(ArmsKind arms) => arms == ArmsKind.Female ? "hands_player_female_grip" : "hands_player_grip";

    // The skin material in Resources/Art for a look.
    public static string SkinMaterial(HandsLook look)
    {
        look = Clamp(look);
        return "hands_arm_" + Sex(look.arms) + "_skin_0" + look.tone;
    }

    public static string Describe(HandsLook look)
    {
        look = Clamp(look);
        return (look.arms == ArmsKind.Female ? "Female" : "Male") + ", " + ToneNames[look.tone - 1].ToLowerInvariant() + " skin";
    }
}
