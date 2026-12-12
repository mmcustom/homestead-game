using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

// Mike, 2026-12-07: F6 (skip to the next season) starved his rabbits - weeks went by with nobody filling the feeders. The debug time skips (F5, Shift+F5, F6, F8)
// now keep every coop, goat shed and rabbitry fed and watered through the hours they skip (LivestockManager.KeepFedThrough); normal play is unchanged.
public class DebugSkipFeedsLivestockTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void EverySkipKeyKeepsTheAnimalsFed()
    {
        string keys = SourceText("Scripts/Debug/TimeDebugControls.cs");
        Assert.That(Regex.Matches(keys, @"time\.DebugSkip(Days|ToSeason)\(").Count, Is.EqualTo(3), "F5, F6 and F8");
        Assert.That(Regex.Matches(keys, @"LivestockManager\.Instance\.KeepFedThrough\(time\.TotalHours\)").Count, Is.EqualTo(3), "after each skip");
    }

    [Test]
    public void TheSkippedHoursRunWithFullFeedersAndWater()
    {
        string stock = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(stock, Does.Contain("if (lastHour <= keepFedThrough)\n                DebugTopUp();"));
        Assert.That(stock, Does.Contain("coop.soilMoisture = ChickenRules.FeederCapKg;"));
        Assert.That(stock, Does.Contain("pile.soilMoisture = GoatRules.RackCapKg;"));
        Assert.That(stock, Does.Contain("pile.leachHours = RabbitRules.FeederCapKg;"));
    }
}
