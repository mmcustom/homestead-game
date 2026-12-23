using System.IO;
using NUnit.Framework;
using UnityEngine;

// Mike's new sounds (Art_Checklist.md section 2, brought in 2026-12-23): chicks peep, a hen sings her egg song as she lays, goats bleat, the wild turkey
// gobbles and yelps among its calls, and the Impact Driver and Circular Saw have their own sound instead of the axe's chop.
public class NewSoundsTests
{
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void AHenSingsWhenAnEggIsLaidButNotOverACatchUp()
    {
        Assert.That(AnimalSoundRules.SingsEggSong(2, 3, false), Is.True);
        Assert.That(AnimalSoundRules.SingsEggSong(3, 3, false), Is.False, "no new egg");
        Assert.That(AnimalSoundRules.SingsEggSong(2, 3, true), Is.False, "not at night");
        Assert.That(AnimalSoundRules.SingsEggSong(0, 9, false), Is.False, "a load or a time skip, not a hen laying");
        Assert.That(AnimalSoundRules.SingsEggSong(5, 0, false), Is.False, "collected");
    }

    [Test]
    public void ChicksPeepOftenAndGoatsBleatNowAndThen()
    {
        Assert.That(AnimalSoundRules.NextPeep(0f), Is.EqualTo(6f).Within(0.01f));
        Assert.That(AnimalSoundRules.NextPeep(1f), Is.EqualTo(20f).Within(0.01f));
        Assert.That(AnimalSoundRules.NextBleat(0f), Is.EqualTo(20f).Within(0.01f));
        Assert.That(AnimalSoundRules.NextBleat(1f), Is.EqualTo(70f).Within(0.01f));
    }

    [Test]
    public void TheCoopTheHerdAndTheToolsPlayThem()
    {
        string flock = Source("Scripts/World/CoopFlock.cs");
        Assert.That(flock, Does.Contain("AnimalVoices.Clips(\"chick_peep\")"));
        Assert.That(flock, Does.Contain("AnimalVoices.Clips(\"hen_egg_song\")"));
        Assert.That(flock, Does.Contain("AnimalSoundRules.SingsEggSong("));
        Assert.That(Source("Scripts/World/GoatHerd.cs"), Does.Contain("AnimalVoices.Clips(\"goat_bleat\")"));
        string axe = Source("Scripts/Player/AxeTool.cs");
        Assert.That(axe, Does.Contain("audio.PlayDriver(at)"));
        Assert.That(axe, Does.Contain("audio.PlayCircularSaw(at)"));
        Assert.That(File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Asset_Credits.md")), Does.Contain("freesound.org/s/826677"));
    }
}
