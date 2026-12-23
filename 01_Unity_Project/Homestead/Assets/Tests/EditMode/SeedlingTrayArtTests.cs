using System.IO;
using NUnit.Framework;
using UnityEngine;

// Mike's seedling trays (Art_Checklist.md 1D, brought in 2026-12-23): a sown bench shows three trays of soil while the seedlings come on (their shoots drawn
// in them as before), and his ready tray, seedlings up, once they are ready to take up. Dead seedlings stay in the soil trays, brown.
public class SeedlingTrayArtTests
{
    [Test]
    public void ReadyTraysShowTheSeedlingsAndTheRestShowSoil()
    {
        Assert.That(GlassHouseRules.TrayArtId(true, false), Is.EqualTo("prop_seedling_tray_ready"));
        Assert.That(GlassHouseRules.TrayArtId(false, false), Is.EqualTo("prop_seedling_tray_soil"));
        Assert.That(GlassHouseRules.TrayArtId(true, true), Is.EqualTo("prop_seedling_tray_soil"));
        Assert.That(GlassHouseRules.TraysPerBench, Is.EqualTo(3));
    }

    [Test]
    public void TheBenchDrawsThem()
    {
        string benches = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/World/GreenhouseBenches.cs")).Replace("\r\n", "\n");
        Assert.That(benches, Does.Contain("GlassHouseRules.TrayArtId(Ready(state), Dead(state))"));
    }
}
