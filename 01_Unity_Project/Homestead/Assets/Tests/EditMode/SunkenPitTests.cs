using System.IO;
using NUnit.Framework;

// Sunken pits (2026-12-26, docs/superpowers/specs/2026-12-26-sunken-saw-pit-and-vat-design.md): once its first Shovel blow lands, a Saw Pit's trench and a
// Tanning Vat's pit lie open in the ground, with earth walls down to their dug depth, a dirt rim over the terrain hole's edge and a guard rail you cannot
// walk through. The drawings are in the main assembly, so they are checked by their source.
public class SunkenPitTests
{
    static string Placed => File.ReadAllText("Assets/Scripts/World/PlacedStructure.cs").Replace("\r\n", "\n");

    static string Body(string src, string signature, int length = 4000)
    {
        int at = src.IndexOf(signature);
        Assert.That(at, Is.GreaterThan(0), signature);
        return src.Substring(at, System.Math.Min(length, src.Length - at));
    }

    [Test]
    public void EveryPitIsDrawnSunkWithOrWithoutArt()
    {
        string build = Body(Placed, "public static void Build(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)", 900);
        int calls = 0, at = 0;
        while ((at = build.IndexOf("DrawSunkenPit(parent, state, pieces);", at) + 1) > 0)
            calls++;
        Assert.That(calls, Is.EqualTo(2), "after the art and after the primitives");
    }

    [Test]
    public void TheTrenchGoesDown()
    {
        string draw = Body(Placed, "internal static void DrawSunkenPit(");
        Assert.That(draw, Does.Contain("GroundCutRules.DepthAt(state.digProgress, GroundCutRules.FullDepth(shape))"));
        Assert.That(draw, Does.Contain("GroundSkirt.Ring(parent, pieces, GroundCutRules.RingStrips(shape), GroundSkirt.DugEarth, false, !site);"), "a finished pit's rim sodded");
        Assert.That(draw, Does.Contain("EarthWall("));
        Assert.That(Placed, Does.Not.Contain("new Vector3(2f * hl, 0.012f, 1.0f)"), "the old flat trench patch is gone");
    }

    [Test]
    public void GuardsRingTheHole()
    {
        string draw = Body(Placed, "internal static void DrawSunkenPit(");
        Assert.That(draw, Does.Contain("GroundCutRules.GuardRects(shape)"));
        Assert.That(draw, Does.Contain("Solid("));
        Assert.That(draw, Does.Contain("guard.layer = 2;"), "on Ignore Raycast: the homesteader cannot walk through, but aims the Shovel and the saw past it");
        Assert.That(draw, Does.Contain("GuardHeight"));
    }

    [Test]
    public void TheDugSiteIsWorkedFromItsFloor()
    {
        foreach (string site in new[] { "static void BuildSawPitSite(", "static void BuildTanningVatSite(" })
        {
            string body = Body(Placed, site, 2600);
            Assert.That(body, Does.Contain("SunkenFloorBox(state, out boxCenter, out boxSize)"), site);
        }
    }
}