using System;
using NUnit.Framework;

// Dug ponds (2026-12-29): the "Digging a Pond" Know-how page, unlocked the first time a dug pond holds water.
public class DugPondKnowHowTests
{
    [Test]
    public void KnowHowTellsDiggingAPond()
    {
        Assert.That(KnowHowRules.TryGet("dug_pond", out KnowHowRules.Entry entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Digging a Pond"));
        foreach (string words in new[] { "3 m across", "half a metre", "dry right up", "boil it", "No fish live in a dug pond yet." })
            StringAssert.Contains(words, entry.body);
    }

    [Test]
    public void AFilledPondUnlocksIt()
    {
        var what = (KnowHowRules.Happening)Enum.Parse(typeof(KnowHowRules.Happening), "PondFilled");
        Assert.That(KnowHowRules.ForHappening(what), Does.Contain("dug_pond"));
    }
}
