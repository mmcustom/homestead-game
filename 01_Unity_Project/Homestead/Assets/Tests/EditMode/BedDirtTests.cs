using System.IO;
using NUnit.Framework;
using UnityEngine;

// Terrain digging, Task 9 (2026-12-24; Mike: Dirt "can be used ... adding topsoil to garden beds"): a Raised Bed's frame is filled with Dirt the homesteader
// carries (4, one a quarter of the fill), and a worn bed takes a top-up of 2 Dirt, giving back one crop's wear. Fertilizer and Rabbit Manure still come first.
public class BedDirtTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void FourDirtFillABed()
    {
        Assert.That(GardenRules.RaisedBedDirt, Is.EqualTo(4));
        int total = 0;
        float progress = 0f;
        for (int i = 0; i < 10; i++)
        {
            float next = i == 9 ? 1f : progress + 0.1f;
            total += GardenRules.RaisedDirtDue(progress, next);
            progress = next;
        }
        Assert.That(total, Is.EqualTo(4));
        Assert.That(GardenRules.RaisedDirtDue(0f, 0.1f), Is.EqualTo(1), "the first blow takes the first Dirt");
        Assert.That(GardenRules.RaisedDirtDue(1f, 1f), Is.EqualTo(0), "a filled bed is never asked");
        Assert.That(GardenRules.RaisedDirtDue(0.5f, 1f), Is.EqualTo(2));
        Assert.That(GardenRules.RaisedDirtDue(0.25f, 0.25f), Is.EqualTo(0));
    }

    [Test]
    public void TopUpGivesBackOneCrop()
    {
        Assert.That(GardenRules.TopUpDirt, Is.EqualTo(2));
        Assert.That(GardenRules.AfterTopUp(1f), Is.EqualTo(1f - GardenRules.SpentPerCrop).Within(1e-5f));
        Assert.That(GardenRules.AfterTopUp(0.1f), Is.GreaterThanOrEqualTo(0f));
        Assert.That(GardenRules.RaisedNeedsDirt, Does.Contain("Dirt").And.Contain("Shovel"));
    }

    [Test]
    public void FertilizerStillComesFirst()
    {
        string beds = SourceText("Scripts/World/GardenBeds.cs");
        int start = beds.IndexOf("public static void Interact(WoodPileState s, Transform view)", System.StringComparison.Ordinal);
        int end = beds.IndexOf("\n    }\n", start, System.StringComparison.Ordinal);
        string interact = beds.Substring(start, end - start);
        int fertilize = interact.IndexOf("CanFertilize(s)", System.StringComparison.Ordinal), topUp = interact.IndexOf("CanTopUp(s)", System.StringComparison.Ordinal);
        Assert.That(fertilize, Is.GreaterThan(0));
        Assert.That(topUp, Is.GreaterThan(fertilize), "the top-up is E's last choice, after Fertilizer and Manure");
        Assert.That(beds, Does.Contain("GardenRules.TopUpDirt"));
    }

    [Test]
    public void TheRaisedBedTakesItsDirtAsItIsFilled()
    {
        string axe = SourceText("Scripts/Player/AxeTool.cs");
        Assert.That(axe, Does.Contain("GardenRules.RaisedDirtDue("));
        Assert.That(axe, Does.Contain("GardenRules.RaisedNeedsDirt"));
        Assert.That(GardenRules.Help, Does.Contain("Dirt"), "the Build tab's help names the Dirt");
    }
}
