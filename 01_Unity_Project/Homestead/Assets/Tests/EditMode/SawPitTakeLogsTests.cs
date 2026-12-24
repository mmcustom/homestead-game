using System.IO;
using NUnit.Framework;
using UnityEngine;

// Mike, 2026-12-24: "i don't know how to take the peeled logs off the saw pit". With nothing stacked beside the pit to take, E takes the Logs on it back to
// the pack, the Peeled Logs first, as many as fit. SawPitRules is pure (Homestead.Economy); the key itself is in PlacedStructure, checked by its source.
public class SawPitTakeLogsTests
{
    [Test]
    public void WithNothingStackedEOffersTheLogsOnThePit()
    {
        Assert.That(SawPitRules.ActionE(0, 0, 0, 6), Is.EqualTo("Take the 6 Peeled Logs"));
        Assert.That(SawPitRules.ActionE(0, 0, 4, 0), Is.EqualTo("Take the 4 Logs"));
        Assert.That(SawPitRules.ActionE(0, 0, 1, 2), Is.EqualTo("Take the 3 Logs (2 peeled)"));
        Assert.That(SawPitRules.ActionE(0, 0, 1, 0), Is.EqualTo("Take the Log"));
        Assert.That(SawPitRules.ActionE(0, 0, 0, 0), Is.Null, "an empty pit has nothing for E");
    }

    [Test]
    public void LumberAndTanbarkStillComeFirst()
    {
        Assert.That(SawPitRules.ActionE(3, 0, 2, 2), Is.EqualTo("Take the Lumber"));
        Assert.That(SawPitRules.ActionE(0, 2, 2, 2), Is.EqualTo("Take the Tanbark"));
        Assert.That(SawPitRules.ActionE(0, 2), Is.EqualTo("Take the Tanbark"), "the old two-number form is unchanged");
    }

    [Test]
    public void TheMessageSaysWhatCameOff()
    {
        Assert.That(SawPitRules.TookLogs(6, 0), Is.EqualTo("Took 6 Logs off the pit."));
        Assert.That(SawPitRules.TookLogs(1, 0), Is.EqualTo("Took 1 Log off the pit."));
        Assert.That(SawPitRules.TookLogs(2, 4), Is.EqualTo("Took 2 Logs off the pit (4 left on it, no room)."));
        Assert.That(SawPitRules.TookLogs(0, 6), Is.EqualTo("Too heavy - no room to carry the Logs"));
    }

    [Test]
    public void EAtThePitTakesThePeeledLogsFirst()
    {
        string src = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/World/PlacedStructure.cs"));
        int at = src.IndexOf("void SawPitInteract()");
        string body = src.Substring(at, src.IndexOf("void SawPitSecondary()", at) - at);
        Assert.That(body, Does.Contain("SawPitTakeLogs()"), "with no Lumber or Tanbark, E takes the Logs");
        int take = src.IndexOf("void SawPitTakeLogs()");
        Assert.That(take, Is.GreaterThan(0));
        string t = src.Substring(take, 1400);
        Assert.That(t.IndexOf("SawPitRules.PeeledLogId"), Is.LessThan(t.IndexOf("SawPitRules.LogsId")), "Peeled Logs first");
        Assert.That(src, Does.Contain("SawPitRules.ActionE(state.Count(SawPitRules.LumberId), state.Count(SawPitRules.TanbarkId), state.Count(SawPitRules.LogsId), state.Count(SawPitRules.PeeledLogId))"));
    }
}
