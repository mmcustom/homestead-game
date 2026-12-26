using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Play check, 2026-12-25 (Mike): "i can't get in the door without crouching, and the mound is perfectly round? it doesn't look real", and "old fence
// line trail overruns its banner and hangs off the edges of the banner".
public class CellarDoorAndMoundTests
{
    // The homesteader's controller (PlayerController's standing height, its CharacterController's radius and skin).
    const float Height = 1.8f, Radius = 0.35f, Skin = 0.05f, RingLift = 0.03f;
    // The lintel's front face: the timber front stands about 1.47 deep, 0.3 thick.
    const float LintelFront = 1.62f;

    // Walking in from ground that rises in front of the door (the cellar Mike placed had 0.19-0.34 m), the top of the homesteader's capsule passes
    // under the lintel standing: the ring in front of the door comes down to the threshold.
    [TestCase(0.3f)]
    [TestCase(0.2f)]
    [TestCase(-0.3f)]
    public void AStandingHomesteaderWalksUnderTheLintel(float ground)
    {
        for (float z = RootCellarRules.DoorFaceZ; z <= LintelFront + Radius + 0.3f; z += 0.01f)
        {
            // The capsule rests on the highest ground under its round foot (second play check: on the slope it stood on the ring behind it, 0.3 up).
            float feet = float.MinValue;
            for (float dz = -Radius; dz <= Radius; dz += 0.01f)
                feet = Mathf.Max(feet, RootCellarRules.RingYAt(ground, 0f, z + dz) + RingLift - (Radius - Mathf.Sqrt(Mathf.Max(0f, Radius * Radius - dz * dz))));
            float d = Mathf.Clamp(z - LintelFront, 0f, Radius);
            float top = feet + Height - Radius + Mathf.Sqrt(Radius * Radius - d * d) + Skin;
            Assert.That(top, Is.LessThan(RootCellarRules.DoorHeight), $"ground {ground}: standing at z {z:0.00} the head reaches {top:0.00}");
        }
        // And the landing is an easy walk, nowhere steeper than about 30 degrees.
        for (float z = RootCellarRules.DoorFaceZ; z < RootCellarRules.ApronFrontZ; z += 0.05f)
            Assert.That(Mathf.Abs(RootCellarRules.RingYAt(ground, 0f, z + 0.05f) - RootCellarRules.RingYAt(ground, 0f, z)) / 0.05f, Is.LessThan(0.6f), $"slope at z {z:0.00}");
    }

    // Second play check (2026-12-25): the ring came down, but the terrain's own cells in front of the door (0.94 m, opened only if their middle lay
    // within the margin) still stood 0.2 m up under the lintel. The landing in front of the door is opened like the dug-out: no ground is left over it,
    // at any turn and any offset on the cell grid, and the ring still covers every opened cell.
    const float Cell = 480f / 512f;

    [Test]
    public void NoGroundIsLeftOnTheLanding()
    {
        CutRect landing = GroundCutRules.LandingRect;
        Assert.That(landing.minZ, Is.EqualTo(RootCellarRules.DoorFaceZ));
        Assert.That(landing.maxX, Is.GreaterThanOrEqualTo(RootCellarRules.DoorHalfWidth + Radius), "wide enough to walk in");
        CutRect[] rects = GroundCutRules.HoleRects(GroundCutRules.RootCellarShape);
        foreach (float yaw in new[] { 0f, 17f, 45f, 90f, 133f, 180f, 270f })
            foreach (float shift in new[] { 0f, 0.31f, 0.47f, 0.8f })
            {
                float ox = 10f + shift, oz = -20f + shift * 0.6f;
                var open = new System.Collections.Generic.HashSet<(int x, int z)>(GroundCutRules.Cells(rects, ox, oz, yaw, -240f, -240f, Cell, 512));
                for (float lx = landing.minX + 0.01f; lx < landing.maxX; lx += 0.1f)
                    for (float lz = landing.minZ + 0.01f; lz < landing.maxZ; lz += 0.1f)
                    {
                        GroundCutRules.ToWorld(lx, lz, ox, oz, yaw, out float wx, out float wz);
                        var cell = (Mathf.FloorToInt((wx + 240f) / Cell), Mathf.FloorToInt((wz + 240f) / Cell));
                        Assert.That(open.Contains(cell), Is.True, $"yaw {yaw}, shift {shift}: ground left on the landing at ({lx:0.00}, {lz:0.00})");
                    }
                Assert.That(GroundCutRules.CellsInsideApron(new System.Collections.Generic.List<(int x, int z)>(open), GroundCutRules.ApronRect(GroundCutRules.RootCellarShape), ox, oz, yaw, -240f, -240f, Cell), Is.True, "under the ring");
            }
    }

    [Test]
    public void TheLandingMeetsTheGroundAtTheApronsEdges()
    {
        Assert.That(RootCellarRules.LandingPull(0f, RootCellarRules.DoorFaceZ), Is.EqualTo(1f).Within(1e-4), "level with the threshold at the door");
        for (float x = -RootCellarRules.ApronHalfWidth; x <= RootCellarRules.ApronHalfWidth; x += 0.1f)
        {
            Assert.That(RootCellarRules.LandingPull(x, GroundCutRules.LandingRect.maxZ), Is.EqualTo(0f).Within(1e-4), "at the landing's front, where the ground may begin");
            Assert.That(RootCellarRules.LandingPull(x, RootCellarRules.ApronFrontZ), Is.EqualTo(0f).Within(1e-4), "at the apron's front");
            Assert.That(RootCellarRules.LandingPull(x, RootCellarRules.DoorFaceZ - RootCellarRules.LandingBack), Is.EqualTo(0f).Within(1e-4), "a metre in");
        }
        for (float z = RootCellarRules.ApronBackZ; z <= RootCellarRules.ApronFrontZ; z += 0.1f)
            Assert.That(RootCellarRules.LandingPull(RootCellarRules.ApronHalfWidth, z), Is.EqualTo(0f).Within(1e-4), "at the apron's sides");
        Assert.That(RootCellarRules.RingYAt(0.3f, 0f, RootCellarRules.ApronFrontZ), Is.EqualTo(0.3f).Within(1e-4), "away from the door it is the ground");
    }

    static float[] Angles => Enumerable.Range(0, 24).Select(i => i * Mathf.PI * 2f / 24f).ToArray();

    // How far out from the middle the mound reaches along an angle (in its own half-widths), and how high it stands just inside that.
    static float Reach(float a, out float toe)
    {
        float last = 0f;
        toe = 0f;
        for (float r = 0f; r <= 1.2f; r += 0.005f)
        {
            float h = RootCellarRules.MoundHeight(Mathf.Cos(a) * r * RootCellarRules.MoundHalfWidth, RootCellarRules.MoundCenterZ + Mathf.Sin(a) * r * RootCellarRules.MoundHalfDepth);
            if (h <= 0f)
                return last;
            last = r;
            toe = h;
        }
        return last;
    }

    [Test]
    public void TheMoundIsALowBarrowWithAWanderingOutlineAndASoftToe()
    {
        float crown = RootCellarRules.MoundHeight(0f, RootCellarRules.MoundCenterZ);
        Assert.That(crown, Is.InRange(RootCellarRules.MoundCrown - 0.2f, RootCellarRules.MoundCrown + 0.2f), "it stands about the crown high");
        float[] reach = Angles.Select(a => Reach(a, out _)).ToArray();
        Assert.That(reach.Max() - reach.Min(), Is.GreaterThan(0.1f), "the outline wanders: not a circle or an ellipse");
        foreach (float a in Angles)
        {
            Reach(a, out float toe);
            Assert.That(toe, Is.LessThan(0.05f), $"at angle {a * Mathf.Rad2Deg:0} it slopes down into the ground, not a wall");
        }
        // Lumpy sod: two points the same way out from the middle differ by more than the smooth shape would.
        float left = RootCellarRules.MoundHeight(-0.8f, RootCellarRules.MoundCenterZ), right = RootCellarRules.MoundHeight(0.8f, RootCellarRules.MoundCenterZ);
        Assert.That(Mathf.Abs(left - right), Is.GreaterThan(0.03f), "not mirror-smooth");
        // It stays inside its grid (the mesh's edge), where it sinks under the ring.
        for (float x = -RootCellarRules.ApronHalfWidth; x <= RootCellarRules.ApronHalfWidth; x += 0.1f)
            foreach (float z in new[] { RootCellarRules.MoundCenterZ - 2.2f, RootCellarRules.MoundCenterZ + 2.2f })
                Assert.That(RootCellarRules.MoundHeight(x, z), Is.EqualTo(0f));
        for (float z = RootCellarRules.MoundCenterZ - 2.2f; z <= RootCellarRules.MoundCenterZ + 2.2f; z += 0.1f)
            Assert.That(RootCellarRules.MoundHeight(RootCellarRules.ApronHalfWidth, z), Is.EqualTo(0f));
    }

    // The bank covers the passage's plank walls (their outer face at ±1.05, up to the roof) all the way from the front to the room, and comes down to the
    // ground at the apron's sides and, beyond the timber front's width, before the front.
    [Test]
    public void TheBankCoversThePassageWallsAndMeetsTheGroundAtItsEdges()
    {
        for (float z = RootCellarRules.PassageBackZ; z <= RootCellarRules.BermFrontZ; z += 0.05f)
            for (float x = -1.1f; x <= 1.1f; x += 0.05f)
                Assert.That(RootCellarRules.CoverPull(x, z), Is.EqualTo(1f).Within(1e-4), $"up at the roof at ({x:0.00}, {z:0.00})");
        for (float z = RootCellarRules.ApronBackZ; z <= RootCellarRules.BermFrontZ; z += 0.05f)
            Assert.That(RootCellarRules.CoverPull(RootCellarRules.ApronHalfWidth, z), Is.EqualTo(0f).Within(1e-4), "down at the apron's side");
        for (float x = -RootCellarRules.ApronHalfWidth; x <= RootCellarRules.ApronHalfWidth; x += 0.05f)
            Assert.That(RootCellarRules.CoverPull(x, RootCellarRules.ApronBackZ + 0.1f), Is.EqualTo(0f).Within(1e-4), "down at the apron's back");
        for (float x = 1.3f; x <= RootCellarRules.ApronHalfWidth; x += 0.05f)
            Assert.That(RootCellarRules.CoverPull(x, RootCellarRules.BermFrontZ), Is.EqualTo(0f).Within(1e-4), "beside the front, down before it");
        Assert.That(RootCellarRules.CoverPull(0f, RootCellarRules.DoorFaceZ), Is.EqualTo(0f), "never in front of the front's back face");
        Assert.That(RootCellarRules.BermFrontZ, Is.LessThan(LintelFront - 0.3f + 0.01f), "its end sits behind the timber front");
        // Over the passage the earth is above the sod slab (0.08 + 0.37/2 + 0.45 = 0.64 over the roof line, Mike's side view: a flat green slab stood out).
        for (float z = RootCellarRules.PassageBackZ; z <= RootCellarRules.DoorFaceZ; z += 0.05f)
            Assert.That(RootCellarRules.CoverTopAt(z), Is.GreaterThan(RootCellarRules.EntryRoofAt(z) + 0.64f));
    }

    // On a slope the room's log roof (0.5-0.66 over the threshold, 2.24 m across) and its walls stood out of the ground behind: the earth covers the room
    // and its walls (out to 1.12 either side, back to 3.92) half a metre over its roof.
    [Test]
    public void TheEarthCoversTheRoom()
    {
        for (float z = -3.92f; z <= RootCellarRules.PassageBackZ; z += 0.05f)
            for (float x = -1.12f; x <= 1.12f; x += 0.04f)
            {
                Assert.That(RootCellarRules.CoverPull(x, z), Is.EqualTo(1f).Within(1e-4), $"at ({x:0.00}, {z:0.00})");
                Assert.That(RootCellarRules.CoverTopAt(z), Is.GreaterThanOrEqualTo(0.66f + 0.3f));
            }
    }

    // The top over the room is rounded by the mound, not the cover's flat loaf; at the apron's edges the earth is the ground (it sinks under the ring).
    [Test]
    public void TheEarthTopIsRoundedAndMeetsTheGroundAtTheEdges()
    {
        float middle = RootCellarRules.EarthYAt(0f, 0f, RootCellarRules.MoundCenterZ), side = RootCellarRules.EarthYAt(0f, 1.0f, RootCellarRules.MoundCenterZ);
        Assert.That(middle - side, Is.GreaterThan(0.15f), "higher in the middle than over the room's side walls");
        Assert.That(middle, Is.LessThan(2.2f), "a low barrow");
        foreach (float ground in new[] { -0.6f, 0f, 0.4f })
        {
            for (float z = RootCellarRules.ApronBackZ + 0.05f; z <= RootCellarRules.BermFrontZ; z += 0.1f)
                Assert.That(RootCellarRules.EarthYAt(ground, RootCellarRules.ApronHalfWidth, z), Is.EqualTo(ground).Within(1e-4), "at the sides");
            for (float x = -RootCellarRules.ApronHalfWidth; x <= RootCellarRules.ApronHalfWidth; x += 0.1f)
                Assert.That(RootCellarRules.EarthYAt(ground, x, RootCellarRules.ApronBackZ + 0.05f), Is.EqualTo(ground).Within(1e-4), "at the back");
        }
    }

    // DiscoveryNotificationHud lives in Assembly-CSharp: reached by reflection.
    static Type Hud => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("DiscoveryNotificationHud")).First(t => t != null);
    static object Call(string name, params object[] args) => Hud.GetMethod(name).Invoke(null, args);

    [Test]
    public void TheDiscoveryBannerWidensToItsLineAndBreaksALongOneAfterTheName()
    {
        Assert.That((float)Call("PopupWidthFor", 555f), Is.EqualTo(960f), "a short line keeps the banner as it was");
        float wide = (float)Call("PopupWidthFor", 1081f); // "Old Fence Line Trail — Activity Periods: Dawn and Dusk; all day during the Fall rut"
        Assert.That(wide, Is.GreaterThanOrEqualTo(1081f + 2f * 20f), "the whole line fits inside the banner");
        Assert.That(wide, Is.LessThanOrEqualTo(1600f));
        Assert.That((bool)Call("NeedsSecondLine", 1081f), Is.False);
        Assert.That((bool)Call("NeedsSecondLine", 1700f), Is.True);
        Assert.That((float)Call("PopupWidthFor", 3000f), Is.EqualTo(1600f), "never wider than the screen allows");
        Assert.That((string)Call("SplitAfterName", "Old Fence Line Trail — Activity Periods: Dawn and Dusk"), Is.EqualTo("Old Fence Line Trail\nActivity Periods: Dawn and Dusk"));
        Assert.That((string)Call("SplitAfterName", "No dash here"), Is.EqualTo("No dash here"));
    }
}
