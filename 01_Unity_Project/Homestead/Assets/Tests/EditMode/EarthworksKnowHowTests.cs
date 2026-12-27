using NUnit.Framework;

// Free digging and trenches (2026-12-27): the Dirt and Topsoil Know-how page tells how to dig down, heap up and lay and fill a trench.
public class EarthworksKnowHowTests
{
    [Test]
    public void KnowHowTellsDiggingAndTrenches()
    {
        Assert.That(KnowHowRules.TryGet(KnowHowRules.DirtTopsoil, out KnowHowRules.Entry entry), Is.True);
        foreach (string words in new[] { "hold click", "R with Dirt", "Trench (cable", "Trench (pipe", "spoil bank", "fills it back in" })
            StringAssert.Contains(words, entry.body);
    }
}
