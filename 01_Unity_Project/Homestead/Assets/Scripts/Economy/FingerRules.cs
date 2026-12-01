// New hands H1 (Mike, 2026-11-30, playtest 1): how far each finger closes for a tool whose grip isn't the plain fist round a handle. The new arms have a finger skeleton, so
// each finger is set between its relaxed pose (0, the pack's neutral_pose) and its wrapped pose (1, sword_holding_pose) instead of a hand mesh made for each tool.
// Pure and engine-free; PlayerHands turns the bones.
public static class FingerRules
{
    public const int Thumb = 0, Index = 1, Middle = 2, Ring = 3, Little = 4, Count = 5;

    // The finger bone names on the arm (each finger has _prox, _inter and _dist; the thumb the same).
    public static readonly string[] Names = { "thumb", "index", "middle", "ring", "little" };

    // The right hand's curl for a tool, thumb first; null for the plain grip (every finger wrapped).
    public static float[] RightCurl(string toolId)
    {
        switch (toolId)
        {
            case "flint_and_steel": return new[] { 0.6f, 0.8f, 1f, 1f, 1f };       // the steel in the fist, the flint pinched on top between thumb and first finger
            case "bolt_action_rifle": return new[] { 1f, 0.6f, 1f, 1f, 1f };       // the first finger crooked round the trigger (playtest 2: further in than 0.35)
            default: return null;
        }
    }

    // Both hands on the phone: fingers half-closed round its back edge, thumbs on the front.
    public static readonly float[] Phone = { 0.25f, 0.55f, 0.55f, 0.55f, 0.55f };

    // Which finger a bone belongs to (-1 for none, or for the metacarpal and tip bones, which stay as they are).
    public static int FingerOf(string boneName)
    {
        if (boneName == null || boneName.EndsWith("_bone") || boneName.EndsWith("_end"))
            return -1;
        for (int i = 0; i < Count; i++)
            if (boneName.StartsWith(Names[i] + "_"))
                return i;
        return -1;
    }
}
