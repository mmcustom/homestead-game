using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Light fixtures (2026-12-28): each mounted fixture and switch is drawn (primitive stand-ins until the models), E on a switch or an indoor light flips the
// building's lights, an outdoor light says it comes on at dusk, and R with the Hammer takes one down. Game types by reflection.
public class LightViewTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Sw => Type.GetType("LightFixtureSwitch, Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    static string Prompt(LightRules.Kind kind, bool on, string building)
    {
        Assert.That(Sw, Is.Not.Null, "LightFixtureSwitch");
        return (string)Sw.GetMethod("PromptFor", Any).Invoke(null, new object[] { kind, on, building });
    }

    [Test]
    public void ThePrompts()
    {
        Assert.That(Prompt(LightRules.Kind.Switch, true, "Small Cabin"), Is.EqualTo("Lights in the Small Cabin: on - turn off"));
        Assert.That(Prompt(LightRules.Kind.Ceiling, false, "Small Cabin"), Is.EqualTo("Lights in the Small Cabin: off - turn on"));
        Assert.That(Prompt(LightRules.Kind.Outdoor, true, "Small Cabin"), Is.EqualTo("Outdoor Light (on from dusk to dawn)"));
        Assert.That(Sw.GetField("TakeDownPrompt", Any).GetValue(null), Is.EqualTo("Take it down (the part comes back)"));
    }

    [Test]
    public void DrawnAndInteractable()
    {
        Assert.That(Sw.GetInterface("IInteractable"), Is.Not.Null);
        Assert.That(Sw.GetInterface("ISecondaryInteractable"), Is.Not.Null, "R with the Hammer takes it down");
        string views = Source("Scripts/World/LightViews.cs");
        StringAssert.Contains("Changed += MarkDirty", views, "redrawn when the power state changes");
        StringAssert.Contains("AddComponent<LightFixtureSwitch>()", views);
        StringAssert.Contains("AddComponent<LightViews>()", Source("Scripts/Managers/WoodManager.cs"), "made beside the panels' views");
    }
}
