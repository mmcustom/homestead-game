using System.IO;
using NUnit.Framework;
using UnityEngine;

// Terrain digging, Task 8 (2026-12-24; Mike: "do both"): the Shovel digs Dirt out of plain open ground too, a Dirt every few blows and now and then a Stone
// with it, wherever nothing else is the Shovel's work (a site, an Outhouse pit, a stump, a bank or the shallows).
public class GroundDirtTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void OpenGroundOnlyWhereNothingElseIs()
    {
        Assert.That(DirtRules.IsOpenGround(true, false, 5f, false), Is.True);
        Assert.That(DirtRules.IsOpenGround(false, false, 5f, false), Is.False, "not the terrain (a building, a pile, the dirt ring)");
        Assert.That(DirtRules.IsOpenGround(true, true, 5f, false), Is.False, "a bank or the water: Clay and Sand");
        Assert.That(DirtRules.IsOpenGround(true, false, 1f, false), Is.False, "right by something built");
        Assert.That(DirtRules.IsOpenGround(true, false, 5f, true), Is.False, "in a dug cellar's hole");
        Assert.That(DirtRules.IsOpenGround(true, false, DirtRules.PileClearMetres, false), Is.True, "at the edge of the clearance");
    }

    [Test]
    public void OneDirtInEightBringsAStone()
    {
        Assert.That(DirtRules.GroundBlowsPerDirt, Is.EqualTo(4));
        Assert.That(DirtRules.StoneOneIn, Is.EqualTo(8));
        foreach (int seed in new[] { 0, 7919, 123456 })
        {
            int stones = 0;
            for (int count = 1; count <= 800; count++)
                if (DirtRules.StoneWith(count, seed))
                    stones++;
            Assert.That(stones, Is.InRange(85, 115), $"seed {seed}");
        }
        Assert.That(DirtRules.StoneWith(17, 3), Is.EqualTo(DirtRules.StoneWith(17, 3)), "the same every time");
    }

    [Test]
    public void ExistingShovelTargetsComeFirst()
    {
        string axe = SourceText("Scripts/Player/AxeTool.cs");
        int start = axe.IndexOf("void UpdateDigging(bool pick)", System.StringComparison.Ordinal);
        int end = axe.IndexOf("\n    }\n", start, System.StringComparison.Ordinal);
        string body = axe.Substring(start, end - start);
        int bank = body.IndexOf("bank = PotteryRules.CanDig(dig);", System.StringComparison.Ordinal);
        int ground = body.IndexOf("DirtRules.IsOpenGround(", System.StringComparison.Ordinal);
        Assert.That(bank, Is.GreaterThan(0));
        Assert.That(ground, Is.GreaterThan(bank), "open ground is asked about only after the site, pit, stump and bank checks");
        Assert.That(body, Does.Contain("DigGround(point)"));
        Assert.That(axe, Does.Contain("ToolRules.BlowsNeeded(DirtRules.GroundBlowsPerDirt"), "the iron Shovel's factor applies");
        Assert.That(axe, Does.Contain("DirtRules.StoneWith("));
    }
}
