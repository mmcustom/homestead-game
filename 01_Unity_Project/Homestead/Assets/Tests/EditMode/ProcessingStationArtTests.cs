using System.IO;
using NUnit.Framework;
using UnityEngine;

// Mike's Processing Station model (Art_Checklist.md 1C, brought in 2026-12-23), split into its cone on a post, scald pot on a fire ring and plucking table:
// the water fills his pot between its floor and its rim, the bird and the plucked chicken lie on his table, and the drum plucker stands clear past its end.
public class ProcessingStationArtTests
{
    static string Station => File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/World/ProcessingStation.cs")).Replace("\r\n", "\n");

    [Test]
    public void TheWaterFillsThePotFromItsFloorToItsRim()
    {
        Assert.That(Station, Does.Contain("PotFloor = 0.47f, PotRim = 0.62f"));
        Assert.That(Station, Does.Contain("Mathf.Lerp(PotFloor, PotRim, full)"));
    }

    [Test]
    public void TheTableWorkSitsOnHisTable()
    {
        Assert.That(Station, Does.Contain("TableX = 0.7f"));
        Assert.That(Station, Does.Contain("TableAt = new Vector3(TableX, 0.875f, 0f)"));
        Assert.That(Station, Does.Contain("PluckerAt = new Vector3(1.6f, 0f, 0.05f)"));
    }
}
