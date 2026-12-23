// When the coop's chicks peep, a hen sings her egg song and the goats bleat (Mike's sounds, 2026-12-23; the clips in Resources/Audio/Animals, credited in
// Asset_Credits.md). AnimalVoices plays them. Pure, so edit-mode tests cover it.
public static class AnimalSoundRules
{
    // A hen sings when the coop's eggs go up by one or two in daylight: a larger jump is the game catching up (a load, a time skip), not a hen laying.
    public const int MaxEggJump = 2;

    public static bool SingsEggSong(int eggsBefore, int eggsNow, bool night)
    {
        int laid = eggsNow - eggsBefore;
        return !night && laid > 0 && laid <= MaxEggJump;
    }

    // Seconds until the chicks peep again: often, they keep up a chatter.
    public static float NextPeep(float random01) => Lerp(6f, 20f, random01);

    // Seconds until a goat bleats again, by day.
    public static float NextBleat(float random01) => Lerp(20f, 70f, random01);

    static float Lerp(float a, float b, float t) => a + (b - a) * (t < 0f ? 0f : t > 1f ? 1f : t);
}
