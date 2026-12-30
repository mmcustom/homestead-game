using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Songbirds by day (2026-12-05): the Living Birds pack, driven by WildBirds (added by WildlifeManager).
public class WildBirdsTests
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static Type Find(string name)
    {
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = a.GetType(name);
            if (t != null)
                return t;
        }
        throw new Exception(name + " not found");
    }

    static object Call(string method, params object[] args) => Find("WildBirds").GetMethod(method, Any).Invoke(null, args);
    static object Season(string name) => Enum.Parse(Find("Season"), name);

    // Playtest 2026-12-29 (Mike: "birds are getting stuck flying into the ground"): the pack finds a landing spot by a ray from the top of a ground
    // target's box down its height. A 1 m box 0.3 m above the centre missed ground rising more than 0.8 m across the patch, and the bird landed on the
    // box's top inside the hill. The box must reach above the highest and below the lowest ground anywhere over it, on the steepest patch allowed
    // (a ground normal of 0.85 up), and over ground changed by digging or heaping later (2 m each way).
    [Test]
    public void AGroundTargetReachesTheGroundAnywhereOverIt()
    {
        Type wb = Find("WildBirds");
        var size = (Vector3)wb.GetField("GroundTargetSize", Any).GetValue(null);
        float centreAbove = (float)wb.GetField("GroundTargetCentreAbove", Any).GetValue(null);
        float steepest = Mathf.Sqrt(1f - 0.85f * 0.85f) / 0.85f;            // rise per metre
        float corner = Mathf.Sqrt(2f) * size.x / 2f;                       // the farthest a corner is from the centre
        float rise = steepest * corner + 2f;                               // plus digging or heaping since it was placed
        Assert.That(centreAbove + size.y / 2f, Is.GreaterThanOrEqualTo(rise), "its top is above the highest ground");
        Assert.That(centreAbove - size.y / 2f, Is.LessThanOrEqualTo(-rise), "its bottom is below the lowest ground");
    }

    [Test]
    public void BirdsAreOutOnlyInDaylightAndFairWeather()
    {
        Assert.That((bool)Call("OutNow", true, false, false), Is.True);
        Assert.That((bool)Call("OutNow", false, false, false), Is.False, "night");
        Assert.That((bool)Call("OutNow", true, true, false), Is.False, "rain or snow");
        Assert.That((bool)Call("OutNow", true, false, true), Is.False, "a storm");
    }

    [Test]
    public void WinterBringsOnlyTheBirdsThatStayAndFewerOfThem()
    {
        var summer = (string[])Call("SpeciesFor", Season("Summer"));
        var winter = (string[])Call("SpeciesFor", Season("Winter"));
        Assert.That(summer, Has.Member("robin").And.Member("goldFinch").And.Member("cardinal").And.Member("crow"));
        Assert.That(winter, Has.No.Member("robin").And.No.Member("goldFinch"));
        Assert.That(winter, Has.Member("cardinal").And.Member("chickadee").And.Member("blueJay"));
        Assert.That((int)Call("IdealCount", Season("Winter")), Is.LessThan((int)Call("IdealCount", Season("Spring"))));
        Assert.That((int)Call("MaxCount", Season("Fall")), Is.GreaterThan((int)Call("IdealCount", Season("Fall"))), "the pack needs room above the ideal");
    }

    [Test]
    public void EveryBirdTheControllerLoadsExistsAndDrawsInHdrp()
    {
        foreach (string kind in (string[])Call("SpeciesFor", Season("Summer")))
        {
            GameObject bird = Resources.Load<GameObject>("lb_" + kind + "HQ");
            Assert.That(bird, Is.Not.Null, kind);
            Assert.That(bird.CompareTag("lb_bird"), Is.True, kind);
            foreach (Renderer r in bird.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                    Assert.That(m.shader.name, Is.EqualTo("HDRP/Lit"), kind + ": legacy shaders draw pink in HDRP");
        }
        Assert.That(Resources.Load<GameObject>("featherEmitter"), Is.Not.Null);
    }

    [Test]
    public void TheTargetTagsTheControllerLooksForExist()
    {
        foreach (string tag in new[] { "lb_bird", "lb_groundTarget", "lb_perchTarget" })
        {
            var go = new GameObject();
            try { Assert.DoesNotThrow(() => go.tag = tag, tag); }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
