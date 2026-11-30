// Forest Environment F4 (Forest_Environment.md, Mike 2026-11-30): mountains on the horizon. One range to the north, about 2 km off and hazy,
// with wooded foothills running from the property's edge out to it, so the land doesn't just end. Snow follows the seasons: on the peaks
// all year, down the slopes in Winter or under snow on the ground. Pure and engine-free (seasons are 0 Spring, 1 Summer, 2 Fall, 3 Winter)
// so edit-mode tests cover it; HorizonSeasons applies it and HorizonBuilder builds the scenery.
public static class HorizonRules
{
    // The mountains' three looks: 0 full Winter snow (the pack's own textures), 1 snow down to the middle slopes, 2 snow only on the peaks.
    public const int FullSnow = 0, MidSnow = 1, PeaksOnly = 2;

    // Where the snow line sits on each look, as a share of a mountain's height (snow above it stays, snow below it goes).
    public const float MidSnowLine = 0.45f, PeaksSnowLine = 0.72f;

    // Ground snow (SeasonalGround) above this puts the full snow back, whatever the season.
    public const float SnowOnGround = 0.3f;

    // How far the main camera has to see to take in the range (metres).
    public const float FarClip = 4500f;

    public static int SnowLook(int season, float progress, float groundSnow)
    {
        if (groundSnow > SnowOnGround || season == 3)
            return FullSnow;
        if ((season == 2 && progress > 0.6f) || (season == 0 && progress < 0.4f))
            return MidSnow;
        return PeaksOnly;
    }

    // The foothills' forest tint through the year (r, g, b), before snow: fresh green in Spring, deep green in Summer, rust and gold in Fall
    // (turning over its first half), grey-brown and bare in Winter. Snow on the ground pales it toward snowy woods.
    public static (float r, float g, float b) FoothillTint(int season, float progress, float groundSnow)
    {
        (float r, float g, float b) spring = (0.30f, 0.40f, 0.18f), summer = (0.20f, 0.30f, 0.13f), fall = (0.46f, 0.30f, 0.12f),
                                    winter = (0.33f, 0.29f, 0.25f), snowy = (0.70f, 0.72f, 0.76f);
        (float r, float g, float b) tint;
        switch (season)
        {
            case 0: tint = Lerp(winter, spring, Smooth(progress / 0.5f)); break;
            case 1: tint = Lerp(spring, summer, Smooth(progress / 0.3f)); break;
            case 2: tint = progress < 0.75f ? Lerp(summer, fall, Smooth(progress / 0.4f)) : Lerp(fall, winter, Smooth((progress - 0.75f) / 0.25f)); break;
            default: tint = winter; break;
        }
        float s = groundSnow < 0f ? 0f : groundSnow > 1f ? 1f : groundSnow;
        return Lerp(tint, snowy, s * 0.65f);
    }

    static float Smooth(float t)
    {
        t = t < 0f ? 0f : t > 1f ? 1f : t;
        return t * t * (3f - 2f * t);
    }

    static (float r, float g, float b) Lerp((float r, float g, float b) a, (float r, float g, float b) b, float t) =>
        (a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
}
