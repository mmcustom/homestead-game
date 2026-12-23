using System.IO;
using NUnit.Framework;
using UnityEngine;

// Mike's fruit tree and berry bush models (Art_Checklist.md 1A): the Old Apple Tree and the berry patches show his bare model while there is nothing to
// pick, and the fruited one while there is. One bare bush serves both raspberries and blackberries (Mike, 2026-12-07).
public class ForageArtTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void EachPatchHasItsBareAndFruitedLook()
    {
        Assert.That(ForageArtRules.BareArtId("wild_apples"), Is.EqualTo("forage_appletree_bare"));
        Assert.That(ForageArtRules.RipeArtId("wild_apples"), Is.EqualTo("forage_appletree_fruit"));
        Assert.That(ForageArtRules.BareArtId("raspberries"), Is.EqualTo("forage_berrybush_bare"));
        Assert.That(ForageArtRules.RipeArtId("raspberries"), Is.EqualTo("forage_raspberry_fruit"));
        Assert.That(ForageArtRules.BareArtId("blackberries"), Is.EqualTo("forage_berrybush_bare"));
        Assert.That(ForageArtRules.RipeArtId("blackberries"), Is.EqualTo("forage_blackberry_fruit"));
    }

    [Test]
    public void OthersKeepTheirLook()
    {
        Assert.That(ForageArtRules.BareArtId("pawpaw"), Is.Null);
        Assert.That(ForageArtRules.RipeArtId("pawpaw"), Is.Null);
        Assert.That(ForageArtRules.BareArtId(null), Is.Null);
    }

    [Test]
    public void ThePatchSwapsBetweenThem()
    {
        string node = SourceText("Scripts/Foraging/ForageNode.cs");
        Assert.That(node, Does.Contain("ForageArtRules.BareArtId(species.itemId)"));
        Assert.That(node, Does.Contain("ForageArtRules.RipeArtId(species.itemId)"));
        Assert.That(node, Does.Contain("bareArt.SetActive(!show)"));
    }
}
