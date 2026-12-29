using System.Collections.Generic;
using NUnit.Framework;

// Light switch wiring (2026-12-28; Mike: "lights should come from either a single pole or 3-way switch, which should get wired to the panel"). A light is
// live only through a switch fed from the building's panel; two 3-way switches wired together let either one flip the lights. Pure rules (LightWiring).
public class LightWiringTests
{
    const int Cabin = 10, Barn = 11;

    static PowerState State() => new PowerState { fixtures = new List<LightFit>() };

    static LightFit Add(PowerState s, int building, LightRules.Kind kind, float x = 0f, float y = 1.2f, float z = 0f)
    {
        var f = new LightFit { buildingId = building, kind = (int)kind, x = x, y = y, z = z };
        s.fixtures.Add(f);
        LightWiring.EnsureIds(s);
        return f;
    }

    [Test]
    public void TheSwitchKinds()
    {
        Assert.That(LightRules.NameOf(LightRules.Kind.Switch), Is.EqualTo("Single Pole Switch"));
        Assert.That(LightRules.NameOf(LightRules.Kind.ThreeWay), Is.EqualTo("3-Way Switch"));
        Assert.That(LightRules.ItemOf(LightRules.Kind.ThreeWay), Is.EqualTo("light_switch3"));
        Assert.That(LightRules.ThreeWayCents, Is.EqualTo(500));
        Assert.That(LightRules.Watts(LightRules.Kind.ThreeWay), Is.EqualTo(0));
        Assert.That(LightRules.IsSwitch(LightRules.Kind.Switch) && LightRules.IsSwitch(LightRules.Kind.ThreeWay), Is.True);
        Assert.That(LightRules.IsSwitch(LightRules.Kind.Ceiling) || LightRules.IsSwitch(LightRules.Kind.Outdoor), Is.False);
        Assert.That(LightRules.Lit(LightRules.Kind.Outdoor, false, true, true), Is.False, "an outdoor light needs its switch on too");
        Assert.That(LightRules.Lit(LightRules.Kind.Outdoor, true, true, true), Is.True);
        Assert.That(LightRules.Lit(LightRules.Kind.Outdoor, true, true, false), Is.False, "not by day");
        Assert.That(LightRules.Lit(LightRules.Kind.ThreeWay, true, true, true), Is.False);
    }

    [Test]
    public void TheCables()
    {
        Assert.That(LightWiring.Cable2Id, Is.EqualTo("cable_14_2"));
        Assert.That(LightWiring.Cable3Id, Is.EqualTo("cable_14_3"));
        Assert.That(LightWiring.Cable2Name, Is.EqualTo("14/2 Cable"));
        Assert.That(LightWiring.Cable3Name, Is.EqualTo("14/3 Cable"));
        Assert.That(LightWiring.Cable2CentsPerFoot, Is.EqualTo(45));
        Assert.That(LightWiring.Cable3CentsPerFoot, Is.EqualTo(70));
    }

    [Test]
    public void TheCableGoesUpAcrossAndDown()
    {
        var path = LightWiring.Path(0f, 1.2f, 0f, 3f, 1.0f, 4f, 2.2f);
        Assert.That(path.Count, Is.EqualTo(5));
        Assert.That(path[1], Is.EqualTo((0f, 2.2f, 0f)), "straight up to the light height");
        Assert.That(path[2], Is.EqualTo((3f, 2.2f, 0f)), "across one way");
        Assert.That(path[3], Is.EqualTo((3f, 2.2f, 4f)), "then the other");
        Assert.That(path[4], Is.EqualTo((3f, 1.0f, 4f)), "and down");
        // 1 up + 3 + 4 + 1.2 down = 9.2 m = 30.18 ft -> 31 ft
        Assert.That(LightWiring.Feet(path), Is.EqualTo(31));
        Assert.That(LightWiring.Feet(LightWiring.Path(1f, 2.2f, 1f, 1f, 2.2f, 1f, 2.2f)), Is.EqualTo(1), "never less than a foot");
    }

    [Test]
    public void ALightOnASinglePoleFedFromThePanel()
    {
        PowerState s = State();
        LightFit light = Add(s, Cabin, LightRules.Kind.Ceiling), sw = Add(s, Cabin, LightRules.Kind.Switch);
        Assert.That(light.id, Is.Not.EqualTo(0));
        Assert.That(sw.id, Is.Not.EqualTo(light.id));
        Assert.That(LightWiring.Live(s, light), Is.False, "not wired");
        Assert.That(LightWiring.Problem(s, light, sw), Is.Null);
        Assert.That(LightWiring.CableFor(light, sw), Is.EqualTo(LightWiring.Cable2Id));
        LightWiring.Connect(s, light, sw, 12);
        Assert.That(LightWiring.Live(s, light), Is.False, "the switch isn't fed from the panel yet");
        Assert.That(LightWiring.PanelProblem(s, sw, false), Is.EqualTo(LightWiring.NoPanel));
        Assert.That(LightWiring.PanelProblem(s, sw, true), Is.Null);
        LightWiring.ConnectPanel(sw, 8);
        Assert.That(LightWiring.Live(s, light), Is.True, "switches start on");
        Assert.That(LightWiring.Flip(s, sw), Is.False);
        Assert.That(LightWiring.Live(s, light), Is.False);
        Assert.That(LightWiring.Flip(s, sw), Is.True);
        Assert.That(LightWiring.PanelProblem(s, sw, true), Is.EqualTo(LightWiring.AlreadyOnPanel));
        Assert.That(LightWiring.Problem(s, light, sw), Is.EqualTo(LightWiring.AlreadyWired));
    }

    [Test]
    public void ThreeWaysFlipFromEitherEnd()
    {
        PowerState s = State();
        LightFit light = Add(s, Cabin, LightRules.Kind.Shop), a = Add(s, Cabin, LightRules.Kind.ThreeWay), b = Add(s, Cabin, LightRules.Kind.ThreeWay);
        Assert.That(LightWiring.CableFor(a, b), Is.EqualTo(LightWiring.Cable3Id));
        Assert.That(LightWiring.Problem(s, a, b), Is.Null);
        LightWiring.Connect(s, a, b, 10);
        LightWiring.Connect(s, light, b, 6);
        LightWiring.ConnectPanel(a, 5);
        Assert.That(LightWiring.Live(s, light), Is.True, "fed through the partner");
        Assert.That(LightWiring.PanelProblem(s, b, true), Is.EqualTo(LightWiring.FedByPartner), "one feed for the pair (review, 2026-12-28)");
        LightWiring.Flip(s, a);
        Assert.That(LightWiring.Live(s, light), Is.False);
        LightWiring.Flip(s, b);
        Assert.That(LightWiring.Live(s, light), Is.True, "the other end puts them back on");
        LightWiring.Flip(s, b);
        Assert.That(LightWiring.Live(s, light), Is.False);
        LightFit c = Add(s, Cabin, LightRules.Kind.ThreeWay);
        Assert.That(LightWiring.Problem(s, a, c), Is.EqualTo(LightWiring.AlreadyPaired));
    }

    [Test]
    public void ALoneThreeWayIsASinglePole()
    {
        PowerState s = State();
        LightFit light = Add(s, Cabin, LightRules.Kind.Ceiling), a = Add(s, Cabin, LightRules.Kind.ThreeWay);
        LightWiring.Connect(s, light, a, 6);
        LightWiring.ConnectPanel(a, 5);
        Assert.That(LightWiring.Live(s, light), Is.True);
        LightWiring.Flip(s, a);
        Assert.That(LightWiring.Live(s, light), Is.False);
    }

    [Test]
    public void WhatCannotBeWired()
    {
        PowerState s = State();
        LightFit light = Add(s, Cabin, LightRules.Kind.Ceiling), light2 = Add(s, Cabin, LightRules.Kind.Outdoor);
        LightFit sw = Add(s, Cabin, LightRules.Kind.Switch), sw2 = Add(s, Cabin, LightRules.Kind.Switch), barnSw = Add(s, Barn, LightRules.Kind.Switch);
        LightFit three = Add(s, Cabin, LightRules.Kind.ThreeWay);
        Assert.That(LightWiring.Problem(s, light, barnSw), Is.EqualTo(LightWiring.OtherBuilding));
        Assert.That(LightWiring.Problem(s, light, light2), Is.EqualTo(LightWiring.LightToLight));
        Assert.That(LightWiring.Problem(s, sw, sw2), Is.EqualTo(LightWiring.SwitchToSwitch));
        Assert.That(LightWiring.Problem(s, sw, three), Is.EqualTo(LightWiring.SwitchToSwitch), "only two 3-ways pair");
        Assert.That(LightWiring.Problem(s, light, light), Is.EqualTo(LightWiring.Same));
        Assert.That(LightWiring.PanelProblem(s, light, true), Is.EqualTo(LightWiring.LightToPanel));
    }

    [Test]
    public void TakingASwitchDownGivesBackItsCableAndDarkensItsLights()
    {
        PowerState s = State();
        LightFit l1 = Add(s, Cabin, LightRules.Kind.Ceiling), l2 = Add(s, Cabin, LightRules.Kind.Ceiling), sw = Add(s, Cabin, LightRules.Kind.Switch);
        LightWiring.Connect(s, l1, sw, 10);
        LightWiring.Connect(s, l2, sw, 7);
        LightWiring.ConnectPanel(sw, 5);
        var back = LightWiring.Remove(s, sw);
        Assert.That(back.feet2, Is.EqualTo(22), "both light runs and the panel run");
        Assert.That(back.feet3, Is.EqualTo(0));
        Assert.That(s.fixtures.Contains(sw), Is.False);
        Assert.That(l1.link, Is.EqualTo(0));
        Assert.That(l1.linkFeet, Is.EqualTo(0));
        Assert.That(LightWiring.Live(s, l1), Is.False);
        var light = LightWiring.Remove(s, l2);
        Assert.That(light.feet2, Is.EqualTo(0), "its cable already came back with the switch");
    }

    [Test]
    public void ThePairsCableComesBackOnce()
    {
        PowerState s = State();
        LightFit a = Add(s, Cabin, LightRules.Kind.ThreeWay), b = Add(s, Cabin, LightRules.Kind.ThreeWay), light = Add(s, Cabin, LightRules.Kind.Ceiling);
        LightWiring.Connect(s, a, b, 10);
        LightWiring.Connect(s, light, a, 4);
        Assert.That(LightWiring.Remove(s, a), Is.EqualTo((4, 10)));
        Assert.That(b.link, Is.EqualTo(0), "b is unpaired");
        Assert.That(LightWiring.Remove(s, b), Is.EqualTo((0, 0)));
    }

    [Test]
    public void OldFixturesGetIdsAndStayDark()
    {
        var s = new PowerState { fixtures = new List<LightFit> { new LightFit { kind = (int)LightRules.Kind.Ceiling }, new LightFit { kind = (int)LightRules.Kind.Switch } } };
        LightWiring.EnsureIds(s);
        Assert.That(s.fixtures[0].id, Is.Not.EqualTo(0));
        Assert.That(s.fixtures[1].id, Is.Not.EqualTo(s.fixtures[0].id));
        Assert.That(LightWiring.Live(s, s.fixtures[0]), Is.False);
        Assert.That(LightWiring.Find(s, s.fixtures[1].id), Is.SameAs(s.fixtures[1]));
        Assert.That(LightWiring.Find(s, 0), Is.Null);
    }
}
