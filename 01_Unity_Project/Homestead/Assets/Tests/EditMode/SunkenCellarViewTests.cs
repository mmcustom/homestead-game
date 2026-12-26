using System.IO;
using NUnit.Framework;
using UnityEngine;

// Terrain digging, Task 6 (2026-12-24, docs/superpowers/specs/2026-12-24-terrain-digging-design.md): the Root Cellar's site is a pit that deepens as it is
// dug, and the finished cellar is sunk into it - steps down a passage to a room 1.8 m below the grass. The builders live in Assembly-CSharp and draw
// primitives, so these read their source, the way TanningFixesTests does.
public class SunkenCellarViewTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    // A method's text, from its signature to the closing brace at its own indent (four spaces, as in these classes).
    static string Body(string text, string signature)
    {
        int start = text.IndexOf(signature, System.StringComparison.Ordinal);
        Assert.That(start, Is.GreaterThanOrEqualTo(0), signature + " is there");
        int end = text.IndexOf("\n    }\n", start, System.StringComparison.Ordinal);
        Assert.That(end, Is.GreaterThan(start), signature + " ends");
        return text.Substring(start, end - start);
    }

    [Test]
    public void ThePitDeepensWithTheDig()
    {
        string site = Body(SourceText("Scripts/World/PlacedStructure.cs"), "static void BuildRootCellarSite(");
        Assert.That(site, Does.Contain("GroundCutRules.DepthAt(state.digProgress, RootCellarRules.FloorDepth)"));
        Assert.That(site, Does.Contain("Solid("), "the pit's floor, walls and ramp can be stood on and walked into");
        Assert.That(site, Does.Not.Contain("RootCellarRules.OuterHalfWidth"), "the old ground-level footprint is gone");
    }

    [Test]
    public void TheCellarHasStepsAndARoomBelow()
    {
        string cellar = Body(SourceText("Scripts/World/WoodPile.cs"), "void BuildRootCellar()");
        Assert.That(cellar, Does.Contain("-RootCellarRules.FloorDepth"), "the room's floor is down at the full depth");
        Assert.That(cellar, Does.Contain("RootCellarRules.Steps"), "nine visible steps");
        Assert.That(cellar, Does.Contain("Ramp("), "a ramp collider under the steps, so the homesteader walks down and up");
        Assert.That(cellar, Does.Contain("SwingDoor.Create(transform, new Vector3(-door + 0.03f, 0f, RootCellarRules.DoorFaceZ)"), "the door at ground level, at the door face");
        foreach (string gone in new[] { "OuterHalfWidth", "OuterBack", "InnerFront", "InnerBack", "RootCellarRules.FrontZ" })
            Assert.That(cellar, Does.Not.Contain(gone), gone + " was the old ground-level room");
    }

    [Test]
    public void TheOldGroundLevelConstantsAreGone()
    {
        string rules = SourceText("Scripts/Economy/RootCellarRules.cs");
        foreach (string gone in new[] { "OuterHalfWidth", "OuterBack", "InnerFront", "InnerBack", "FrontZ" })
            Assert.That(rules, Does.Not.Contain("const float " + gone + " "), gone);
    }

    // The dirt ring round the dug-out covers every hole cell the dug-out's walls don't: the strips and the dug-out together fill the apron, and no strip
    // reaches into the passage or the room.
    [Test]
    public void TheApronStripsFillTheApronAroundTheDugOut()
    {
        CutRect[] strips = RootCellarRules.ApronStrips();
        Assert.That(strips.Length, Is.EqualTo(6));
        int checkedPoints = 0;
        for (float x = -RootCellarRules.ApronHalfWidth + 0.01f; x < RootCellarRules.ApronHalfWidth; x += 0.05f)
            for (float z = RootCellarRules.ApronBackZ + 0.01f; z < RootCellarRules.ApronFrontZ; z += 0.05f)
            {
                bool dug = (System.Math.Abs(x) < RootCellarRules.PassageHalfWidth && z > RootCellarRules.PassageBackZ && z < RootCellarRules.DoorFaceZ)
                        || (System.Math.Abs(x) < RootCellarRules.InnerHalfWidth && z > RootCellarRules.RoomBackZ && z < RootCellarRules.PassageBackZ);
                bool covered = System.Array.Exists(strips, s => s.Contains(x, z));
                Assert.That(covered, Is.Not.EqualTo(dug), $"({x:0.00}, {z:0.00}) is {(dug ? "dug out and under a strip" : "neither dug nor covered")}");
                checkedPoints++;
            }
        Assert.That(checkedPoints, Is.GreaterThan(5000));
    }

    // The cellar's art (Mike, 2026-12-24: "2", a hand-built timber front) stands in for the front only: the mound and the dirt ring follow the ground and
    // stay. So the front's three pieces are built first, and they are all the art hides.
    [Test]
    public void TheArtReplacesOnlyTheFront()
    {
        string wood = SourceText("Scripts/World/WoodPile.cs");
        Assert.That(wood, Does.Contain("case PileKind.RootCellar: return CellarArtPieces;"));
        Assert.That(wood, Does.Contain("public const int CellarArtPieces = 3;"));
        string cellar = Body(wood, "void BuildRootCellar()");
        int front = cellar.IndexOf("frontTop / 2f, frontZ", System.StringComparison.Ordinal), mound = cellar.IndexOf("GroundSkirt.Mound(", System.StringComparison.Ordinal);
        Assert.That(front, Is.GreaterThan(0));
        Assert.That(mound, Is.GreaterThan(front), "the front's pieces come first");
    }

    [Test]
    public void TheStorageIsUnchanged()
    {
        string rules = SourceText("Scripts/Economy/RootCellarRules.cs");
        Assert.That(rules, Does.Contain("public const float CapacityKg = 300f;"));
        string wood = SourceText("Scripts/World/WoodPile.cs");
        Assert.That(wood, Does.Contain("RootCellarRules.UnitsThatFit(CartLoadKg(state)"));
    }

    [Test]
    public void ASavedHomesteaderInsideIsPutOutside()
    {
        string cuts = SourceText("Scripts/World/GroundCuts.cs");
        string restored = Body(cuts, "void OnRestored()");
        Assert.That(restored, Does.Contain("PutPlayerOutsideCellars("));
        string put = Body(cuts, "void PutPlayerOutsideCellars(");
        Assert.That(put, Does.Contain("RootCellarRules.IsInside("));
        Assert.That(put, Does.Contain("RootCellarRules.DoorFaceZ + 1f"), "1 m outside the door, along the cellar's facing");
        Assert.That(put, Does.Contain("Teleport("));
    }
}
