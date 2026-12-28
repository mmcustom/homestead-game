using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Light fixtures (2026-12-28; Mike: "just because a building has electric to it, doesn't mean there are lights in the building"): only mounted fixtures
// light and draw power. Since light switch wiring (2026-12-28; Mike: "lights should come from either a single pole or 3-way switch, which should get wired
// to the panel") a light lights only through a switch fed from the panel. PowerManager's statics by reflection.
public class LightFixtureTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type PM => Type.GetType("PowerManager, Assembly-CSharp");
    static object Call(string name, params object[] args)
    {
        MethodInfo m = PM.GetMethod(name, Any);
        Assert.That(m, Is.Not.Null, name);
        return m.Invoke(null, args);
    }
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    object oldLive;
    FieldInfo liveField;

    [SetUp]
    public void SetUp()
    {
        liveField = PM.GetField("RunLiveOf", Any);
        oldLive = liveField.GetValue(null);
    }

    [TearDown]
    public void TearDown() => liveField.SetValue(null, oldLive);

    const int Cabin = 10, Barn = 11, Shed = 1;

    // The cabin is wired (an old straight run); the barn isn't. The batteries are up.
    static PowerState Wired() => new PowerState
    {
        powered = true,
        wires = new List<WireRun> { new WireRun { shedId = Shed, targetId = Cabin, metres = 20f } },
        pipes = new List<WireRun>(),
        panels = new List<PanelFit>(),
    };

    static LightFit Add(PowerState s, int building, LightRules.Kind kind)
    {
        var f = new LightFit { buildingId = building, kind = (int)kind };
        Call("AddFixture", s, f);
        return f;
    }

    // A switch fed from the panel with these lights on it.
    static LightFit Switched(PowerState s, int building, params LightFit[] lights)
    {
        LightFit sw = Add(s, building, LightRules.Kind.Switch);
        LightWiring.ConnectPanel(sw, 5);
        foreach (LightFit l in lights)
            LightWiring.Connect(s, l, sw, 4);
        return sw;
    }

    static float Watts(PowerState s, bool dark) => Convert.ToSingle(Call("LoadWattsIn", s, dark));
    static bool Lit(PowerState s, LightFit fit, bool dark) => (bool)Call("FixtureLit", s, fit, dark);

    [Test]
    public void NoFixturesNoLightNoDraw()
    {
        PowerState s = Wired();
        Assert.That(Watts(s, true), Is.EqualTo(0f), "a wired cabin with nothing mounted draws nothing");
        Assert.That(Source("Scripts/Managers/PowerManager.cs"), Does.Not.Contain("LightWatts("), "no automatic light per building any more");
    }

    [Test]
    public void AnUnwiredLightStaysDark()
    {
        PowerState s = Wired();
        LightFit light = Add(s, Cabin, LightRules.Kind.Ceiling);
        Assert.That(light.id, Is.Not.EqualTo(0), "AddFixture gives it an id");
        Assert.That(Lit(s, light, true), Is.False, "no switch");
        Assert.That(Watts(s, true), Is.EqualTo(0f));
        Assert.That(Source("Scripts/Managers/PowerManager.cs"), Does.Not.Contain("ToggleLights("), "no building-wide switch any more");
    }

    [Test]
    public void ACeilingLightFollowsItsSwitch()
    {
        PowerState s = Wired();
        LightFit light = Add(s, Cabin, LightRules.Kind.Ceiling);
        LightFit sw = Switched(s, Cabin, light);
        Assert.That(Lit(s, light, false), Is.True, "lit by day too while on");
        Assert.That(Watts(s, false), Is.EqualTo(15f));
        LightWiring.Flip(s, sw);
        Assert.That(Lit(s, light, true), Is.False);
        Assert.That(Watts(s, true), Is.EqualTo(0f));
        LightWiring.Flip(s, sw);
        s.powered = false;
        Assert.That(Lit(s, light, true), Is.False, "the batteries are down");
        Assert.That(Watts(s, true), Is.EqualTo(15f), "what it would draw, so the hour's sums don't flicker (as the old lights)");
    }

    [Test]
    public void AnOutdoorLightNeedsItsSwitchAndTheDark()
    {
        PowerState s = Wired();
        LightFit light = Add(s, Cabin, LightRules.Kind.Outdoor);
        LightFit sw = Switched(s, Cabin, light);
        Assert.That(Lit(s, light, false), Is.False);
        Assert.That(Lit(s, light, true), Is.True);
        LightWiring.Flip(s, sw);
        Assert.That(Lit(s, light, true), Is.False, "switched off");
    }

    [Test]
    public void FixturesAddUpAndAnUnwiredBuildingStaysDark()
    {
        PowerState s = Wired();
        LightFit a = Add(s, Cabin, LightRules.Kind.Ceiling), b = Add(s, Cabin, LightRules.Kind.Shop);
        Switched(s, Cabin, a, b);
        LightFit barnLight = Add(s, Barn, LightRules.Kind.Shop);
        Switched(s, Barn, barnLight);
        Assert.That(Lit(s, barnLight, true), Is.False, "the barn has no run");
        Assert.That(Watts(s, true), Is.EqualTo(55f), "15 + 40, the switch draws nothing, the barn's is dark");
    }

    [Test]
    public void TakingFixturesDown()
    {
        PowerState s = Wired();
        LightFit light = Add(s, Cabin, LightRules.Kind.Ceiling);
        Switched(s, Cabin, light);
        Add(s, Barn, LightRules.Kind.Shop);
        Assert.That(Call("RemoveFixture", s, light), Is.EqualTo(true));
        Assert.That(Call("RemoveFixture", s, light), Is.EqualTo(false), "gone already");
        Assert.That(Watts(s, true), Is.EqualTo(0f));
        Call("DropFixturesOf", s, Barn);
        Assert.That(s.fixtures.Count, Is.EqualTo(1), "the cabin's switch stays; the taken-down barn's light goes");
    }

    [Test]
    public void AnOldSaveGetsIdsWhenLoaded()
    {
        var s = Wired();
        s.fixtures = new List<LightFit> { new LightFit { buildingId = Cabin }, new LightFit { buildingId = Cabin, kind = (int)LightRules.Kind.Switch } };
        Call("Normalize", s);
        Assert.That(s.fixtures[0].id, Is.Not.EqualTo(0));
        Assert.That(s.fixtures[1].id, Is.Not.EqualTo(s.fixtures[0].id));
        Assert.That(Lit(s, s.fixtures[0], true), Is.False, "unwired after the change");
    }
}
