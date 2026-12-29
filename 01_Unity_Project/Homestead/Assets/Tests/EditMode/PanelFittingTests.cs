using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Buried utilities part 1 (2026-12-27): a building's panel (indoor or outdoor) or the well's disconnect, fitted from the Build tab.
public class PanelFittingTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    [Test]
    public void ThreeBuildEntries()
    {
        string crafting = Source("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("UtilityRules.MountName(", crafting);
        StringAssert.Contains("PanelFitting.Begin(", crafting);
        StringAssert.Contains("PanelFitting.Active", Source("Scripts/Player/PlacementMode.cs"));
        Assert.That(UtilityRules.MountName(UtilityRules.Mount.Indoor), Is.EqualTo("Electrical Panel (indoor)"));
        Assert.That(UtilityRules.MountName(UtilityRules.Mount.Outdoor), Is.EqualTo("Electrical Panel (outdoor)"));
    }

    // Mike, after Playtest A: "all of the materials should pull from the barn if its not in my pack" - the game's build rule (WoodManager.Have / Spend).
    [Test]
    public void ThePanelComesFromThePackThenTheBarns()
    {
        string fitting = Source("Scripts/Player/PanelFitting.cs");
        StringAssert.Contains("WoodManager.Have(", fitting);
        StringAssert.Contains("WoodManager.Spend(", fitting);
        StringAssert.DoesNotContain("Player.Count(", fitting);
        StringAssert.DoesNotContain("RemoveFromPlayer(", fitting);
        string crafting = Source("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("int carried = WoodManager.Have(item);", crafting, "the Build entry offers Fit when a barn holds the panel");
    }

    [Test]
    public void RoomInsideList()
    {
        MethodInfo room = Game("PanelFitting").GetMethod("RoomInside", Any);
        Type kind = Game("PileKind");
        bool Room(string k) => (bool)room.Invoke(null, new[] { Enum.Parse(kind, k) });
        Assert.That(Room("ModularCabin"), Is.True);
        Assert.That(Room("Workshop"), Is.True);
        Assert.That(Room("Smithy"), Is.True);
        Assert.That(Room("PoleBarnSmall"), Is.True);
        Assert.That(Room("Kitchen"), Is.False);
        Assert.That(Room("GlassHouseSmall"), Is.False);
        Assert.That(Room("HoopHouseLarge"), Is.False);
    }

    [Test]
    public void FitTakesTheItemAndRefusesASecond()
    {
        var pack = new Dictionary<string, int> { { UtilityRules.OutdoorPanelId, 2 } };
        Func<string, int> count = id => pack.TryGetValue(id, out int n) ? n : 0;
        Func<string, int, int> take = (id, n) => { int had = count(id), t = Math.Min(had, n); pack[id] = had - t; return t; };
        var s = new PowerState { wires = new List<WireRun>(), pipes = new List<WireRun>(), panels = new List<PanelFit>() };
        MethodInfo fit = Game("PanelFitting").GetMethod("FitInto", Any);
        object[] args = { s, 10, UtilityRules.Mount.Outdoor, new Vector3(1f, 1.5f, 2f), 90f, count, take, null };
        Assert.That(fit.Invoke(null, args), Is.EqualTo(true), (string)args[7]);
        Assert.That(pack[UtilityRules.OutdoorPanelId], Is.EqualTo(1));
        Assert.That(s.panels.Count, Is.EqualTo(1));
        Assert.That(s.panels[0].yaw, Is.EqualTo(90f));
        object[] again = { s, 10, UtilityRules.Mount.Outdoor, Vector3.zero, 0f, count, take, null };
        Assert.That(fit.Invoke(null, again), Is.EqualTo(false));
        StringAssert.Contains("already", (string)again[7]);
        Assert.That(pack[UtilityRules.OutdoorPanelId], Is.EqualTo(1), "nothing taken for a refused fit");
        object[] none = { s, 11, UtilityRules.Mount.Indoor, Vector3.zero, 0f, count, take, null };
        Assert.That(fit.Invoke(null, none), Is.EqualTo(false));
        StringAssert.Contains("Load Center", (string)none[7]);
    }
}
