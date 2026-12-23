using System.IO;
using NUnit.Framework;
using UnityEngine;

// The hide laced in the Hide Frame looks like the animal it came from (Mike, 2026-12-05: an empty frame plus separate hide pictures per animal): the fresh
// hide with its hair while it is scraped, rawhide while it dries and is worked, and the soft white hide once brain-tanned. Furs stay as they are drawn.
public class HideFrameArtTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void EachAnimalAndStageHasItsPicture()
    {
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Deer, HideFrameRules.Phase.Scraping, "deer_hide"), Is.EqualTo("hide_deer_fresh"));
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Deer, HideFrameRules.Phase.Drying, "rawhide"), Is.EqualTo("hide_deer_rawhide"));
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Deer, HideFrameRules.Phase.Softening, "rawhide"), Is.EqualTo("hide_deer_rawhide"));
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Deer, HideFrameRules.Phase.Done, HideFrameRules.RawhideId), Is.EqualTo("hide_deer_rawhide"));
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Deer, HideFrameRules.Phase.Done, HideFrameRules.SoftHideId), Is.EqualTo("hide_deer_buckskin"));
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Goat, HideFrameRules.Phase.Scraping, "goat_hide"), Is.EqualTo("hide_goat_fresh"));
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Goat, HideFrameRules.Phase.Done, HideFrameRules.GoatRawhideId), Is.EqualTo("hide_goat_rawhide"));
    }

    [Test]
    public void FursShowTheirOwnPicturesSideBySide()
    {
        // A bundle of up to four small furs: rabbit, squirrel, fox, then round again. Hair on until they are worked soft.
        Assert.That(HideFrameRules.FurArtId(HideFrameRules.Phase.Scraping, "small_furs", 0), Is.EqualTo("furs_fresh_1"));
        Assert.That(HideFrameRules.FurArtId(HideFrameRules.Phase.Scraping, "small_furs", 2), Is.EqualTo("furs_fresh_3"));
        Assert.That(HideFrameRules.FurArtId(HideFrameRules.Phase.Scraping, "small_furs", 3), Is.EqualTo("furs_fresh_1"));
        Assert.That(HideFrameRules.FurArtId(HideFrameRules.Phase.Drying, HideFrameRules.DriedFursId, 1), Is.EqualTo("furs_fresh_2"));
        Assert.That(HideFrameRules.FurArtId(HideFrameRules.Phase.Softening, HideFrameRules.DriedFursId, 0), Is.EqualTo("furs_fresh_1"));
        Assert.That(HideFrameRules.FurArtId(HideFrameRules.Phase.Done, HideFrameRules.SoftFursId, 1), Is.EqualTo("furs_soft_2"));
        Assert.That(HideFrameRules.FurArtId(HideFrameRules.Phase.Empty, null, 0), Is.Null);
        Assert.That(SourceText("Scripts/World/PlacedStructure.cs"), Does.Contain("HideFrameRules.FurArtId(phase, outputId, i)"));
    }

    [Test]
    public void FursAndAnEmptyFrameHaveNone()
    {
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Furs, HideFrameRules.Phase.Scraping, "small_furs"), Is.Null);
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.None, HideFrameRules.Phase.Empty, null), Is.Null);
        Assert.That(HideFrameRules.HideArtId(HideFrameRules.Kind.Deer, HideFrameRules.Phase.Empty, null), Is.Null);
    }

    [Test]
    public void TheFrameDrawsThePicture()
    {
        string ps = SourceText("Scripts/World/PlacedStructure.cs");
        Assert.That(ps, Does.Contain("HideFrameRules.HideArtId(kind, phase, outputId)"));
        Assert.That(ps, Does.Contain("Resources.Load<Material>(\"Art/\" + hideArt)"));
        Assert.That(ps, Does.Contain("PrimitiveType.Quad"));
    }
}
