using System.IO;
using NUnit.Framework;
using UnityEngine;

// Sunken pits (2026-12-26, docs/superpowers/specs/2026-12-26-sunken-saw-pit-and-vat-design.md): once its first Shovel blow lands, a Saw Pit's trench and a
// Tanning Vat's pit lie open in the ground, with earth walls down to their dug depth, a dirt rim over the terrain hole's edge and a guard rail you cannot
// walk through. The drawings are in the main assembly, so they are checked by their source.
public class SunkenPitTests
{
    static string Placed => File.ReadAllText("Assets/Scripts/World/PlacedStructure.cs").Replace("\r\n", "\n");

    static string Body(string src, string signature, int length = 6500)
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
        Assert.That(draw, Does.Contain("float depth = site ? GroundCutRules.DepthAt(state.digProgress, full) : full;"), "dug down with the progress to the full depth");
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

    // The Tanning Vat (2026-12-26): its trough sits down in its 0.8 m pit with the rim a hand (0.1 m) above the grass; the art and the primitives alike,
    // the bark water, hides and Leather going down with it. Its site is guarded like the saw pit's; the finished trough fills its hole, so it is not.
    [Test]
    public void TheTroughSitsInItsPit()
    {
        Assert.That(TanningVatRules.TroughHeight, Is.EqualTo(0.37f), "the art's rim, front and ends");
        Assert.That(TanningVatRules.SinkOffset, Is.EqualTo(0.1f - TanningVatRules.TroughHeight).Within(1e-5f));
        string vat = Body(Placed, "static void BuildTanningVat(", 3000);
        Assert.That(vat, Does.Contain("float sink = TanningVatRules.SinkOffset;"));
        Assert.That(vat, Does.Contain("float liquorY = sink + 0.18f + 0.16f * liquorFill;"), "the water goes down with the trough");
        string art = File.ReadAllText("Assets/Scripts/World/ArtSwap.cs").Replace("\r\n", "\n");
        Assert.That(Body(art, "id = \"structure_tanningvat\"", 900), Does.Contain("artOffset = new Vector3(0f, TanningVatRules.SinkOffset, 0f),"));
        Assert.That(art, Does.Contain("instance.transform.localPosition = spec.artOffset;"));
        Assert.That(art, Does.Contain("Vector3 local = piece.transform.localPosition - rule - spec.artOffset;"), "contents are sunk once, not twice");
    }

    [Test]
    public void OnlyTheVatSiteIsGuarded()
    {
        string draw = Body(Placed, "internal static void DrawSunkenPit(");
        Assert.That(draw, Does.Contain("if (!site && (shape == GroundCutRules.TanningVatShape || shape == GroundCutRules.WellShape))\n            return;"), "the built vat (and the built well since the well shaft) has none");
    }

    // The game says where the earth went: on a Dirt Heap beside the hole, there to take and use or sell.
    [Test]
    public void TheHelpTellsOfTheDirt()
    {
        Assert.That(TanningVatRules.SiteHelp, Does.Contain("Dirt"));
        Assert.That(TanningVatRules.DugBanner, Does.Contain("Dirt"));
        Assert.That(SawPitRules.DugBanner, Does.Contain("Dirt"));
    }

    // --- Final review fixes (2026-12-26) ---

    // A pit keeps everything else off its rim: two pits, or a pit and a cellar, stand at least their two reaches apart, so their dirt rims never meet; any
    // other pile keeps the pit's reach plus half the ordinary spacing. Two plain piles are left to the ordinary spacing (0 here).
    [Test]
    public void PitsKeepOthersOffTheirRims()
    {
        float saw = GroundCutRules.ReachOf(GroundCutRules.SawPitShape), vat = GroundCutRules.ReachOf(GroundCutRules.TanningVatShape);
        foreach (string shape in new[] { GroundCutRules.SawPitShape, GroundCutRules.TanningVatShape })
        {
            CutRect a = GroundCutRules.ApronRect(shape);
            Assert.That(GroundCutRules.ReachOf(shape), Is.GreaterThanOrEqualTo(Mathf.Sqrt(a.maxX * a.maxX + a.maxZ * a.maxZ) - 0.001f), shape);
        }
        Assert.That(GroundCutRules.ReachOf(GroundCutRules.RootCellarShape), Is.EqualTo(RootCellarRules.ReachMetres));
        Assert.That(GroundCutRules.ReachOf(null), Is.EqualTo(0f));
        Assert.That(GroundCutRules.Spacing(GroundCutRules.SawPitShape, GroundCutRules.TanningVatShape, 1.5f), Is.EqualTo(saw + vat).Within(1e-4f));
        Assert.That(GroundCutRules.Spacing(GroundCutRules.TanningVatShape, null, 1.5f), Is.EqualTo(vat + 1.5f).Within(1e-4f));
        Assert.That(GroundCutRules.Spacing(GroundCutRules.RootCellarShape, GroundCutRules.SawPitShape, 1.5f), Is.EqualTo(RootCellarRules.ReachMetres + saw).Within(1e-4f));
        Assert.That(GroundCutRules.Spacing(GroundCutRules.RootCellarShape, null, 1.5f), Is.EqualTo(0f), "the cellar keeps its own spacing rules");
        Assert.That(GroundCutRules.Spacing(null, null, 1.5f), Is.EqualTo(0f));
        string wood = File.ReadAllText("Assets/Scripts/Managers/WoodManager.cs").Replace("\r\n", "\n");
        Assert.That(wood, Does.Contain("clearance = Mathf.Max(clearance, GroundCutRules.Spacing(GroundCuts.ShapeOf(kind), GroundCuts.ShapeOf(other.kind), plainHalf));"), "plainHalf is half the ordinary spacing, 0 for a Hand Pump (well shaft review)");
        Assert.That(wood, Does.Contain("if (kind == PileKind.TanningVatSite && FindTree(spot.point, TanningVatRules.ReachMetres) >= 0)"), "no trunk in the vat's pit");
    }

    // The finished vat's solid box still stands above a step (the controller steps 0.4 m), so nobody walks up onto the bark water.
    [Test]
    public void NobodyStepsOntoTheVat()
    {
        Assert.That(TanningVatRules.BoxTop, Is.GreaterThanOrEqualTo(0.45f));
        string vat = Body(Placed, "static void BuildTanningVat(", 3400);
        Assert.That(vat, Does.Contain("boxCenter = new Vector3(0f, (sink + TanningVatRules.BoxTop) / 2f, 0f);"));
        string art = File.ReadAllText("Assets/Scripts/World/ArtSwap.cs").Replace("\r\n", "\n");
        Assert.That(art, Does.Contain("boxCenter = new Vector3(0f, (TanningVatRules.SinkOffset + TanningVatRules.BoxTop) / 2f, 0f),"));
    }

    // The placement ghost (no pieces list) shows the site as marked out, not a sunken pit drawn against the ground at the world's origin.
    [Test]
    public void TheGhostIsNotSunk()
    {
        string draw = Body(Placed, "internal static void DrawSunkenPit(");
        Assert.That(draw, Does.Contain("if (state == null || pieces == null)\n            return;"));
    }

    // --- The well's shaft (2026-12-26, docs/superpowers/specs/2026-12-26-well-shaft-design.md) ---

    [Test]
    public void TheWellShaftGoesDown()
    {
        string draw = Body(Placed, "internal static void DrawSunkenPit(");
        Assert.That(draw, Does.Contain("GroundCutRules.FullDepth(shape, state.depthToWater)"), "a well to its own depth");
        Assert.That(draw, Does.Contain("\"WellLining\""), "the built well's stone lining");
        string well = Body(Placed, "static void BuildWell(", 2600);
        Assert.That(well, Does.Contain("-GroundCutRules.FullDepth(GroundCutRules.WellShape, state.depthToWater) + 0.03f + 0.3f * fill"), "the water at its real depth");
        string site = Body(Placed, "static void BuildSite(", 3600);
        Assert.That(site, Does.Contain("SunkenFloorBox(state, out boxCenter, out boxSize)"));
        Assert.That(Body(Placed, "static bool SunkenFloorBox(", 900), Does.Contain("GroundCutRules.FullDepth(shape, state.depthToWater)"));
    }

    [Test]
    public void OnlyTheWellSiteIsGuarded()
    {
        string draw = Body(Placed, "internal static void DrawSunkenPit(");
        Assert.That(draw, Does.Contain("if (!site && (shape == GroundCutRules.TanningVatShape || shape == GroundCutRules.WellShape))\n            return;"),
                    "the built well's solid box covers its top, as the vat's trough does");
    }

    // The well's shaft (2026-12-26): its "dug" banner says where the earth went.
    [Test]
    public void TheWellBannerTellsOfTheDirt()
    {
        string axe = File.ReadAllText("Assets/Scripts/Player/AxeTool.cs");
        Assert.That(axe, Does.Contain("The shaft is dug, its earth on the Dirt Heap beside it"));
    }

    // --- Well shaft review fixes (2026-12-27) ---

    // A Hand Pump still goes beside a hand-dug Well (within PumpWellMetres + 1): the well's rim keeps other piles off, but the pump counts no size of its own.
    [Test]
    public void AHandPumpStillFitsBesideAWell()
    {
        Assert.That(GroundCutRules.Spacing(null, GroundCutRules.WellShape, 0f), Is.LessThan(WateringRules.PumpWellMetres + 1f - 0.5f), "room to place it");
        string wood = File.ReadAllText("Assets/Scripts/Managers/WoodManager.cs").Replace("\r\n", "\n");
        Assert.That(wood, Does.Contain("float plainHalf = kind == PileKind.HandPump || other.kind == PileKind.HandPump ? 0f : minSpacing / 2f;"));
        Assert.That(wood, Does.Contain("GroundCutRules.Spacing(GroundCuts.ShapeOf(kind), GroundCuts.ShapeOf(other.kind), plainHalf)"));
    }

    // On a slope the lining is laid in narrow segments, each just under its own lowest ground, so no gap opens under the uphill rim.
    [Test]
    public void TheLiningFollowsTheSlope()
    {
        string draw = Body(Placed, "internal static void DrawSunkenPit(");
        Assert.That(draw, Does.Contain("for (int s = 0; s < WellLiningSegments; s++)"));
        Assert.That(Placed, Does.Contain("const int WellLiningSegments = 6;"));
    }

    // A dry well's water lies just above the shaft's floor, not in it (no flicker).
    [Test]
    public void ADryWellsWaterSitsOnTheFloor()
    {
        string well = Body(Placed, "static void BuildWell(", 2600);
        Assert.That(well, Does.Contain("-GroundCutRules.FullDepth(GroundCutRules.WellShape, state.depthToWater) + 0.03f + 0.3f * fill"));
    }
}
