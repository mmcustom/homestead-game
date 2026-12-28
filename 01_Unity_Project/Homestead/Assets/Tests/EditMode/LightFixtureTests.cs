using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Light fixtures (2026-12-28; Mike: "just because a building has electric to it, doesn't mean there are lights in the building"): only mounted fixtures
// light and draw power; a building's indoor lights follow its switch; an outdoor light comes on at dusk. PowerManager's statics by reflection.
public class LightFixtureTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type PM => Type.GetType("PowerManager, Assembly-CSharp");
    static Type FitType => typeof(LightFit);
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

    static object Fit(int building, LightRules.Kind kind)
    {
        Assert.That(FitType, Is.Not.Null, "LightFit");
        object f = Activator.CreateInstance(FitType);
        FitType.GetField("buildingId").SetValue(f, building);
        FitType.GetField("kind").SetValue(f, (int)kind);
        return f;
    }

    static float Watts(PowerState s, bool dark) => Convert.ToSingle(Call("LoadWattsIn", s, dark));
    static bool Lit(PowerState s, object fit, bool dark) => (bool)Call("FixtureLit", s, fit, dark);

    [Test]
    public void NoFixturesNoLightNoDraw()
    {
        PowerState s = Wired();
        Assert.That(Watts(s, true), Is.EqualTo(0f), "a wired cabin with nothing mounted draws nothing");
        Assert.That(Source("Scripts/Managers/PowerManager.cs"), Does.Not.Contain("LightWatts("), "no automatic light per building any more");
    }

    [Test]
    public void ACeilingLightFollowsTheSwitch()
    {
        PowerState s = Wired();
        object light = Fit(Cabin, LightRules.Kind.Ceiling);
        Call("AddFixture", s, light);
        Assert.That(Call("SwitchOn", s, Cabin), Is.EqualTo(true), "the switch starts on");
        Assert.That(Lit(s, light, false), Is.True, "lit by day too while on");
        Assert.That(Watts(s, false), Is.EqualTo(15f));
        Assert.That(Call("ToggleLights", s, Cabin), Is.EqualTo(false));
        Assert.That(Lit(s, light, true), Is.False);
        Assert.That(Watts(s, true), Is.EqualTo(0f));
        Assert.That(Call("ToggleLights", s, Cabin), Is.EqualTo(true));
        s.powered = false;
        Assert.That(Lit(s, light, true), Is.False, "the batteries are down");
        Assert.That(Watts(s, true), Is.EqualTo(15f), "what it would draw, so the hour's sums don't flicker (as the old lights)");
    }

    [Test]
    public void AnOutdoorLightComesOnAtDusk()
    {
        PowerState s = Wired();
        object light = Fit(Cabin, LightRules.Kind.Outdoor);
        Call("AddFixture", s, light);
        Assert.That(Lit(s, light, false), Is.False);
        Assert.That(Lit(s, light, true), Is.True);
        Call("ToggleLights", s, Cabin);
        Assert.That(Lit(s, light, true), Is.True, "the switch is for the lights inside");
    }

    [Test]
    public void FixturesAddUpAndAnUnwiredBuildingStaysDark()
    {
        PowerState s = Wired();
        Call("AddFixture", s, Fit(Cabin, LightRules.Kind.Ceiling));
        Call("AddFixture", s, Fit(Cabin, LightRules.Kind.Shop));
        Call("AddFixture", s, Fit(Cabin, LightRules.Kind.Switch));
        object barnLight = Fit(Barn, LightRules.Kind.Shop);
        Call("AddFixture", s, barnLight);
        Assert.That(Lit(s, barnLight, true), Is.False, "the barn has no run");
        Assert.That(Watts(s, true), Is.EqualTo(55f), "15 + 40, the switch draws nothing, the barn's is dark");
    }

    [Test]
    public void TakingFixturesDown()
    {
        PowerState s = Wired();
        object light = Fit(Cabin, LightRules.Kind.Ceiling);
        Call("AddFixture", s, light);
        Call("AddFixture", s, Fit(Barn, LightRules.Kind.Shop));
        Assert.That(Call("RemoveFixture", s, light), Is.EqualTo(true));
        Assert.That(Watts(s, true), Is.EqualTo(0f));
        Call("DropFixturesOf", s, Barn);
        Assert.That(((System.Collections.IList)typeof(PowerState).GetField("fixtures").GetValue(s)).Count, Is.EqualTo(0), "a taken-down building's go");
    }
}
