using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Light fixtures (2026-12-28): each mounted fixture and switch is drawn (primitive stand-ins until the models), with the cable between them since light
// switch wiring (2026-12-28); E on a switch flips its lights, E on a light says which switch runs it, and R with the Hammer takes one down. Game types by
// reflection.
public class LightViewTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Sw => Type.GetType("LightFixtureSwitch, Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    static string SwitchPrompt(LightRules.Kind kind, bool off, bool fed)
    {
        Assert.That(Sw, Is.Not.Null, "LightFixtureSwitch");
        return (string)Sw.GetMethod("SwitchPrompt", Any).Invoke(null, new object[] { kind, off, fed });
    }

    static string LightPrompt(LightRules.Kind kind, LightRules.Kind? sw) => (string)Sw.GetMethod("LightPrompt", Any).Invoke(null, new object[] { kind, sw });

    // A switch says which way it sits and whether it is fed; a light says which switch runs it.
    [Test]
    public void ThePrompts()
    {
        Assert.That(SwitchPrompt(LightRules.Kind.Switch, false, true), Is.EqualTo("Single Pole Switch: on - turn off"));
        Assert.That(SwitchPrompt(LightRules.Kind.Switch, true, true), Is.EqualTo("Single Pole Switch: off - turn on"));
        Assert.That(SwitchPrompt(LightRules.Kind.ThreeWay, false, false), Is.EqualTo("3-Way Switch: flip the lights (not wired to the panel yet)"));
        Assert.That(LightPrompt(LightRules.Kind.Ceiling, null), Is.EqualTo("Ceiling Light - not wired to a switch yet"));
        Assert.That(LightPrompt(LightRules.Kind.Outdoor, LightRules.Kind.ThreeWay), Is.EqualTo("Outdoor Light - on a 3-Way Switch (comes on at dusk)"));
        Assert.That(Sw.GetField("TakeDownPrompt", Any).GetValue(null), Is.EqualTo("Take it down (the part and its cable come back)"));
    }

    [Test]
    public void DrawnAndInteractable()
    {
        Assert.That(Sw.GetInterface("IInteractable"), Is.Not.Null);
        Assert.That(Sw.GetInterface("ISecondaryInteractable"), Is.Not.Null, "R with the Hammer takes it down");
        string views = Source("Scripts/World/LightViews.cs");
        StringAssert.Contains("Changed += MarkDirty", views, "redrawn when the power state changes");
        StringAssert.Contains("AddComponent<LightFixtureSwitch>()", views);
        StringAssert.Contains("DrawCable(power)", views, "the cable is drawn");
        StringAssert.Contains("AddComponent<LightViews>()", Source("Scripts/Managers/WoodManager.cs"), "made beside the panels' views");
    }

    [Test]
    public void WiringFromTheBuildTab()
    {
        string build = Source("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("WireLinking.Begin()", build, "the Power entry starts wiring");
        StringAssert.Contains("\"Wire lights and switches\"", build);
        StringAssert.Contains("LightRules.Kind.ThreeWay", build, "the 3-Way Switch can be mounted");
        StringAssert.Contains("WireLinking.Active", Source("Scripts/Player/PlacementMode.cs"));
        string wiring = Source("Scripts/Player/WireLinking.cs");
        StringAssert.DoesNotContain("QueryTriggerInteraction.Collide", wiring, "a trigger in the way mustn't hide the switch (review, 2026-12-28)");
        StringAssert.Contains("PutBack(cable, spent)", wiring, "cable spent short is put back, not lost (review, 2026-12-28)");
    }
}
